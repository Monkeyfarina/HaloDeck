using System.Management;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using static UiLanguage;

internal sealed class Discharge
{
    int start=-1,last;
    long at,previous;
    internal int Observe(int pct,bool online,long now){
        if(online || pct is <1 or >100){start=-1;return -1;}
        if(start<0 || pct>last || now-previous>180000 || now<previous || start-pct>15){start=pct;at=now;}
        last=pct;previous=now;
        if(start-pct<2 || now-at<120000)return -1;
        double minutes=(now-at)/60000d*pct/(start-pct);
        return minutes is >=1 and <=1440?(int)Math.Round(minutes):-1;
    }
}

internal static class Diagnostics
{
    static readonly Discharge trend=new();
    static readonly object meter=new();
    internal static volatile string Wear="—",Link="—";
    static double? lastTemp;
    static long nextCheck;
    static bool? plugged;
    static int prior=-1;
    internal static int Charge(){
        try{float fraction=SystemInformation.PowerStatus.BatteryLifePercent;return fraction is >=0 and <=1?(int)Math.Round(fraction*100):-1;}catch{return -1;}
    }
    internal static string Percent(){int b=Charge();return b>=0?b+"%":"—";}
    internal static string Estimate(int minutes)=>minutes>0?$"{minutes/60} h {minutes%60:00} min":"—";
    internal static void Tick(){
        lock(meter){
            var now=Environment.TickCount64;
            try{
                var status=SystemInformation.PowerStatus;
                bool ac=status.PowerLineStatus==PowerLineStatus.Online;
                int b=Charge();
                if(!MusicServices.InCall){
                    if(plugged==false && ac && Features.On(Mod.Charge))SurfaceEffects.Charging();
                    else if(prior>20 && b is >=0 and <=20 && !ac && Features.On(Mod.Island))SurfaceEffects.Note(T("Batteria ","Battery ")+b+"%");
                    if(plugged.HasValue && plugged!=ac && Features.On(Mod.Flow)){
                        var p=Features.Settings;
                        if(p.FlowTrigger==(ac?4:5)&&Features.SafeFlow((Mod)p.FlowTarget))DeskTools.ShowFeature((Mod)p.FlowTarget);
                    }
                }
                prior=b;plugged=ac;
                if(Features.On(Mod.Battery)){
                    int minutes=trend.Observe(b,ac,now);
                    int os=status.BatteryLifeRemaining;
                    string estimate=ac?T("Alimentato","On AC"):minutes>0?"≈ "+Estimate(minutes):
                        os is >0 and <86400?Estimate(os/60):T("In stima…","Estimating…");
                    Features.Readings=Features.Readings with{Battery=estimate};
                }
                if(Features.On(Mod.Health)||Features.On(Mod.Game)){
                    var m=new Memory{Size=(uint)Marshal.SizeOf<Memory>()};
                    if(GlobalMemoryStatusEx(ref m))Features.Readings=Features.Readings with{Ram="RAM "+m.Percent+"%"};
                }
                if(Features.On(Mod.Thermal) && now>=nextCheck)Thermal();
            }catch{}
        }
    }
    [StructLayout(LayoutKind.Sequential)]struct Memory{internal uint Size,Percent;internal ulong Total,Available,Page,Free,Virtual,Remaining,Extended;}
    [DllImport("kernel32.dll")]static extern bool GlobalMemoryStatusEx(ref Memory info);
    internal static void LoadCpu(int value){
        if(value is >=0 and <=100 && (Features.On(Mod.Game)||Features.On(Mod.Health)))
            cpu="CPU "+value+"%";
    }
    internal static volatile string cpu="CPU —";
    static IEnumerable<string> Fields(string scope,string table,string column){
        using var search=new ManagementObjectSearcher(scope,"SELECT "+column+" FROM "+table);
        search.Options.Timeout=TimeSpan.FromSeconds(4);
        using var values=search.Get();
        foreach(ManagementObject row in values)using(row){
            var cell=row[column]?.ToString();
            if(!string.IsNullOrWhiteSpace(cell))yield return cell;
        }
    }
    static string Read(string table,string field,bool wmi=false){
        try{return string.Join(", ",Fields(wmi?@"root\WMI":@"root\CIMV2",table,field).Take(4));}catch{return "";}
    }
    static string Thermal(){
        nextCheck=Environment.TickCount64+30000;
        double temp=double.NaN;
        try{
            temp=Fields(@"root\WMI","MSAcpi_ThermalZoneTemperature","CurrentTemperature")
                .Select(s=>double.Parse(s)/10-273.15).Where(n=>n>0 && n<160).DefaultIfEmpty(double.NaN).Max();
        }catch{}
        var text=double.IsNaN(temp)?T("Nessun sensore","No sensor"):$"ACPI {temp:0} °C";
        if(double.IsNaN(temp))nextCheck+=270000;
        int limit=Features.Settings.Warning;
        if(temp>=limit && !(lastTemp>=limit) && Features.On(Mod.Thermal) && !MusicServices.InCall)
            SurfaceEffects.Note(text,Mod.Thermal);
        lastTemp=temp;
        Features.Readings=Features.Readings with{Thermal=text};
        return text;
    }
    static string Battery(){
        if(int.TryParse(Read("BatteryStaticData","DesignedCapacity",true),out int rated) && rated>0 &&
           int.TryParse(Read("BatteryFullChargedCapacity","FullChargedCapacity",true),out int full) && full>0 && full<rated*1.3){
            Wear=T("Capacità ","Capacity ")+Math.Min(100,(int)Math.Round(full*100d/rated))+"%";
            return Wear+"  ·  "+full+" / "+rated+" mWh";
        }
        Wear=T("Capacità n.d.","Capacity n/a");return Wear;
    }
    static string Devices(){
        int seen=0,apple=0;
        var errors=new List<string>();
        using var query=new ManagementObjectSearcher(@"root\CIMV2","SELECT Name,Manufacturer,ConfigManagerErrorCode FROM Win32_PnPEntity WHERE Present=True");
        query.Options.Timeout=TimeSpan.FromSeconds(8);
        using var all=query.Get();
        foreach(ManagementObject d in all)using(d){
            string name=d["Name"]?.ToString()??"";
            bool vendor=(name+" "+d["Manufacturer"]).Contains("Apple",StringComparison.OrdinalIgnoreCase);
            seen++;if(vendor)apple++;
            if(d["ConfigManagerErrorCode"] is uint n && n!=0)errors.Add(name+"  ·  "+n);
        }
        return $"{seen} "+T("dispositivi","devices")+$"   ·   Apple {apple}   ·   "+T("segnalazioni ","issues ")+errors.Count+"\n"+string.Join("\n",errors.Take(15));
    }
    internal static NetworkInterface? Interface()=>NetworkInterface.GetAllNetworkInterfaces().FirstOrDefault(n=>
        n.OperationalStatus==OperationalStatus.Up && n.NetworkInterfaceType is NetworkInterfaceType.Ethernet or NetworkInterfaceType.Wireless80211
        && Gateway(n)!=null);
    internal static IPAddress? Gateway(NetworkInterface n)=>n.GetIPProperties().GatewayAddresses.Select(g=>g.Address)
        .FirstOrDefault(a=>a.AddressFamily==AddressFamily.InterNetwork && !a.Equals(IPAddress.Any));
    internal static bool Local(IPAddress a){
        var b=a.GetAddressBytes();
        return b.Length==4 && (b[0]==10 || b[0]==172 && b[1] is >=16 and <=31 || b[0]==192 && b[1]==168);
    }
    static string Network(bool ping){
        var n=Interface();
        if(n==null)return Link=T("Rete non trovata","No link found");
        Link=n.Speed>0?$"{n.Speed/1000000} Mbps":"—";
        var s=n.GetIPStatistics();
        string result=n.NetworkInterfaceType+"   ·   "+Link+"   ·   "+T("Errori RX/TX ","RX/TX errors ")+s.IncomingPacketsWithErrors+" / "+s.OutgoingPacketsWithErrors;
        if(ping && Gateway(n) is {} gateway && Local(gateway) && Features.On(Mod.Network)){
            using var sender=new Ping();var reply=sender.Send(gateway,1300);
            result+="\nRouter   ·   "+(reply.Status==IPStatus.Success?reply.RoundtripTime+" ms":reply.Status.ToString());
        }
        return result;
    }
    internal static string Inspect(Mod id,bool ping){
        if(!Features.On(id))return "";
        lock(meter){
            if(!Features.On(id))return "";
            if(id==Mod.Network)return Network(ping);
            if(id==Mod.Drivers)return Devices();
            if(id==Mod.Thermal)return Thermal();
            var text=Percent()+"   ·   "+Battery();
            if(id==Mod.Health){
                text+="\n"+Read("Win32_Processor","Name")+"\n"+Read("Win32_VideoController","Name")+"\n"+Features.Readings.Ram;
                foreach(var d in DriveInfo.GetDrives().Where(d=>d.DriveType==DriveType.Fixed && d.IsReady))
                    text+=$"\n{d.Name}   {d.AvailableFreeSpace>>30} / {d.TotalSize>>30} GB "+T("liberi","free");
            }else text+="   ·   "+Features.Readings.Battery;
            return text;
        }
    }
}

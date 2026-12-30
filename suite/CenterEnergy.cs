using System;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Threading;
using static UiLanguage;
internal static class Energy
{
    internal sealed record Plans(Guid Original,Guid Eco,Guid Balanced);
    const string PlanFile="suite-power.json";
    internal static bool Owned=>File.Exists(PlanFile) || Volatile.Read(ref busy)!=0;
    static int busy;
    internal static (int dc,int ac) Caps(string mode)=>mode switch{
        "eco"=>(55,75),"mid"=>(80,100),_=>throw new ArgumentOutOfRangeException()
    };
    static string Power(params string[] args){
        var info=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"powercfg.exe")){
            UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true
        };
        foreach(string arg in args)info.ArgumentList.Add(arg);
        using var p=Process.Start(info)??throw new IOException();
        var output=p.StandardOutput.ReadToEndAsync();
        if(!p.WaitForExit(8000))throw new TimeoutException();
        if(p.ExitCode!=0)throw new IOException();
        return output.GetAwaiter().GetResult();
    }
    static Guid Active()=>Guid.Parse(Regex.Match(Power("/getactivescheme"),@"(?i)[a-f0-9]{8}(?:-[a-f0-9]{4}){3}-[a-f0-9]{12}").Value);
    static void Check(Plans p){
        if(p.Original==Guid.Empty || p.Eco==Guid.Empty || p.Balanced==Guid.Empty || p.Original==p.Eco ||
            p.Original==p.Balanced || p.Eco==p.Balanced)throw new InvalidDataException();
    }
    internal static string Change(string mode){
        if(Interlocked.Exchange(ref busy,1)!=0)return T("Attendi…","Please wait…");
        try{
            if(!Features.On(Mod.Power) || MusicServices.InCall)throw new InvalidOperationException();
            Guid old=Active();
            if(!File.Exists(PlanFile) && mode=="stock")return T("Il piano corrente è già quello di partenza.","Already on the original plan.");
            bool fresh=!File.Exists(PlanFile);
            var p=fresh?new Plans(old,Guid.NewGuid(),Guid.NewGuid()):
                JsonSerializer.Deserialize<Plans>(File.ReadAllText(PlanFile))??throw new InvalidDataException();
            if(fresh && File.Exists(PlanFile+".saved")){
                var prev=JsonSerializer.Deserialize<Plans>(File.ReadAllText(PlanFile+".saved"));
                if(prev!=null && prev.Original==old)p=prev;
            }
            Check(p);
            if(old!=p.Original && old!=p.Eco && old!=p.Balanced && mode!="stock")
                return T("Piano cambiato da Windows. Ripristina prima l'originale.","Windows switched plans. Restore the original first.");
            string all=Power("/list");
            if(!all.Contains(p.Original.ToString(),StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
            Guid next=p.Original;
            if(mode!="stock"){
                var caps=Caps(mode);
                next=mode=="eco"?p.Eco:p.Balanced;
                string guid=next.ToString(),name=mode=="eco"?"FarinaBook Desktop":"FarinaBook Balanced";
                if(fresh)Features.Atomic(PlanFile,JsonSerializer.Serialize(p));
                if(!all.Contains(guid,StringComparison.OrdinalIgnoreCase)){
                    Power("/duplicatescheme",p.Original.ToString(),guid);
                    Power("/changename",guid,name);
                }
                if(!Power("/query",guid,"SUB_PROCESSOR").Contains(name,StringComparison.Ordinal))throw new InvalidDataException();
                if(old==next)return T("Profilo già attivo.","Profile already active.");
                Power("/setdcvalueindex",guid,"SUB_PROCESSOR","PROCTHROTTLEMAX",caps.dc.ToString());
                Power("/setacvalueindex",guid,"SUB_PROCESSOR","PROCTHROTTLEMAX",caps.ac.ToString());
            }
            if(MusicServices.InCall || !Features.On(Mod.Power) || Active()!=old)throw new InvalidOperationException();
            try{
                if(old!=next)Power("/setactive",next.ToString());
                if(Active()!=next)throw new IOException();
            }catch{
                if(Active()==next)Power("/setactive",old.ToString());
                throw;
            }
            if(mode=="stock"){
                // Preserve both inactive plans. Never delete a user's power scheme.
                File.Move(PlanFile,PlanFile+".saved",true);
            }
            return T("Profilo verificato","Profile verified")+"   ·   "+(mode=="eco"?"Desktop":mode=="mid"?"Balanced":"Gaming");
        }finally{Volatile.Write(ref busy,0);}
    }
}

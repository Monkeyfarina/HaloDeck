using System.Management;
using System.Text.Json;

internal enum MacFamily { Unknown, NoBar, T1, T2 }
internal enum PanelBinding { Unknown, Missing, OtherDriver, Multiple, VBoxUsb }

// A model identifies a layout, never a transport. Only the exact, live USB
// display and its binding qualify for the T2 setup path.
internal sealed record TouchBarProfile(string Model, MacFamily Family, PanelBinding Binding, bool LightingInterface)
{
    internal static readonly TouchBarProfile Unknown=new("",MacFamily.Unknown,PanelBinding.Unknown,false);
    internal bool Wide => Family==MacFamily.T1 || (Family==MacFamily.T2 && Model.StartsWith("MacBookPro15,",StringComparison.Ordinal));
    internal bool CanPrepare => Binding==PanelBinding.VBoxUsb && Family==MacFamily.T2;

    internal static TouchBarProfile Identify(string? model, PanelBinding binding, bool lighting)
    {
        model = model?.Trim() ?? "";
        var family = model switch {
            "MacBookPro13,2" or "MacBookPro13,3" or "MacBookPro14,2" or "MacBookPro14,3" => MacFamily.T1,
            "MacBookPro15,1" or "MacBookPro15,2" or "MacBookPro15,3" or "MacBookPro15,4" or
            "MacBookPro16,1" or "MacBookPro16,2" or "MacBookPro16,3" or "MacBookPro16,4" => MacFamily.T2,
            "MacBookPro13,1" or "MacBookPro14,1" => MacFamily.NoBar,
            _ => MacFamily.Unknown
        };
        // Do not include an arbitrary OEM string in the support report.
        return new(family==MacFamily.Unknown ? "" : model,family,binding,lighting);
    }
    internal static PanelBinding BindingFor(int displays,int bound) =>
        displays==0 ? PanelBinding.Missing : displays!=1 ? PanelBinding.Multiple :
        bound==1 ? PanelBinding.VBoxUsb : PanelBinding.OtherDriver;
    internal static string? ReadModel()
    {
        string? model=null;
        try {
            using var system=new ManagementObjectSearcher("SELECT Model FROM Win32_ComputerSystem");
            using var machines=system.Get();
            foreach(ManagementObject machine in machines) {
                using(machine) model=machine["Model"] as string;
                break;
            }
        } catch { }
        return model;
    }

    internal static TouchBarProfile Read()
    {
        string? model=ReadModel();
        try {
            int displays=0, bound=0;
            bool light=false;
            using var scan=new ManagementObjectSearcher(
                "SELECT PNPDeviceID, Service, Present, ConfigManagerErrorCode FROM Win32_PnPEntity WHERE PNPDeviceID LIKE 'USB%VID_05AC%'");
            using var results=scan.Get();
            foreach(ManagementObject device in results) using(device) {
                if(device["Present"] is not true) continue;
                string? product=(device["PNPDeviceID"] as string)?.Split('\\').ElementAtOrDefault(1)?.ToUpperInvariant();
                if(product=="VID_05AC&PID_8102") light=true;
                if(product!="VID_05AC&PID_8302") continue;
                displays++;
                if(string.Equals(device["Service"] as string,"VBoxUSB",StringComparison.OrdinalIgnoreCase) &&
                    device["ConfigManagerErrorCode"] is uint code && code==0) bound++;
            }
            return Identify(model,BindingFor(displays,bound),light);
        } catch { return Identify(model,PanelBinding.Unknown,false); }
    }

    internal string Summary(bool it)
    {
        if (Family==MacFamily.NoBar) return it?"Senza Touch Bar":"No built-in bar";
        if (Family==MacFamily.T1) return it?"T1 · Solo schermo":"T1 · On-screen only";
        if (Family==MacFamily.Unknown) return it?"Solo schermo":"On-screen only";
        return Binding switch {
            PanelBinding.VBoxUsb => "T2 · VBoxUSB",
            PanelBinding.OtherDriver => it?"T2 · Altro driver":"T2 · Other driver",
            PanelBinding.Multiple => it?"Più barre rilevate":"Multiple panels",
            PanelBinding.Missing when Family==MacFamily.T2 => it?"T2 · Non rilevata":"T2 · Not detected",
            PanelBinding.Missing => it?"Solo schermo":"On-screen only",
            _ => it?"Da verificare":"Unknown"
        };
    }
    internal string Report() => JsonSerializer.Serialize(new {
        version=HardwareSetup.Version,
        model=Model.Length==0?"Unknown":Model,
        family=Family.ToString(), display=Binding.ToString(), lightingInterface=LightingInterface,
        canPrepare=CanPrepare, wideLayoutHint=Wide,
        physicalTest="Not run"
    },new JsonSerializerOptions{WriteIndented=true});
}

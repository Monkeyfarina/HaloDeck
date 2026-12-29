using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Windows.Automation;

// Spotify exposes no public EQ command. Only switch between two known presets in
// the foreground app. Never raise a window, guess an index or change a slider.
internal sealed class PresetRoute
{
    internal const string Buds="FarinaBook AirPods", Mac="FarinaBook Mac 16";
    internal string Target {get;private set;}="";
    internal string Verified {get;private set;}="";
    internal bool Failed {get;private set;}
    long stableAt;
    internal static string Choose(OutputInfo output){
        if(output.Volume<0 || output.Endpoint=="")return "";
        if(output.Pods && output.Title.Contains("AirPods Pro",StringComparison.OrdinalIgnoreCase))return Buds;
        if(output.Title.Equals("Altoparlanti (Apple Audio Device)",StringComparison.OrdinalIgnoreCase) ||
           output.Title.Equals("Speakers (Apple Audio Device)",StringComparison.OrdinalIgnoreCase))return Mac;
        return "";
    }
    internal bool Ready(string next,long now,bool blocked,bool foreground){
        if(next!=Target){Target=next;stableAt=now+2400;Failed=false;Verified="";}
        if(blocked || !foreground)stableAt=Math.Max(stableAt,now+1500);
        return !blocked && foreground && next!="" && now>=stableAt && !Failed && Verified!=next;
    }
    internal void Complete(string target,bool ok){
        if(Target!=target)return;
        Verified=ok?target:"";Failed=!ok;
    }
    internal static bool Known(string? name)=>name==Buds || name==Mac;
}

internal static class SpotifyPresets
{
    const string Option="spotify-eq.enabled";
    internal static volatile bool Enabled;
    internal static volatile string State="";
    static int revision;
    internal static void Enable(bool value){
        File.WriteAllText(Option,value?"1":"0");
        Enabled=value;Retry();
    }
    internal static void Retry(){Interlocked.Increment(ref revision);}
    internal static string Status(bool en)=>State switch {
        "done"=>en?"Verified":"Verificato",
        "call"=>en?"After meeting":"Dopo la riunione",
        "waiting"=>en?"Open Spotify":"Apri Spotify",
        "check"=>en?"Checking…":"Verifica…",
        "error"=>en?"Tap to retry":"Tocca per riprovare",
        _=>"—"
    };
    internal static void Start(CancellationToken stop){
        try{Enabled=File.ReadAllText(Option).Trim()=="1";}catch{}
        _=Task.Run(()=>Watch(stop),stop);
    }
    static async Task Watch(CancellationToken stop){
        await Task.Delay(7500,stop);
        int observed=-1;
        var route=new PresetRoute();
        while(!stop.IsCancellationRequested){
            try{
                if(Enabled){
                    int epoch=Volatile.Read(ref revision);
                    if(epoch!=observed){route=new();observed=epoch;}
                    string next=PresetRoute.Choose(Earbuds.Route);
                    bool call=MusicServices.InCall;
                    var h=GetForegroundWindow();
                    bool front=!call && next!="" && (route.Target!=next || (!route.Failed && route.Verified!=next)) && Spotify(h);
                    if(route.Ready(next,Environment.TickCount64,call,front) && Idle()){
                        State="check";
                        bool Safe()=>!stop.IsCancellationRequested && Enabled && Volatile.Read(ref revision)==epoch &&
                           !MusicServices.InCall && GetForegroundWindow()==h && PresetRoute.Choose(Earbuds.Route)==next;
                        try{
                            var result=await Apply(h,next,Safe);
                            if(result.HasValue || Safe())route.Complete(next,result??false);
                        }catch{if(Safe())route.Complete(next,false);}
                    }
                    State=call?"call":next==""?"":route.Failed?"error":route.Verified==next?"done":"waiting";
                }else State="";
            }catch{State="error";}
            await Task.Delay(Enabled?1000:3500,stop);
        }
    }

    [DllImport("user32.dll")] static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint h,out int pid);
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref InputTick tick);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] static extern uint SendInput(uint count,Key[] input,int size);
    [StructLayout(LayoutKind.Sequential)]struct InputTick{public uint Size,At;}
    // The union in INPUT has the size of MOUSEINPUT, even for keyboard events.
    [StructLayout(LayoutKind.Explicit,Size=40)]
    struct Key{
        [FieldOffset(0)]public uint Type;
        [FieldOffset(8)]public ushort Virtual;
        [FieldOffset(12)]public uint Flags;
        internal Key(ushort code,bool up=false){Type=1;Virtual=code;Flags=up?2u:0u;}
    }
    static bool Idle(){
        var t=new InputTick{Size=8};
        if(!GetLastInputInfo(ref t) || unchecked((uint)Environment.TickCount-t.At)<1700)return false;
        foreach(int k in new[]{1,2,4,16,17,18,91,92})if(GetAsyncKeyState(k)<0)return false;
        return true;
    }
    static bool Spotify(nint h){
        if(h==0)return false;
        GetWindowThreadProcessId(h,out int pid);
        using var p=Process.GetProcessById(pid);
        if(!p.ProcessName.Equals("Spotify",StringComparison.OrdinalIgnoreCase)||p.MainWindowHandle!=h)return false;
        var file=p.MainModule?.FileName;
        if(file==null || !Path.GetFileName(file).Equals("Spotify.exe",StringComparison.OrdinalIgnoreCase))return false;
        return file.StartsWith(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"WindowsApps","SpotifyAB.SpotifyMusic_"),StringComparison.OrdinalIgnoreCase) ||
            file.Equals(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"Spotify","Spotify.exe"),StringComparison.OrdinalIgnoreCase);
    }
    static bool StillSelected(){
        try{
            using var manager=new NAudio.CoreAudioApi.MMDeviceEnumerator();
            using var device=manager.GetDefaultAudioEndpoint(NAudio.CoreAudioApi.DataFlow.Render,NAudio.CoreAudioApi.Role.Multimedia);
            return device.ID==Earbuds.Route.Endpoint;
        }catch{return false;}
    }
    static Condition Type(ControlType role)=>new PropertyCondition(AutomationElement.ControlTypeProperty,role);
    static Condition Name(string title)=>new PropertyCondition(AutomationElement.NameProperty,title);
    static AutomationElement? Button(AutomationElement root,params string[] names)=>
        root.FindFirst(TreeScope.Descendants,new AndCondition(Type(ControlType.Button),new OrCondition(names.Select(Name).ToArray())));
    static T? Pattern<T>(AutomationElement e,AutomationPattern id) where T:class =>
        e.TryGetCurrentPattern(id,out var value)?value as T:null;
    static string Value(AutomationElement control){
        var v=Pattern<ValuePattern>(control,ValuePattern.Pattern)?.Current.Value;
        if(PresetRoute.Known(v))return v!;
        var choice=Pattern<SelectionPattern>(control,SelectionPattern.Pattern)?.Current.GetSelection();
        if(choice?.Length==1 && PresetRoute.Known(choice[0].Current.Name))return choice[0].Current.Name;
        return control.Current.Name;
    }
    static AutomationElement? Selector(AutomationElement root){
        var controls=root.FindAll(TreeScope.Descendants,Type(ControlType.ComboBox));
        AutomationElement? result=null;
        foreach(AutomationElement el in controls){
            if(!el.Current.IsEnabled || !PresetRoute.Known(Value(el)))continue;
            if(result!=null)return null;
            result=el;
        }
        return result;
    }
    static AutomationElement? Item(AutomationElement root,string target){
        var filter=new AndCondition(new OrCondition(Type(ControlType.ListItem),Type(ControlType.MenuItem)),Name(target));
        return root.FindFirst(TreeScope.Descendants,filter);
    }
    static async Task<bool?> Apply(nint h,string target,Func<bool> safe){
        if(!safe() || !Spotify(h) || !PresetRoute.Known(target) || IntPtr.Size!=8 || !StillSelected())return null;
        var root=AutomationElement.FromHandle(h);
        if(root.Current.ClassName!="Chrome_WidgetWin_1" || !root.Current.IsEnabled)return false;
        if(root.FindFirst(TreeScope.Descendants,Type(ControlType.Window))!=null)return null;
        if(root.FindFirst(TreeScope.Descendants,Type(ControlType.Document))==null)return false;
        AutomationElement? Search()=>Button(root,"Cerca impostazioni","Search settings","Search in settings");
        AutomationElement? Filter()=>root.FindFirst(TreeScope.Descendants,new AndCondition(Type(ControlType.Edit),
            new OrCondition(Name("Cerca impostazioni"),Name("Search settings"),Name("Search in settings"))));
        bool Settings()=>Search()!=null || Filter()!=null;
        bool opened=!Settings();
        if(opened){
            if(!Idle() || !Spotify(h) || !safe())return null;
            Key[] keys=[new(17),new(80),new(80,true),new(17,true)];
            if(SendInput(4,keys,Marshal.SizeOf<Key>())!=4)return false;
        }
        var input=new InputTick{Size=8};
        uint last=0;
        bool Unchanged()=>safe() && GetLastInputInfo(ref input) && input.At==last;
        await Task.Delay(160);
        if(!safe() || !GetLastInputInfo(ref input))return null;
        last=input.At;
        bool prefs=false;
        ExpandCollapsePattern? expand=null;
        try{
            for(int i=0;i<10 && Unchanged();i++){
                if(Settings()){prefs=true;break;}
                await Task.Delay(180);
            }
            if(!Unchanged())return null;
            if(!prefs)return false;
            var control=Selector(root);
            if(control==null){
                // Chromium can defer off-screen controls. Scroll only an exact
                // equalizer label in the settings document into view.
                var label=root.FindFirst(TreeScope.Descendants,new AndCondition(Type(ControlType.Text),
                    new OrCondition(Name("Equalizzatore"),Name("Equalizer"))));
                if(label!=null && Unchanged()){
                    Pattern<ScrollItemPattern>(label,ScrollItemPattern.Pattern)?.ScrollIntoView();
                    await Task.Delay(220);
                }
                control=Selector(root);
            }
            if(control==null && opened && Unchanged() && Search() is {} search){
                // In some client versions only visible settings enter the UIA
                // tree. Filter this newly opened preference view, never the
                // user's library, and never overwrite an existing search.
                string text=search.Current.Name=="Cerca impostazioni"?"Equalizzatore":"Equalizer";
                if(!Unchanged())return null;
                Pattern<InvokePattern>(search,InvokePattern.Pattern)?.Invoke();
                await Task.Delay(180);
                if(Unchanged() && Filter() is {} edit && Pattern<ValuePattern>(edit,ValuePattern.Pattern) is {} filter &&
                    !filter.Current.IsReadOnly && filter.Current.Value=="" && Unchanged()){
                    filter.SetValue(text);
                    await Task.Delay(390);
                    control=Selector(root);
                }
            }
            if(control==null || !Unchanged())return false;
            if(Value(control)==target)return true;
            if(!PresetRoute.Known(Value(control)))return false;
            expand=Pattern<ExpandCollapsePattern>(control,ExpandCollapsePattern.Pattern);
            if(expand==null || !Unchanged())return false;
            expand.Expand();
            await Task.Delay(210);
            if(!Unchanged())return null;
            var item=Item(control,target)??Item(root,target);
            if(item==null){
                GetWindowThreadProcessId(h,out int pid);
                var windows=AutomationElement.RootElement.FindAll(TreeScope.Children,new PropertyCondition(AutomationElement.ProcessIdProperty,pid));
                foreach(AutomationElement window in windows){
                    if(window.Current.NativeWindowHandle==h)continue;
                    item=Item(window,target);
                    if(item!=null)break;
                }
            }
            if(item==null || !item.Current.IsEnabled || item.Current.Name!=target || !StillSelected() || !Unchanged())return false;
            if(Pattern<SelectionItemPattern>(item,SelectionItemPattern.Pattern) is {} select)select.Select();
            else if(Pattern<InvokePattern>(item,InvokePattern.Pattern) is {} invoke)invoke.Invoke();
            else return false;
            await Task.Delay(250);
            if(Unchanged() && expand.Current.ExpandCollapseState==ExpandCollapseState.Expanded)expand.Collapse();
            expand=null;
            for(int i=0;i<6 && Unchanged();i++){
                if(Selector(root) is {} confirmed && Value(confirmed)==target)return true;
                await Task.Delay(150);
            }
            return false;
        }finally{
            try{
                if(expand!=null && Unchanged() && expand.Current.ExpandCollapseState==ExpandCollapseState.Expanded)expand.Collapse();
                if(opened && prefs && Unchanged() && Settings()){
                    var back=Button(root,"Torna indietro","Go back");
                    if(back!=null && back.Current.IsEnabled && Unchanged())
                        Pattern<InvokePattern>(back,InvokePattern.Pattern)?.Invoke();
                }
            }catch{}
        }
    }
}

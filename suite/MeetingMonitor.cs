using System.Diagnostics;
using System.Windows.Automation;
using System.Text.Json;
using System.Text.RegularExpressions;

// Accessibility/UI Automation never runs on the render, input or WPF thread.
internal static class MeetingMonitor
{
    internal sealed record Entry(CallState State, nint Window, bool Visible, bool Focused, long Seen,
        Action<CallKey,bool> Send);
    static readonly object gate = new();
    static readonly Dictionary<string,Entry> entries = new();
    static readonly CancellationTokenSource stop = new();
    static string? recent;
    static long left, debounce;
    static nint recentWindow;
    static bool panel;
    static nint foreground;
    static bool browser;
    static readonly HashSet<string> browsers = new(StringComparer.OrdinalIgnoreCase) {
        "chrome","msedge","brave","chrome_proxy","msedge_proxy","brave_proxy"
    };
    [DllImport("user32.dll")] static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool IsIconic(nint h);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(nint h);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint h,out int pid);
    [DllImport("user32.dll")] static extern int GetWindowLongW(nint h,int index);
    [DllImport("user32.dll")] static extern bool GetWindowRect(nint h,out Bounds rect);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(nint h,int attribute,out int result,int size);
    struct Bounds { public int Left,Top,Right,Bottom; }
    delegate bool EachWindow(nint h,nint arg);
    [DllImport("user32.dll")] static extern bool EnumWindows(EachWindow callback,nint arg);
    static bool Visible(nint h) => IsWindowVisible(h) && !IsIconic(h) &&
        (DwmGetWindowAttribute(h,14,out int cloaked,4)!=0 || cloaked==0);
    static bool Compact(nint h) => (GetWindowLongW(h,-20)&8)!=0 && GetWindowRect(h,out var b)
        && b.Right-b.Left is > 120 and <= 1060 && b.Bottom-b.Top is > 60 and <= 800;
    static string Name(nint h)
    {
        try {
            GetWindowThreadProcessId(h,out int pid);
            using var p = Process.GetProcessById(pid);
            return p.ProcessName;
        } catch { return ""; }
    }
    internal static string? Service(string name) => name.ToLowerInvariant() switch {
        "ciscocollabhost" or "webex" or "atmgr" or "webexmta" or "webexhost" => "Webex",
        "teams" or "ms-teams" => "Teams",
        "zoom" or "cpthost" => "Zoom",
        _ => null
    };
    internal static void Start()
    {
        Meeting.Dispatch = Dispatch;
        _ = Task.Run(() => MeetingBridge.Listen(stop.Token));
        _ = Task.Run(() => Watch(stop.Token));
    }
    internal static void Stop() { Meeting.Dispatch = null; stop.Cancel(); }
    internal static void Update(string slot,string id,string service,bool joined,bool pip,int caps,int on,
        bool visible,bool focused,nint window,Action<CallKey,bool> send)
    {
        long now = Environment.TickCount64;
        lock(gate) {
            if (entries.Count >= 32 && !entries.ContainsKey(slot)) return;
            entries.TryGetValue(slot,out var old);
            long start = old != null && old.State.Id == id && old.State.Joined == joined ? old.State.Started : now;
            caps &= joined ? 511 : 3;
            var state = new CallState(id,service,joined,pip,(CallKey)caps,(CallKey)(on & caps),start);
            entries[slot] = new(state,window,visible,focused,now,send);
        }
    }
    internal static void Remove(string slot) { lock(gate) entries.Remove(slot); }
    internal static void Probe()
    {
        lock(gate) entries.Values.Single().Send(CallKey.Mic,false);
    }
    internal static void Tick(nint h,bool inPanel)
    {
        lock(gate) {
            if (entries.Count==0 && Meeting.Current == null && !Meeting.InBackground) return;
            if (foreground != h) { foreground=h; browser=browsers.Contains(Name(h)); }
            Select(h,inPanel,browser,Environment.TickCount64);
        }
    }
    internal static void Select(nint h,bool inPanel,bool web,long now)
    {
        panel = inPanel;
        CallState? active=null, floating=null;
        int pipCount=0;
        // A web page can report blur just before Quick Settings takes focus.
        // Keep that short grace period only on the same foreground window.
        if (!panel && h!=0 && h!=recentWindow) recent=null;
        foreach (var slot in entries.Where(p=>now-p.Value.Seen>3900).Select(p=>p.Key).ToArray())
            entries.Remove(slot);
        foreach (var e in entries.Values.OrderByDescending(x=>x.Seen)) {
            bool native=e.Window!=0;
            bool visible=native ? Visible(e.Window) : e.Visible;
            bool pip=e.State.Pip && (!native || (visible && Compact(e.Window)));
            bool focus=visible && (native ? e.Window==h : web && e.Focused);
            if (focus || (panel && visible && recent==e.State.Id && (now-left < 800 || Meeting.Current?.Id==recent))) {
                active=e.State;
                if (focus) recentWindow=h;
                recent=e.State.Id;
                left=now;
                break;
            }
            if (pip) {
                pipCount++;
                if (floating==null || e.State.Id==Meeting.Current?.Id) floating=e.State;
            }
        }
        if (active==null && !panel && ((h!=0 && !web) || now-left>800)) recent=null;
        // Heartbeats from another PiP must not change the command target.
        if (active==null && (pipCount==1 || floating?.Id==Meeting.Current?.Id)) active=floating;
        Meeting.InBackground = active==null && entries.Count>0;
        Meeting.Current = active;
    }
    static void Dispatch(CallState state,CallKey key)
    {
        lock(gate) {
            var now=Environment.TickCount64;
            if (now<debounce || GetForegroundWindow()!=foreground || Meeting.Current?.Id!=state.Id) return;
            var e=entries.Values.FirstOrDefault(e=>e.State.Id==state.Id);
            if (e==null || now-e.Seen>2000 || e.State.Joined!=state.Joined ||
                !e.State.Has(key) || e.State.Active(key)!=state.Active(key)) return;
            debounce=now+450;
            e.Send(key,panel);
        }
    }

    static readonly Lazy<Dictionary<string,string>> names = new(() => {
        var path=Path.Combine(MeetingBridge.Folder,"labels.json");
        var labels=JsonSerializer.Deserialize<Dictionary<string,string[]>>(File.ReadAllText(path))!;
        return labels.SelectMany(p=>p.Value.Select(name=>(name,p.Key))).ToDictionary(t=>t.name,t=>t.Key);
    });
    static readonly Dictionary<string,int> bits = new() {
        ["mic"]=1, ["cam"]=2, ["share"]=4, ["hand"]=8, ["leave"]=16,
        ["chat"]=32, ["react"]=64, ["people"]=128, ["captions"]=256, ["join"]=512
    };
    internal sealed class Buttons
    {
        internal readonly Dictionary<int,AutomationElement> Targets=new();
        internal int Seen, On, Caps;
        internal bool Joined => (Seen & 16)!=0;
        internal bool Recognized => (Seen & 3)!=0 && (Seen & (16|512))!=0;
        internal void Add(string name, bool enabled, AutomationElement button)
        {
            if (name.Length>110) return;
            name=Regex.Replace(name.Trim().ToLowerInvariant().Replace('’','\''),@"\s+"," ");
            name=Regex.Replace(name,@"\s*\((?:(ctrl|alt|shift|control)[^)]*|\d+)\)$","").Trim();
            if (!names.Value.TryGetValue(name,out var label)) return;
            int bit=bits[Regex.Replace(label,"On$|Off$","")];
            if ((Seen & bit)!=0 || !enabled) { Targets.Remove(bit); Caps &= ~bit; }
            else { Targets[bit]=button; Caps |= bit; }
            Seen |= bit;
            if (label.EndsWith("On",StringComparison.Ordinal)) On |= bit;
        }
    }
    static Buttons Scan(nint h)
    {
        var root=AutomationElement.FromHandle(h);
        Condition filter = new AndCondition(new PropertyCondition(AutomationElement.IsOffscreenProperty,false),
            new OrCondition(new[] {ControlType.Button,ControlType.SplitButton,ControlType.CheckBox}
                .Select(c=>(Condition)new PropertyCondition(AutomationElement.ControlTypeProperty,c)).ToArray()));
        var cache = new CacheRequest();
        cache.Add(AutomationElement.NameProperty);
        cache.Add(AutomationElement.IsEnabledProperty);
        cache.Add(AutomationElement.IsInvokePatternAvailableProperty);
        cache.Add(AutomationElement.IsTogglePatternAvailableProperty);
        void Collect(AutomationElement toolbar,Buttons result)
        {
            foreach(AutomationElement el in toolbar.FindAll(TreeScope.Descendants,filter)) {
                bool enabled=el.Cached.IsEnabled && ((bool)el.GetCachedPropertyValue(AutomationElement.IsInvokePatternAvailableProperty) ||
                    (bool)el.GetCachedPropertyValue(AutomationElement.IsTogglePatternAvailableProperty));
                result.Add(el.Cached.Name,enabled,el);
            }
        }
        using(cache.Activate()) {
            if(Service(Name(h))=="Webex") {
                // Webex's Qt container can repeat 100+ window branches. The
                // meeting controls live in WQuickView children on current builds.
                GetWindowThreadProcessId(h,out int pid);
                var owner=new PropertyCondition(AutomationElement.ProcessIdProperty,pid);
                filter=new AndCondition(owner,filter);
                var views=new AndCondition(owner,new PropertyCondition(AutomationElement.ClassNameProperty,"WQuickView"));
                var quick=new Buttons();
                foreach(AutomationElement child in root.FindAll(TreeScope.Children,views)) Collect(child,quick);
                if(quick.Recognized) return quick;
            }
            // Older clients and layouts without the Qt toolbar.
            var result=new Buttons();
            Collect(root,result);
            return result;
        }
    }
    static void Invoke(nint h,string id,string service, Buttons seen,CallKey key,bool fromPanel,long sent)
    {
        try {
            if(Environment.TickCount64-sent>1500 || !Visible(h) || Service(Name(h))!=service || Meeting.Current?.Id!=id) return;
            var b=Scan(h);
            int k=(int)key;
            if(!b.Recognized || b.Joined!=seen.Joined || ((b.On^seen.On)&k)!=0 ||
                !b.Targets.TryGetValue(k,out var target) || !seen.Targets.TryGetValue(k,out var prior) ||
                !Automation.Compare(target,prior) || !target.Current.IsEnabled || target.Current.IsOffscreen) return;
            lock(gate) {
                if (Environment.TickCount64-sent>1500 || Meeting.Current?.Id!=id || !Visible(h) || GetForegroundWindow()!=foreground ||
                    (foreground!=h && !Compact(h) && !(fromPanel && panel))) return;
            }
            if(target.TryGetCurrentPattern(InvokePattern.Pattern,out var p)) ((InvokePattern)p).Invoke();
            else if(target.TryGetCurrentPattern(TogglePattern.Pattern,out var t)) ((TogglePattern)t).Toggle();
        } catch { /* Provider changed during the click. Never fall back to global shortcuts. */ }
    }
    static async Task Watch(CancellationToken token)
    {
        var known = new Dictionary<nint,(string id,string service,long seen,bool joined)>();
        var processes = new Dictionary<int,string?>();
        long nextPoll=0, refresh=0;
        nint last=0;
        while(!token.IsCancellationRequested) {
            nint front=GetForegroundWindow();
            long now=Environment.TickCount64;
            if(now>=refresh) { processes.Clear(); refresh=now+12000; }
            var candidates=new HashSet<nint>(known.Keys);
            if(front!=last || now>=nextPoll) {
                last=front;
                if(Service(Name(front))!=null) candidates.Add(front);
                if(now>=nextPoll) {
                    nextPoll=now+2400;
                    EnumWindows((h,_)=>{
                        if(!Visible(h) || !Compact(h)) return true;
                        GetWindowThreadProcessId(h,out var pid);
                        if (!processes.TryGetValue(pid,out var svc)) processes[pid]=svc=Service(Name(h));
                        if(svc!=null) candidates.Add(h);
                        return true;
                    },0);
                }
            }
            foreach (var h in candidates) {
                string slot="app:"+h;
                bool existing=known.TryGetValue(h,out var old);
                var service=Service(Name(h));
                if(service == null || !IsWindowVisible(h) || (existing && service!=old.service)) {
                    Remove(slot); known.Remove(h); continue;
                }
                bool visible=Visible(h), pip=visible && Compact(h);
                if(!visible && existing) {
                    Update(slot,old.id,service,old.joined,false,0,0,false,false,h,(_,_)=>{});
                    continue;
                }
                if (!visible) continue;
                try {
                    var b=Scan(h);
                    if (b.Recognized) {
                        var id=existing && b.Joined==old.joined ? old.id : Guid.NewGuid().ToString();
                        known[h]=(id,service,Environment.TickCount64,b.Joined);
                        Update(slot,id,service,b.Joined,pip,b.Caps,b.On,true,h==front,h,
                            (key,p)=>{
                                long sent=Environment.TickCount64;
                                _=Task.Run(()=>Invoke(h,id,service,b,key,p,sent));
                            });
                        continue;
                    }
                } catch { /* Inaccessible, closed or starting. */ }
                if(existing && now-old.seen<2100)
                    Update(slot,old.id,service,old.joined,pip,0,0,visible,h==front,h,(_,_)=>{});
                else { known.Remove(h); Remove(slot); }
            }
            await Task.Delay(candidates.Count>0 ? 715 : 540,token);
        }
    }
}

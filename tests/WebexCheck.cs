using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

// Run the actual desktop scanner without invoking an action. Only numeric
// flags, timings and Webex window metadata are printed. No titles or labels.
internal static class WebexCheck
{
    [DllImport("user32.dll")] static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool IsIconic(nint h);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(nint h);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint h,out int pid);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(nint h,StringBuilder s,int n);
    delegate bool EachWindow(nint h,nint arg);
    [DllImport("user32.dll")] static extern bool EnumWindows(EachWindow callback,nint arg);
    internal static int Run()
    {
        var watch=Stopwatch.StartNew();
        var windows=new List<nint>();
        var processes=Process.GetProcesses().Where(p=>p.ProcessName.ToLowerInvariant() is
            "ciscocollabhost" or "webexhost" or "atmgr" or "webex" or "webexmta").Select(p=>p.Id).ToHashSet();
        EnumWindows((h,_)=>{
            if(!IsWindowVisible(h)) return true;
            GetWindowThreadProcessId(h,out int pid);
            if(!processes.Contains(pid)) return true;
            var s=new StringBuilder(128);
            GetClassName(h,s,128);
            Console.WriteLine($"window={h} class={s} foreground={h==GetForegroundWindow()} minimized={IsIconic(h)}");
            if(!IsIconic(h)) windows.Add(h);
            return true;
        },0);
        if(windows.Count==0) return 2;
        var task=Task.Run(()=>{
            var monitor=Assembly.Load("FarinaBook").GetType("MeetingMonitor",true);
            foreach(var h in windows) {
                try {
                    const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Static;
                    var visible=monitor.GetMethod("Visible",flags).Invoke(null,new object[]{h});
                    Console.WriteLine($"inspect={h} visible={visible} elapsed={watch.ElapsedMilliseconds}");
                    var data=monitor.GetMethod("Scan",flags).Invoke(null,new object[]{h});
                    int Value(string key)=>(int)data.GetType().GetField(key,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(data);
                    Console.WriteLine($"scan ms={watch.ElapsedMilliseconds} seen={Value("Seen")} caps={Value("Caps")} on={Value("On")}");
                } catch(Exception e) {Console.WriteLine(e.GetBaseException().GetType().Name+" @ "+e.GetBaseException().TargetSite?.Name);}
            }
        });
        if (!task.Wait(20000)) { Console.WriteLine("Webex accessibility timeout");return 3; }
        return 0;
    }
}

using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Automation;

// Exercise the shipping UIA scan on our own temporary window. No process
// discovery, simulated keyboard input or interaction with installed clients.
internal static class MeetingFixture
{
    [STAThread] static int Main(string[] args)
    {
        if (args.SequenceEqual(new[]{"--inspect-webex"})) return WebexCheck.Run();
        var app=new Application();
        var controls=new StackPanel();
        var window=new Window { Width=230, Height=248, Title="FarinaBook offline test", Content=controls,
            ShowInTaskbar=false, ShowActivated=false, WindowStartupLocation=WindowStartupLocation.CenterScreen };
        int exit=1;
        string[][] cases=[
            ["Attiva audio","Avvia video","Lascia riunione"],
            ["Mute (Ctrl+M)","Stop video","Share content","Raise hand","Leave meeting"],
            ["Attiva microfono","Disattiva videocamera","Condividi","Alza la mano","Esci dalla riunione"],
            ["Unmute (Alt+A)","Start video (Alt+V)","Share screen","Lower hand","Leave"],
            ["Disattiva audio","Avvia video","Partecipa alla riunione"]
        ];
        window.ContentRendered+=async (_,_)=>{
            try {
                var h=new WindowInteropHelper(window).Handle;
                var type=Assembly.Load("FarinaBook").GetType("MeetingMonitor",true);
                const BindingFlags fields=BindingFlags.NonPublic|BindingFlags.Instance;
                var scan=type.GetMethod("Scan",BindingFlags.Static|BindingFlags.NonPublic);
                foreach(var names in cases) {
                    controls.Children.Clear();
                    foreach(var name in names) controls.Children.Add(new Button{Content=name,Height=35});
                    window.UpdateLayout();
                    await Task.Delay(150);
                    await Task.Run(()=>{
                        var data=scan.Invoke(null,new object[]{h});
                        var result=data.GetType();
                        int caps=(int)result.GetField("Caps",fields).GetValue(data);
                        int on=(int)result.GetField("On",fields).GetValue(data);
                        if(caps!=(names[2]=="Lascia riunione" ? 19 : names.Length==3 ? 515:31) ||
                            !(bool)result.GetProperty("Recognized",fields).GetValue(data))
                            throw new Exception($"Missing controls. Caps={caps}, On={on}");
                        Console.WriteLine($"Recognized {names.Length} controls. Caps={caps}, On={on}");
                    }).WaitAsync(TimeSpan.FromSeconds(5));
                }
                exit=0;
            } catch(Exception e) { Console.Error.WriteLine(e); }
            finally { window.Close(); }
        };
        app.Run(window);
        return exit;
    }
}

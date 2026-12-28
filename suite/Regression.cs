using WindowsTouchBar.Events;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

// Offline checks. Never load the user's data or register a physical device.
partial class FarinaBook
{
    static void CheckPanels(Action<bool,string> require)
    {
        foreach (var model in new[] { "13,2", "13,3", "14,2", "14,3" })
        {
            var profile = TouchBarProfile.Identify("MacBookPro" + model, PanelBinding.VBoxUsb, true);
            require(profile.Family == MacFamily.T1 && profile.Wide && !profile.CanPrepare, "T1 guard " + model);
        }
        foreach (var model in new[] { "13,1", "14,1" })
        {
            var profile = TouchBarProfile.Identify("MacBookPro" + model, PanelBinding.VBoxUsb, false);
            require(profile.Family == MacFamily.NoBar && !profile.Wide && !profile.CanPrepare, "no bar " + model);
        }
        foreach (int family in new[] { 15, 16 })
        for (int id = 1; id <= 4; id++)
        {
            string model = $"MacBookPro{family},{id}";
            var profile = TouchBarProfile.Identify(" " + model + " ", PanelBinding.VBoxUsb, true);
            require(profile.Family == MacFamily.T2 && profile.Model == model &&
                profile.Wide == (family == 15) && profile.CanPrepare, "T2 layout " + model);
            foreach (var binding in new[] { PanelBinding.Unknown, PanelBinding.Missing, PanelBinding.Multiple, PanelBinding.OtherDriver })
                require(!TouchBarProfile.Identify(model, binding, true).CanPrepare, "missing or ambiguous USB " + model);
        }
        var unrecognized = TouchBarProfile.Identify("MacBookPro15,123-private", PanelBinding.Missing, false);
        require(unrecognized.Family == MacFamily.Unknown && !unrecognized.Wide && !unrecognized.Report().Contains("private"), "exact model and redaction");
        require(!TouchBarProfile.Identify(null,PanelBinding.VBoxUsb,true).CanPrepare &&
            !TouchBarProfile.Identify("MacBookPro15,12",PanelBinding.VBoxUsb,true).CanPrepare,"unknown model fails closed");
        using (var json = System.Text.Json.JsonDocument.Parse(unrecognized.Report()))
        {
            var root = json.RootElement;
            require(root.GetProperty("model").GetString()=="Unknown" &&
                root.GetProperty("version").GetString()==HardwareSetup.Version &&
                root.GetProperty("physicalTest").GetString()=="Not run" &&
                root.EnumerateObject().Count()==8,"diagnostics fields");
        }
        require(TouchBarProfile.BindingFor(0,0) == PanelBinding.Missing && TouchBarProfile.BindingFor(1,0) == PanelBinding.OtherDriver &&
            TouchBarProfile.BindingFor(2,1) == PanelBinding.Multiple && TouchBarProfile.BindingFor(1,1) == PanelBinding.VBoxUsb, "one live display");

        const TouchEventType down = TouchEventType.TouchDown, move = TouchEventType.TouchMove, up = TouchEventType.TouchUp;
        var compact = new BarLayout(2008, 60);
        require(compact.Origin == 0 && compact.Route(0, down) == BarAction.Content && compact.Route(2007, up) == BarAction.Content, "physical Esc");
        var wide = new BarLayout(2170, 60);
        require(wide.Origin == 162 && wide.ContentWidth == 2008 && wide.Route(100, up) == BarAction.Cancel, "ignore orphan Esc release");
        require(wide.Route(0, down, 1, 50) == BarAction.Cancel && wide.Held && wide.Route(120, move, 1, 80) == BarAction.Cancel &&
            wide.Route(161, up, 1, 95) == BarAction.Escape && !wide.Held && wide.Route(161, up, 1, 110) == BarAction.Cancel, "Esc once on release");
        wide.Route(25,down,1,100);
        require(wide.Route(25,up,2,200) == BarAction.Cancel,"Esc cannot cross windows");
        wide.Route(25,down,1,100);
        require(wide.Route(25,up,1,6000) == BarAction.Cancel,"stale Esc after sleep");
        wide.Route(25,down);
        require(wide.Route(25,up) == BarAction.Cancel,"no foreground target");
        require(wide.Route(162, down) == BarAction.Content && wide.Route(2169, up) == BarAction.Content, "first and last control");
        wide.Route(161, down,1);
        require(wide.Route(162, move,1) == BarAction.Cancel && wide.Route(161, up,1) == BarAction.Cancel, "slide out of Esc");
        wide.Route(2111, down);
        require(wide.Route(80, up) == BarAction.Cancel, "slide into Esc");
        wide.Route(80, down,1);
        wide.Cancel();
        require(wide.Route(80, up,1) == BarAction.Cancel, "Fn or wake during Esc");
        require(!BarLayout.AcceptFrame(-1,0,false) && !BarLayout.AcceptFrame(0,5,false) &&
            !BarLayout.AcceptFrame(10,10,true) && BarLayout.AcceptFrame(10,10,false),"discard old page and closing input");
        var buffer = new System.Collections.Concurrent.ConcurrentQueue<WindowsTouchBar.Events.TouchEventArgs>();
        var pointer = new DesktopPointer(buffer,60);
        pointer.Send(100,down);
        pointer.Send(100,up);
        pointer.LostCapture();
        require(buffer.Count==2 && buffer.Last().X==100,"normal capture release");
        pointer.Send(50,down);
        pointer.Reset();
        pointer.Send(2000,up);
        require(buffer.Count==1 && buffer.Single().X==-1,"display geometry changed during tap");
        pointer.Send(80,down);
        pointer.LostCapture();
        pointer.Send(60,up);
        require(buffer.Count==1 && buffer.Single().X==-1,"capture lost during tap");
        pointer.Send(1900,down);
        pointer.Send(-1,move);
        pointer.Send(1900,up);
        require(buffer.Count==1 && buffer.Single().X==-1,"leaving surface cancels long press");
        wide.Route(2100, down);
        require(wide.Route(-1, move) == BarAction.Cancel && wide.Route(2121, up) == BarAction.Cancel &&
            wide.Route(2170, down) == BarAction.Cancel, "pointer capture lost");
        require(new BarLayout(2008, 60, true).Origin == 162, "model hint for a nonstandard width");
        foreach (var shape in new[] { (1799,60), (4097,60), (2008,59) })
        {
            bool rejected = false;
            try { _ = new BarLayout(shape.Item1, shape.Item2); } catch (ArgumentOutOfRangeException) { rejected=true; }
            require(rejected, "reject unsupported geometry");
        }
        using var content = new System.Drawing.Bitmap(2008,60);
        using var output = new System.Drawing.Bitmap(2170,60);
        content.SetPixel(0,0,System.Drawing.Color.Lime);
        content.SetPixel(2007,59,System.Drawing.Color.Blue);
        wide.Compose(output, content);
        require(output.GetPixel(162,0).G == 255 && output.GetPixel(2169,59).B == 255 &&
            output.GetPixel(12,30).B > 0, "wide frame has Esc and both content edges");
        var area = new System.Drawing.Rectangle(-1440,-30,1440,840);
        var fit = DesktopBar.Fit(area,2170,60,true);
        require(area.Contains(fit) && fit.Bottom == area.Bottom && fit.Left == area.Left, "secondary display on left");
        require(DesktopBar.Map(new(0,0),fit.Size,2170) == 0 && DesktopBar.Map(new(720,10),fit.Size,2170) == 1085 &&
            DesktopBar.Map(new(1440,10),fit.Size,2170) == -1 && DesktopBar.Map(new(20,fit.Height),fit.Size,2170) == -1 &&
            DesktopBar.Map(new(-1,0),fit.Size,2170) == -1, "desktop pointer bounds and scaling");
    }

    static void CheckTools(Action<bool,string> require)
    {
        var link = "https://example.webex.com/example/j.php?MTID=m"+new string('0',32);
        require(WebexLink.Valid(link),"canonical Webex invitation");
        foreach(string other in new[]{link.Replace("https://","http://"), link+"#",link+" ",link+"&target=other",
            link.Replace(".webex.com",".webex.com.invalid"),link.Replace("/example/","/other/"),
            link.Replace("example.webex.com","other@example.webex.com"),link+"\r\n", "file:///test.exe"})
            require(!WebexLink.Valid(other),"reject unsupported invitations");
        WebexLink.Save(link);
        require(WebexLink.Read()==link && !System.Text.Encoding.UTF8.GetString(File.ReadAllBytes("webex.bin")).Contains(link),"local invitation round trip");
        File.WriteAllBytes("webex.bin",new byte[]{1,2,3});
        require(WebexLink.Read()==null,"invalid protected invitation");
        File.Delete("webex.bin");
        require(!WebexLink.Available && WebexLink.Read()==null,"missing invitation");
        require(WorkContext.Classify("brave","Chrome_WidgetWin_1","demo.pdf - Brave")==DeskKind.Pdf &&
            WorkContext.Classify("chrome","Chrome_WidgetWin_1","demo.pdf.exe - Google Chrome")==DeskKind.None &&
            WorkContext.Classify("msedge","Chrome_WidgetWin_1","demo.pdf - Microsoft Edge")==DeskKind.Pdf,"PDF tab title");
        require(WorkContext.Classify("WINWORD","OpusApp")==DeskKind.Word && WorkContext.Classify("EXCEL","XLMAIN")==DeskKind.Excel &&
            WorkContext.Classify("POWERPNT","PPTFrameClass")==DeskKind.Slides && WorkContext.Classify("POWERPNT","screenClass")==DeskKind.Present,"Office allowlist");
        require(WorkContext.Classify("EXCEL","#32770")==DeskKind.None && WorkContext.Classify("unknown","OpusApp")==DeskKind.None,"no Office keys in dialogs");
        foreach(var game in new[]{"FortniteClient-Win64-Shipping","League of Legends","cs2","VALORANT-Win64-Shipping"}){
            var mode=WorkContext.Classify(game,"");
            require(mode==DeskKind.Game && WorkContext.KeysFor(mode).Length==0 && !new WorkContext(mode,0).Send(0),"no game shortcuts");
        }
        require(WorkContext.KeysFor(DeskKind.Slides)[2].Key==116 && WorkContext.KeysFor(DeskKind.Slides)[3].Modifier==16 &&
            WorkContext.KeysFor(DeskKind.Excel)[0].Modifier==17 && !new WorkContext(DeskKind.Word,0).Send(0),"guard foreground");
        require(!DeskTools.MaySwitch(false,true,false,false,0) && !DeskTools.MaySwitch(false,false,true,false,0) &&
            !DeskTools.MaySwitch(true,false,false,false,0) && !DeskTools.MaySwitch(false,false,false,true,0) &&
            DeskTools.MaySwitch(false,false,false,false,0),"priority for meetings, Fn and drags");
        var tools=new DeskTools();
        using var audio=new Sound();
        int Hit(int p,TouchEventType t,int s,long timestamp)=>tools.Touch(p,t,(int)((s+.5)*2008/12),2008,timestamp,audio);
        const TouchEventType down=TouchEventType.TouchDown,up=TouchEventType.TouchUp,move=TouchEventType.TouchMove;
        foreach(var pair in new[]{(3,DeskTools.Mixer),(5,DeskTools.Focus),(7,DeskTools.Game),(9,DeskTools.BeforeCall)}){
            Hit(DeskTools.Hub,down,pair.Item1,0);
            require(Hit(DeskTools.Hub,up,pair.Item1,75)==pair.Item2,"tools routing");
        }
        Hit(DeskTools.Hub,down,5,0);
        Hit(DeskTools.Hub,move,7,50);
        require(Hit(DeskTools.Hub,up,5,90)==DeskTools.Hub,"cancel across buttons");
        Hit(DeskTools.Focus,down,1,1);
        Hit(DeskTools.Focus,up,1,100);
        require(tools.Badge(10100)=="24:50","focus time");
        Hit(DeskTools.Focus,down,5,10000);
        Hit(DeskTools.Focus,up,5,10100);
        require(tools.Badge(60100)=="24:50","pause");
        var timer=new FocusTimer();
        timer.Set(5,0,true);
        require(timer.Remaining(299999)==1 && timer.Remaining(320000)==0,"deadline");
        timer.Toggle(320000);
        require(timer.Remaining(320000)==300000,"restart after expiry");
        var mixer=new DeskMixer{Channels=[new("one","Demo",.3f,false),new("two","Demo",.7f,true)]};
        mixer.Move(-1);
        require(mixer.Selected.Key=="two" && !mixer.Apply("one",.99f),"slider does not change a replacement audio session");
        foreach(int width in new[]{2008,2170}){
            require(DeskTools.Position(0,width,4,8)==0 && DeskTools.Position(width,width,4,8)==1 &&
                Math.Abs(DeskTools.Position(width/2,width,4,8)-.5)<.001,"reader slider limits");
        }
        require(DeskTools.PageAt(.5f,1)==1 && DeskTools.PageAt(0,100)==1 && DeskTools.PageAt(1,100)==100,"reader page mapping");
    }

    internal static int Regression()
    {
        testing = true;
        string original = Environment.CurrentDirectory;
        var test = Directory.CreateTempSubdirectory("FarinaBook-check-");
        int count = 0;
        void Require(bool ok, string name)
        {
            if (!ok) throw new InvalidOperationException(name);
            count++;
        }
        try
        {
            Directory.SetCurrentDirectory(test.FullName);
            CheckPanels(Require);
            CheckTools(Require);
            Require(Swipe.Tests(), "gestures");
            FnOverlay.Check();
            AppStrip.Check();
            Require(MeetingMonitor.Service("Zoom")=="Zoom" && MeetingMonitor.Service("CiscoCollabHost")=="Webex" &&
                MeetingMonitor.Service("MS-Teams")=="Teams" && MeetingMonitor.Service("chrome")==null,"app allowlist");
            var buttons = new MeetingMonitor.Buttons();
            buttons.Add("Disattiva audio (Ctrl+M)",true,null);
            buttons.Add("Start video",true,null);
            buttons.Add("Join meeting",true,null);
            Require(buttons.Recognized && !buttons.Joined && buttons.On==1,"prejoin state");
            buttons.Add("Lascia riunione",true,null);
            Require(buttons.Joined && (buttons.Caps & 511)==19,"Webex IT leave without article");
            buttons.Add("End meeting for all",true,null);
            buttons.Add("Share",false,null);
            buttons.Add("Mute",true,null);
            Require(buttons.Joined && (buttons.Caps & 511)==18,"disabled/ambiguous");
            long now=Environment.TickCount64;
            void Report(string id,bool joined,bool visible,bool focused,bool pip=false) =>
                MeetingMonitor.Update(id,id,"Webex",joined,pip,511,3,visible,focused,0,(_,_)=>{});
            void Select(bool panel=false,bool web=true) => MeetingMonitor.Select(100,panel,web,now);
            Report("a",false,true,true);
            Select();
            Require((int)Meeting.Current.Caps==3,"lobby allowed mask");
            Report("a",true,true,true);
            Select();
            var active=Meeting.Current;
            Report("a",true,true,false);
            MeetingMonitor.Select(0,false,false,now);
            Select(true,false);
            Require(Meeting.Current==active,"Win+A keeps foreground through transient focus loss");
            Select(false,false);
            Require(Meeting.Current==null && Meeting.InBackground,"Home on app switch");
            Select(true,false);
            Require(Meeting.Current==null,"Win+A after switching to another app");
            Report("a",true,true,true);
            Select();
            Report("a",true,true,false);
            MeetingMonitor.Select(101,false,true,now);
            Select(true,false);
            Require(Meeting.Current==null,"other browser window clears previous meeting");
            Report("a",true,false,false,true);
            Select(false,false);
            Require(Meeting.Current?.Pip==true,"PiP");
            Report("secondPip",true,false,false,true);
            Select(false,false);
            Require(Meeting.Current?.Id=="a","second PiP must not steal controls");
            MeetingMonitor.Remove("secondPip");
            Report("b",true,true,true);
            Select();
            Require(Meeting.Current?.Id=="b","foreground priority");
            var bar=new MeetingBar();
            int commands=0;
            Meeting.Dispatch=(_,key)=>commands++;
            void Touch(TouchEventType type,int x,long tick) => bar.Touch(Meeting.Current,type,x,2008,tick,_=>{});
            void Hold(int duration) {
                Touch(TouchEventType.TouchDown,1888,0);
                Touch(TouchEventType.TouchUp,1888,duration);
            }
            Hold(1199);
            Touch(TouchEventType.TouchDown,1888,0);
            Touch(TouchEventType.TouchMove,700,460);
            Touch(TouchEventType.TouchUp,1888,1599);
            Require(commands==0,"short or cancelled leave");
            Touch(TouchEventType.TouchDown,1888,0);
            MeetingMonitor.Update("b","b","Webex",true,false,3,3,true,true,0,(_,_)=>{});
            Select();
            Touch(TouchEventType.TouchMove,1888,1000);
            Report("b",true,true,true);
            Select();
            Touch(TouchEventType.TouchUp,1888,1450);
            Require(commands==0,"leave cancelled when toolbar disappears");
            Hold(1400);
            Require(commands==1,"hold to leave");
            Touch(TouchEventType.TouchDown,460,0);
            MeetingMonitor.Remove("b");
            Select();
            Touch(TouchEventType.TouchUp,460,300);
            Require(commands==1,"session changed");
            MeetingMonitor.Select(100,false,true,now+6000);
            Require(Meeting.Current==null && !Meeting.InBackground,"heartbeat expired");
            Meeting.Dispatch=null;
            foreach (int length in new[]{-1,0,1,4097}) {
                using var bad=new MemoryStream(BitConverter.GetBytes(length));
                bool rejected=false;
                try { MeetingBridge.Read(bad,CancellationToken.None).GetAwaiter().GetResult(); }
                catch(InvalidDataException) { rejected=true; }
                Require(rejected,"reject invalid message length");
            }
            MeetingBridge.Check().GetAwaiter().GetResult();
            Require(MeetingBridge.Forward("chrome-extension://other/").GetAwaiter().GetResult()==2,"origin");
            var win = new FarinaBook();
            var box = win.Box(win.root, 0, 0, 30, 30, 0, Brushes.Transparent);
            int clicks = 0;
            win.Click(box, () => clicks++, "dummy");
            ((Border)box.Parent).RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
                { RoutedEvent = UIElement.MouseLeftButtonUpEvent });
            Require(clicks == 0, "orphan mouse-up");
            win.Close();

            var left = new Rect(-1920, -160, 1920, 1040);
            var position = ClampToWorkArea(left, new Point(-1600, 880), 356, 400);
            Require(position == new Point(-1920, 468), "monitor left of primary");
            Require(ClampToWorkArea(left,new Point(-480,0),356,400).Y == -160, "monitor above primary");

            File.WriteAllText("status.txt", "Live 2008x60 frame=100");
            Require(HaloEngine.Status == "", "stale log");
            using (var channel = new PanelLink())
            {
                channel.Online("Live frame=101");
                Require(channel.Status == "Live frame=101", "live heartbeat");
                channel.Offline();
                Require(channel.Status.Length == 0, "transport dropped");
                channel.Reconnect();
                Require(channel.WaitForRetry(CancellationToken.None, 1000) && !channel.TakeReconnect(), "retry consumed once");
                channel.Reconnect();
                Require(channel.TakeReconnect() && !channel.TakeReconnect(), "connected reset");
                channel.Edit(); channel.Edit();
                Require(channel.TakeEdit() && !channel.TakeEdit(), "duplicate picker requests");
                Require(!channel.WaitForRetry(new CancellationToken(true), 1000), "worker stop");
            }
            Require(!File.Exists("reconnect.flag") && !File.Exists("open-favorites.flag"), "no stale commands");

            const string file = "preferiti.json";
            foreach (string input in new[]{"[null]", "{", "null", "[{}]", "[{\"Name\":\"\",\"Path\":\"app\"}]"})
            {
                File.WriteAllText(file, input);
                var favorites = new Favorites();
                favorites.Load(false);
                Require(favorites.Tiles.Length == 0 && favorites.Note != "" && File.ReadAllText(file) == input, "invalid list");
            }
            var store = new Favorites();
            File.Delete(file);
            store.Save([]);
            store.Save([new Entry("Game", global::Favorites.Fortnite)]);
            Require(global::Favorites.Parse(File.ReadAllText(file)).Single().Path == global::Favorites.Fortnite, "Epic favorite");
            Require(File.ReadAllText(file + ".bak") == "[]", "backup");
            File.WriteAllText(file, "{");
            var recovered = new Favorites();
            recovered.Load(false);
            recovered.Save([]);
            Require(File.ReadAllText(file + ".damaged") == "{" && File.ReadAllText(file + ".bak") == "[]", "recovery");
            var queue = new Adjustments();
            var calls = new List<int>();
            Task Apply(bool keys, int n)
            {
                calls.Add(keys ? -n : n);
                if (calls.Count == 1)
                {
                    _ = queue.Set(false, 40, Apply, Fail);
                    _ = queue.Set(true, 10, Apply, Fail);
                    _ = queue.Set(true, 30, Apply, Fail);
                }
                return Task.CompletedTask;
            }
            void Fail(Exception e) => throw new InvalidOperationException("slider queue", e);
            queue.Set(false, 15, Apply, Fail).GetAwaiter().GetResult();
            Require(!queue.Running && calls.SequenceEqual(new[]{15,-30,40}), "both slider targets");
            File.WriteAllText("ready.txt", HardwareSetup.Version);
            Require(!HardwareSetup.Installed(test.FullName), "incomplete build");
            foreach(string name in new[]{"FarinaBook.exe","FarinaBook.dll","HaloDeck.dll","HidSharp.dll","FarinaBook.deps.json","FarinaBook.runtimeconfig.json"})
                File.WriteAllText(name, "fixture");
            Require(HardwareSetup.Installed(test.FullName), "complete manifest");
            File.WriteAllText("ready.txt", "0.8.0");
            Require(!HardwareSetup.Installed(test.FullName), "obsolete marker");
            Console.WriteLine($"Passed {count} checks plus Fn and strip tests.");
            return 0;
        }
        catch (Exception e)
        {
            Console.Error.WriteLine(e);
            return 1;
        }
        finally
        {
            Directory.SetCurrentDirectory(original);
            foreach (var f in test.GetFiles()) f.Delete();
            test.Delete();
        }
    }
}

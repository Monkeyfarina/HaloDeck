using WindowsTouchBar.Events;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

// Offline checks. Never load the user's data or register a physical device.
partial class FarinaBook
{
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

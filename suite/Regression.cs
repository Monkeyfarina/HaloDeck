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

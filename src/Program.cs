using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Collections.Concurrent;
using WindowsTouchBar.Device;
using WindowsTouchBar.Events;
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("FarinaBook")]
class HaloDeck
{
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern void keybd_event(byte k, byte s, uint flags, UIntPtr info);
    [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
    static void Log(string s)
    {
        try { File.WriteAllText("status.txt", DateTime.Now + " " + s); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Debug.WriteLine(e.Message); }
    }
    [STAThread]
    static int Main(string[] args) => Run(args, CancellationToken.None);
    internal static int Run(string[] args, CancellationToken stop, PanelLink? link = null)
    {
        bool embedded = stop.CanBeCanceled;
        if (!embedded)
        {
            Directory.SetCurrentDirectory(AppContext.BaseDirectory);
            if (args.Contains("--meeting-preview")) { MeetingBar.Preview(args.Contains("--wide")); return 0; }
            if (args.SequenceEqual(["--tools-preview"])) { DeskTools.Preview(); return 0; }
            if (args.SequenceEqual(["--test-reader"])) {
                try { Task.Run(DeskReader.Check).GetAwaiter().GetResult(); return 0; }
                catch(Exception error){ Console.Error.WriteLine(error.GetType().Name+" "+error.HResult); return 1; }
            }
            if (args.SequenceEqual(["--check-favorites"])) {
                if(!File.Exists("offline-check.flag"))return 3;
                var store=new Favorites();
                store.Load(false);
                var room=store.Tiles.SingleOrDefault(t=>t.App.Path==WebexLink.Id);
                if(room==null || WebexLink.Read()==null)return 3;
                room.Image.Save("webex-icon.png",ImageFormat.Png);
                using var icons=new Bitmap(2008,60);
                using(var gfx=Graphics.FromImage(icons)){
                    gfx.Clear(Color.Black);
                    var apps=new AppStrip(2008); apps.Reset(store.Tiles.Length);
                    apps.Draw(gfx,store.Tiles,Color.LightSkyBlue);
                }
                icons.Save("favorites-check.png",ImageFormat.Png);
                return 0;
            }
            if (args.Contains("--prepare") || args.Contains("--verify-build"))
                return HardwareSetup.Run(args.Contains("--verify-build"));
            if (args.Contains("--installed"))
            {
                string data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HaloDeck", "Data");
                Directory.CreateDirectory(data);
                Directory.SetCurrentDirectory(data);
            }
        }
        if (args.Contains("--check-picker"))
        {
            if (File.Exists("preferiti.json") || !File.Exists("picker-test-only"))
                return 3;
            new Favorites().SelectApps(true);
            return 0;
        }
        // Exercise the real preview form with simulated data even while the physical renderer is running.
        bool smoke = args.Contains("--smoke-desktop");
        bool desktop = args.Contains("--desktop");
        bool test = smoke || args.Contains("--test");
#if !HARDWARE
        desktop = true;
#endif
        if (test)
            desktop = smoke;
        bool enablePreview = args.Contains("--browser-preview");
        using var unique = new Mutex(true, "Local" + (char)92 + (test ? "HaloDeckCheck" : "HaloDeckPanel"), out var first);
        if (!first && !test && !embedded)
            MessageBox.Show(UiLanguage.T("HaloDeck è già in esecuzione. Chiudi la barra attiva prima di cambiare modalità.", "HaloDeck is already running. Close it before switching modes."), "HaloDeck");
        if (!first)
            return 2;
        try
        {
            Log("Opening");
            var q = new ConcurrentQueue<TouchEventArgs>();
            using var dev = test || desktop ? null : new PanelSession(q);
            using var tray = !embedded && !test && !desktop ? new NotifyIcon { Icon = SystemIcons.Application, Text = "HaloDeck", Visible = true, ContextMenuStrip = new ContextMenuStrip() } : null;
            bool quitting = false;
            if (tray != null)
                tray.ContextMenuStrip!.Items.Add(UiLanguage.T("Esci", "Quit"), null, (_, _) => quitting = true);
            bool modelNeedsEscape = !test && (!desktop || !embedded) &&
                TouchBarProfile.Identify(TouchBarProfile.ReadModel(), PanelBinding.Unknown, false).Wide;
            bool wide = args.Contains("--wide") || modelNeedsEscape;
            int frameWidth = dev?.Width ?? (wide ? BarLayout.Wide : BarLayout.Compact);
            int h = dev?.Height ?? BarLayout.Height;
            var layout = new BarLayout(frameWidth, h, modelNeedsEscape);
            int w = layout.ContentWidth;
            int target = Array.IndexOf(args, "--display");
            string? screenId = target >= 0 ? args.ElementAtOrDefault(target + 1) : null;
            if (smoke && args.Contains("--dock")) screenId = Screen.PrimaryScreen!.DeviceName;
            using var window = desktop ? new DesktopBar(frameWidth, h, q, smoke, screenId) : null;
            using var content = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using var wideFrame = layout.Origin == 0 ? null : new Bitmap(frameWidth, h, PixelFormat.Format32bppArgb);
            var bmp = wideFrame ?? content;
            using var font = new Font("Segoe UI Semibold", 24, FontStyle.Regular, GraphicsUnit.Pixel);
            using var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            Color[][] palettes ={
 new[]{Color.FromArgb(135,197,247),Color.FromArgb(236,241,247),Color.FromArgb(177,196,216)},
 new[]{Color.FromArgb(149,209,196),Color.FromArgb(239,244,242),Color.FromArgb(172,196,190)},
 new[]{Color.FromArgb(225,193,148),Color.FromArgb(245,241,235),Color.FromArgb(199,190,181)}};
            var display=new DisplayLight(); if(test){display.Level=42;foreach(int idx in Enumerable.Range(0,5))if(DisplayLight.HomeSlot((int)(w*(10.5+idx)/15),w)!=(idx==0?12:idx+7))throw new Exception("Home mapping");}
 int Slot(int x,int screen)=>screen==0?DisplayLight.HomeSlot(x,w): Math.Clamp(x, 0, w - 1) * (screen == 3 ? 13 : 12) / w;
            int FunctionKey(int x) => Slot(x, 3) == 0 ? 0 : 111 + Slot(x, 3);
            if (test)
            {
                foreach (int widthIndex in Enumerable.Range(0, 13))
                {
                    int center = (2 * widthIndex + 1) * w / 26;
                    if (FunctionKey(center) != (widthIndex == 0 ? 0 : 111 + widthIndex))
                        throw new Exception("Mapping");
                }
            }
            int page = 0, shownPage = -1, theme = 0, down = -1, cpu = 0, touches = 0;
            var strip = new AppStrip(w);
            Tile[]? visible = null;
            int lastFavorites = -1;
            if (test)
                AppStrip.Check();
            var privacy = new Privacy();
            if (!test)
                privacy.Read();
            else
                privacy.Mic = privacy.Cam = 1;
            var light = new Light();
            var fav = new Favorites();
            if (test)
            {
                light.Level = 65;
            }
            else
            {
                _ = Task.Run(() => light.Change(0));
                Favorites.Sta(() => fav.Load(false));
            }
            using var sound = new Sound();
            if (!test)
                sound.Refresh();
            else
                sound.Level = .42f;
            var player = new Player();
            if (!test)
                _ = Task.Run(() => player.Watch(stop));
            int back = 0, drag = 0;
            long timeout = 0, hold = 0;
            double brightnessPreview = 0;
            double preview = 0;
            Track origin = Track.Empty;
            string opened = "";
            const float inset = 32;
            using var browser = new BrowserPreview();
            var scrub = new ScrubQueue(player);
            var callBar = new MeetingBar();
            var tools = new DeskTools();
            long nextDraw=0, nextStatus=0, nextLog=0, nextAudio=0, nextPrivacy=0, nextLight=0;
            long sent=0;
            int lastPage=-1;
            bool badgeShown=false;
            void DiscardInput()
            {
                tools.Cancel();
                q.Clear();
                layout.Cancel();
                callBar.Cancel();
                down = -1;
                drag = 0;
                browser.Dispose();
            }
            string? lastCall = null;
            bool wasBackground = false;
            var fn = new FnOverlay(); if (test) FnOverlay.Check();
            float Ratio(int x, int left, int right) => Math.Clamp((x - w * left / 12f - inset) / (w * (right - left) / 12f - 2 * inset), 0, 1);
            string TimeText(double seconds)
            {
                var span = TimeSpan.FromSeconds(seconds);
                return ((int)span.TotalMinutes) + ":" + span.Seconds.ToString("00");
            }
            if (test)
            {

                if (Ratio((int)(w * 3 / 12f + inset), 3, 9) != 0 || Ratio((int)Math.Ceiling(w * 9 / 12f - inset), 3, 9) != 1 || Ratio(w / 2, 3, 9) != .5f)
                    throw new Exception("Scrub geometry");
                if (Ratio(0, 2, 10) != 0 || Ratio(w, 2, 10) != 1 || Math.Abs(Ratio(w / 2, 2, 10) - .5) > .001)
                    throw new Exception("Slider");
            }
            GetSystemTimes(out long i, out long k, out long u);
            for (int frame = 0; !stop.IsCancellationRequested && (test || embedded || !File.Exists("stop.flag")); frame++)
            {
                if (tray != null)
                {
                    Application.DoEvents();
                    if (quitting)
                        break;
                }
                if (link?.TakeEdit() == true) fav.Edit();
                if (!test && !embedded && File.Exists("open-favorites.flag"))
                {
                    try
                    {
                        File.Delete("open-favorites.flag");
                        fav.Edit();
                    }
                    catch (IOException) { }
                }
                if (dev != null && !dev.Ready(link))
                {
                    link?.Offline();
                    shownPage = -1;
                    DiscardInput();
                    continue;
                }
                long tick = Environment.TickCount64;
                if (!test && !desktop && tick>=nextLight && page == 0) {
                    nextLight=tick+12000;
                    _ = Task.Run(() => light.Change(0));
                }
                if (!test && tick>=nextPrivacy && (page is 0 or DeskTools.BeforeCall)) {
                    nextPrivacy=tick+2300;
                    privacy.Read();
                }
                var track = player.Current;
                if (test && page == 5)
                    track = new(null, "sample", false, true, 0, 295, frame == 5 ? 0 : frame == 6 ? 295 : 99, 1, tick);
                if (!test && tick>=nextAudio && drag!=1 && !tools.Touching) {
                    nextAudio=tick+(page is 4 or 10 or DeskTools.Game or DeskTools.Mixer or DeskTools.BeforeCall ? 850:2400);
                    sound.Refresh();
                }
                if (!test && fn.Change(fn.Read(tick), tick, ref page, ref timeout))
                {
                    DiscardInput();
                    if (fn.Active) dev?.WakeForFn();
                    Log(fn.Active ? "Fn down" : "Fn up");
                }
                var call = Meeting.Current;
                bool background = Meeting.InBackground;
                if (!test && !fn.Active && (lastCall != call?.Id || (background && !wasBackground) || (page == 10 && call == null)))
                {
                    DiscardInput();
                    back = 0;
                    page = call == null ? 0 : 10;
                    if (call != null) dev?.WakeForFn();
                    lastCall = call?.Id;
                }
                if (!fn.Active) wasBackground = background;
                if(!test){
                    int epoch=tools.Epoch;
                    int next=tools.Tick(page,tick,fn.Active,call!=null,background,down>=0 || layout.Held);
                    if(next!=page || epoch!=tools.Epoch){
                        DiscardInput();
                        page=next;
                        if(page>=DeskTools.Hub) opened=track.Id;
                        shownPage=-1;
                        if(page==DeskTools.BeforeCall){privacy.Read();sound.Refresh();}
                    }
                }
                if (drag == 2 && (origin.Id != track.Id || !track.Seek))
                {
                    down = -1;
                    drag = 0;
                    hold = 0;
                    browser.Dispose();
                }
                if (!test && !fn.Active && down < 0)
                {
                    if (page == 4 && tick > timeout)
                        page = back;
                    if((page==8||page==9)&&tick > timeout)
                        page = 0;
                    if (!track.Playing)
                        opened = "";
                    if (track.Source == null)
                    {
                        opened = "";
                        if (page == 5)
                            page = 0;
                        if (back == 5)
                            back = 0;
                    }
                    else if (call == null && !background && track.Playing && track.Auto && track.Id != opened && page is 0 or 1 or 2)
                    {
                        page = 5;
                        opened = track.Id;
                    }
                }
                bool dirty=page!=shownPage || strip.Offset!=strip.Target;
                if(page==0 && badgeShown!=(tools.Badge(tick)!=null))dirty=true;
                if (visible != fav.Tiles)
                {
                    dirty=true;
                    visible = fav.Tiles;
                    strip.Reset(visible.Length);
                    if (drag == 4)
                    {
                        drag = 0;
                        down = -1;
                    }
                }
                if (drag != 4)
                    strip.Step();
                while (q.TryDequeue(out var raw))
                {
                    dirty=true;
                    if (!BarLayout.AcceptFrame(shownPage, page, stop.IsCancellationRequested))
                    {
                        DiscardInput();
                        break;
                    }
                    if (dev != null && dev.WakeOnly(raw.TouchEventType))
                    {
                        tools.Cancel();
                        layout.Cancel();
                        callBar.Cancel();
                        down = -1;
                        drag = 0;
                        browser.Dispose();
                        continue;
                    }
                    var targetWindow = layout.Origin > 0 && raw.X < layout.Origin ? GetForegroundWindow() : IntPtr.Zero;
                    var action = layout.Route(raw.X, raw.TouchEventType, targetWindow, Environment.TickCount64);
                    if (action != BarAction.Content)
                    {
                        tools.Cancel();
                        callBar.Cancel();
                        down = -1;
                        drag = 0;
                        browser.Dispose();
                        if (action == BarAction.Escape && !test) { Press(0x1B); touches++; }
                        continue;
                    }
                    var e = layout.Origin == 0 ? raw : new TouchEventArgs(raw.X - layout.Origin, raw.Y, raw.TouchEventType);
                    if (page>=DeskTools.Hub) {
                        page=tools.Touch(page,e.TouchEventType,e.X,w,Environment.TickCount64,sound);
                        if(e.TouchEventType==TouchEventType.TouchUp)touches++;
                        continue;
                    }
                    if (page == 10 && call != null)
                    {
                        callBar.Touch(call, e.TouchEventType, e.X, w, tick, v => { if (sound.Level >= 0) sound.Set(v); });
                        if (e.TouchEventType == TouchEventType.TouchUp) touches++;
                        continue;
                    }
                    int slot = Slot(e.X, page);
                    if (e.TouchEventType == TouchEventType.TouchDown)
                    {
                        down = e.X;
                        drag = 0;
                        if (page == 0 && slot >= 1 && slot <= 3)
                        {
                            drag = 4;
                            strip.Begin(e.X);
                        }
                        if(page==9&&slot>=2&&slot<9&&display.Level>=0)drag=5;
 if(page==8&&slot >= 2 && slot < 9)
                            drag = 3;
                        if (page == 4)
                        {
                            timeout = tick + 4000;
                            if (slot >= 2 && slot < 10)
                                drag = 1;
                        }
                        if (page == 5 && slot >= 3 && player.Rejected <= tick && slot < 9 && track.Seek)
                        {
                            drag = 2;
                            origin = track;
                            if (enablePreview)
                                lock (player.Gate)
                                    browser.Begin(player.Title);
                        }
                    }
                    if (down < 0)
                        continue;
                    bool up = e.TouchEventType == TouchEventType.TouchUp;
                    if (fn.Active)
                    {
                        if (up)
                        {
                            int key = FunctionKey(e.X);
                            if (key != 0 && key == FunctionKey(down))
                                Press(key);
                            touches++;
                            down = -1;
                        }
                        continue;
                    }
                    if (drag == 4)
                    {
                        int choice = strip.Move(e.X, up);
                        if (up)
                        {
                            touches++;
                            drag = 0;
                            down = -1;
                            if (visible == fav.Tiles)
                            {
                                if (choice > 0)
                                    fav.Tap(choice);
                                else if (choice == 0 && visible.Length < 4)
                                    fav.Edit();
                            }
                        }
                        continue;
                    }
                    if (drag != 0)
                    {
                        if(drag==5){display.Set((int)Math.Round(Ratio(e.X,2,9)*100));timeout=tick+3500;}
 else if(drag==3)
                        {
                            brightnessPreview = Ratio(e.X, 2, 9);
                            timeout = tick + 3500;
                            if (up)
                            {
                                int delta = (int)Math.Round(brightnessPreview * 100) - light.Level;
                                if (light.Level >= 0)
                                    _ = Task.Run(() => light.Change(delta));
                            }
                        }
                        else if (drag == 1)
                        {
                            sound.Set(Ratio(e.X, 2, 10));
                            timeout = tick + 3000;
                        }
                        else
                        {
                            preview = origin.Start + Ratio(e.X, 3, 9) * (origin.End - origin.Start);
                            scrub.Push(origin, preview, up);
                            if (up)
                            {
                                hold = tick + 1100;
                                browser.Dispose();
                            }
                        }
                        if (up)
                        {
                            touches++;
                            drag = 0;
                            down = -1;
                        }
                        continue;
                    }
                    if (!up)
                        continue;
                    touches++;
                    // A tap crossing into another cell must not activate its neighbour.
                    // Keep the deliberate horizontal page swipe and slider drags.
                    if (slot != Slot(down, page) && (page is 4 or 5 or 6 || Math.Abs(e.X - down) <= 110))
                    {
                        down = -1;
                        continue;
                    }
                    if (page == 4)
                    {
                        if (slot == 0 || slot == 11)
                            page = back;
                        else if (slot == 1)
                            sound.Toggle();
                    }
                    else if (page == 5)
                    {
                        if (slot == 0)
                            page = 0;
                        else if (slot == 1 && track.Source != null)
                            _ = track.Source.TryTogglePlayPauseAsync();
                        else if (slot == 10 && track.Seek && player.Rejected <= tick)
                            _ = player.SeekTo(track, track.Now + 15);
                        else if (slot == 11)
                        {
                            back = 5;
                            page = 4;
                            timeout = tick + 4000;
                            sound.Refresh();
                        }
                    }
                    else if (page == 6)
                    {
                        if (slot == 0 || Math.Abs(e.X - down) > 110)
                            page = 0;
                        else if (slot >= 10)
                            fav.Edit();
                        else if (slot == Slot(down, 6))
                            fav.Tap(slot);
                    }
                    else if (Math.Abs(e.X - down) > 110)
                        page = (page + (down > e.X ? 1 : 3)) % 4;
                    else if (page == 3)
                    {
                        int key = FunctionKey(e.X);
                        if (key == 0)
                            page = 0;
                        else if (FunctionKey(down) == key)
                            Press(key);
                    }
                    else if (page == 7)
                    {
                        if (slot == 0)
                            page = 0;
                        else if (slot < 3)
                            page = 6;
                        else if (slot < 5)
                        {
                            page = track.Source != null ? 5 : 1;
                            opened = track.Id;
                        }
                        else if (slot < 7)
                            page = 2;
                        else if (slot < 9)
                            page = 3;
                        else if(slot<11)
                            page = DeskTools.Hub;
                        else
                            theme = (theme + 1) % 3;
                    }
                    else if(page==9){if(slot==0||slot==11)page=0;else if(slot==1||slot==10){display.Step(slot==1?-5:5);timeout=tick+3500;}}
 else if(page==8)
                    {
                        if (slot == 0 || slot == 11)
                            page = 0;
                        else if (slot == 1 || slot == 10)
                        {
                            int step = slot == 1 ? -10 : 10;
                            _ = Task.Run(() => light.Change(step));
                            timeout = tick + 3500;
                        }
                    }
                    else if (page == 0)
                    {
                        switch (slot == Slot(down, 0) ? slot : -1)
                        {
                            case 0:
                                page = 6;
                                break;

                            case 4:
                                Press(177);
                                break;
                            case 5:
                                Press(179);
                                break;
                            case 6:
                                Press(176);
                                break;
                            case 7:
                                page = 7;
                                break;
                            case 12:page=9;timeout=tick+4000;display.Refresh();break;
 case 8:
                                if (desktop)
                                {
                                    page = 3;
                                    break;
                                }
                                page = 8;
                                timeout = tick + 4000;
                                _ = Task.Run(() => light.Change(0));
                                break;
                            case 9:
                                privacy.Read(true);
                                break;
                            case 10:
                                privacy.ToggleCamera();
                                break;
                            case 11:
                                back = 0;
                                page = 4;
                                timeout = tick + 4000;
                                sound.Refresh();
                                break;
                        }
                    }
                    else if (slot == 0)
                        page = 0;
                    else if (slot == 11)
                        theme = (theme + 1) % 3;
                    else if (slot == 10)
                    {
                        back = page;
                        page = 4;
                        timeout = tick + 4000;
                        sound.Refresh();
                    }
                    else if (slot == 9)
                    {
                        if (track.Source != null)
                        {
                            page = 5;
                            opened = track.Id;
                        }
                        else
                            page = 1;
                    }
                    else if (page == 2 && slot < 9)
                        page = 0;
                    else if (page == 1 && slot < 6)
                        page = 0;
                    else
                        Press(new[] { 0, 0, 0, 0, 0, 0, 177, 179, 176, 0, 0, 0 }[slot]);
                    down = -1;
                }
                if (!test && page==2 && frame % 15 == 0)
                {
                    GetSystemTimes(out long a, out long b, out long c);
                    long total = b - k + c - u;
                    if (total > 0)
                        cpu = (int)Math.Clamp(100 - 100 * (a - i) / total, 0, 100);
                    i = a;
                    k = b;
                    u = c;
                }
                // Input, Fn, power and call detection keep running between frames.
                // Idle USB panels need only an occasional refresh, not a full stream.
                if(!test && dev!=null && !dirty && tick<nextDraw && drag==0 && down<0 && !tools.Touching && !layout.Held) {
                    Thread.Sleep(29);
                    continue;
                }
                nextDraw=tick+(page switch{1=>55,5=>130,10=>90,DeskTools.Reader=>160,DeskTools.Office=>300,4 or 8 or 9=>250,_=>850});
                if (enablePreview && !test && drag == 2 && origin.Id == track.Id && player.Rejected <= tick)
                    browser.Update();
                else
                    browser.Dispose();
                using (var g = Graphics.FromImage(content))
                {
                    g.Clear(Color.Black);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                    Color C(int x) => palettes[theme][x];
                    void Glass(RectangleF r, bool lit = false)
                    {
                        var c = lit ? C(0) : Color.FromArgb(160, 178, 205);
                        using var body = new LinearGradientBrush(r, Color.Black, Color.Black, 90f);
                        body.InterpolationColors = new ColorBlend
                        {
                            Colors = new[] { Color.FromArgb(93, c), Color.FromArgb(48, c), Color.FromArgb(32, c), Color.FromArgb(56, c) },
                            Positions = new[] { 0f, .16f, .74f, 1f }
                        };
                        using var path = new GraphicsPath();
                        path.AddRoundedRectangle(r, new SizeF(46, 46));
                        g.FillPath(body, path);
                        using var edgeBrush = new LinearGradientBrush(r, Color.FromArgb(133, c), Color.FromArgb(49, c), 90f);
                        using var edge = new Pen(edgeBrush, 1.3f);
                        g.DrawPath(edge, path);
                    }
                    void Key(int x, int n, string s, int col)
                    {
                        float unit = w / (page == 3 ? 13f : 12f);
                        var r = new RectangleF(unit * x + 6, 4, unit * n - 12, 52);
                        if (!(page == 5 && x is 2 or 9) && !((page==8||page==9)&&x==9) && !(page == 4 && x == 10))
                            Glass(r, down >= 0 && Slot(down, page) >= x && Slot(down, page) < x + n);
                        using var fg = new SolidBrush(C(col));
                        g.DrawString(s, font, fg, r, fmt);
                    }
                    void Slider(int left, int right, double fraction, bool enabled)
                    {
                        float x = w * left / 12f + inset, end = w * right / 12f - inset, pos = x + (end - x) * (float)Math.Clamp(fraction, 0, 1);
                        using var rail = new Pen(Color.FromArgb(61, 65, 75), 8) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                        using var grad = new LinearGradientBrush(new PointF(x, 30), new PointF(end, 30), C(0), C(1));
                        using var fill = new Pen(grad, 8) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                        g.DrawLine(rail, x, 30, end, 30);
                        if (pos > x)
                            g.DrawLine(fill, x, 30, pos, 30);
                        if (enabled)
                        {
                            using var glow = new SolidBrush(Color.FromArgb(48, C(0)));
                            g.FillEllipse(glow, pos - 19, 11, 38, 38);
                            g.FillEllipse(Brushes.Black, pos - 15, 15, 30, 30);
                            using var knob = new LinearGradientBrush(new PointF(pos, 17), new PointF(pos, 43), Color.White, Color.FromArgb(209, 222, 239));
                            g.FillEllipse(knob, pos - 13, 17, 26, 26);
                        }
                    }
                    string volume = sound.Level < 0 ? "—" : Math.Round(sound.Level * 100) + "%";
                    if (page>=DeskTools.Hub) tools.Draw(g,w,page,tick,sound.Level,sound.Muted,privacy.Mic,privacy.Cam);
                    else if (page == 10 && call != null) callBar.Draw(g,w,call,sound.Level,sound.Muted,tick);
                    else if (page == 4)
                    {
                        Key(0, 1, UiLanguage.T("‹  Indietro", "‹  Back"), 0);
                        Key(1, 1, sound.Muted ? UiLanguage.T("Riattiva", "Unmute") : UiLanguage.T("Muto", "Mute"), 1);
                        Slider(2, 10, sound.Level, sound.Level >= 0);
                        Key(10, 1, volume, 1);
                        Key(11, 1, UiLanguage.T("Fine", "Done"), 0);
                    }
                    else if (page == 5)
                    {
                        Key(0, 1, "‹  Home", 0);
                        Key(1, 1, "", 1);
                        lock (player.Gate)
                        {
                            if (drag == 2 && browser.Thumb != null)
                            {
                                g.DrawImageUnscaled(browser.Thumb, w / 12 + 33, 2);
                            }
                            else
                            {
                                if (!test && player.Art != null)
                                    g.DrawImageUnscaled(player.Art, w / 12 + 7, 3);
                                g.DrawString(track.Playing ? "Ⅱ" : "▶", font, Brushes.White, new PointF(w / 12f * (test || player.Art == null ? 1.5f : 1.82f), 29), fmt);
                            }
                        }
                        double pos = (drag == 2 || tick < hold) && origin.Id == track.Id ? preview : track.Now;
                        Key(2, 1, TimeText(pos), drag == 2 ? 0 : 1);
                        if (track.End > track.Start)
                        {
                            Slider(3, 9, (pos - track.Start) / (track.End - track.Start), track.Seek);
                            Key(9, 1, TimeText(track.End), 2);
                        }
                        else
                        {
                            lock (player.Gate)
                            {
                                Key(3, 7, player.Title.Length > 55 ? player.Title[..55] + "…" : player.Title, 1);
                            }
                        }
                        if (player.Rejected > tick || !track.Seek)
                            Key(10, 1, player.Rejected > tick ? UiLanguage.T("Negato", "Denied") : UiLanguage.T("Solo lettura", "Read only"), 2);
                        else
                            Key(10, 1, "+15 s", 1);
                        Key(11, 1, sound.Muted ? UiLanguage.T("Muto", "Mute") : "Vol  " + volume, 0);
                    }
                    else
                        if(page==9){Key(0,1,"‹  Home",1);Key(1,1,"−",1);if(display.Error)Key(2,7,UiLanguage.T("Luminosità schermo non disponibile", "Display brightness unavailable"),2);else Slider(2,9,Math.Max(0,display.Level)/100.0,display.Level>=0);Key(9,1,display.Level<0?"—":display.Level+"%",0);Key(10,1,"+",1);Key(11,1,UiLanguage.T("Fine", "Done"),0);}
 else if(page==8){Key(0, 1, "‹  Home", 1);
                            Key(1, 1, "−", 1);
                            Slider(2, 9, drag == 3 ? brightnessPreview : Math.Max(0, light.Level) / 100.0, true);
                            Key(9, 1, light.Error ? "—" : (drag == 3 ? Math.Round(brightnessPreview * 100) : light.Level) + "%", 0);
                            Key(10, 1, "+", 1);
                            Key(11, 1, UiLanguage.T("Fine", "Done"), 0);
                        }
                        else if (page == 7)
                        {
                            Key(0, 1, "‹  Home", 1);
                            Key(1, 2, UiLanguage.T("Preferiti", "Favorites"), 1);
                            Key(3, 2, UiLanguage.T("Riproduzione", "Playback"), 1);
                            Key(5, 2, UiLanguage.T("Sistema", "System"), 1);
                            Key(7, 2, "F1 – F12", 1);
                            Key(9, 2, UiLanguage.T("Strumenti", "Tools"), 0);
                            Key(11, 1, UiLanguage.T("Tema", "Theme"), 2);
                        }
                        else if (page == 0)
                        {
                            float unit = w / 12f;
                            void Group(int first, int count)
                            {
                                var rect = new RectangleF(first * unit + 7, 4, count * unit - 14, 52);
                                Glass(rect, first == 0);
                                using var edge = new Pen(Color.FromArgb(65, 180, 200, 224), 1);
                                for (int j = 1; j < count; j++)
                                    g.DrawLine(edge, (first + j) * unit, 20, (first + j) * unit, 40);
                            }
                            var tiles = fav.Tiles;
                            Group(0, 1);
                            Group(4, 3);
                            Glass(new RectangleF(8*unit+7,4,4*unit-14,52));using(var divider=new Pen(Color.FromArgb(65,180,200,224),1))for(int t=1;t<5;t++)g.DrawLine(divider,(8+t*.8f)*unit,20,(8+t*.8f)*unit,40);
                            if (tiles.Length > 0)
                                strip.Draw(g, tiles, C(0));
                            for(int j=0;j<13;j++){float cell=j<8?unit:.8f*unit;float center=j<8?(j+.5f)*unit:8*unit+((j==12?0:j-7)+.5f)*cell;
                                if (drag != 4 && down >= 0 && Slot(down, 0) == j)
                                    Glass(new RectangleF(center-cell/2+8,4,cell-16, 52), true);
                                bool off = j == 9 && privacy.Mic == 0 || j == 10 && privacy.Cam == 0 || j == 11 && sound.Muted;
                                bool unknown = j == 9 && privacy.Mic < 0 || j == 10 && (privacy.Busy != 0 || privacy.Cam < 0);
                                Color ink = off ? Color.FromArgb(255, 117, 110) : unknown ? Color.Silver : Color.FromArgb(248, 248, 250);
                                using var b = new SolidBrush(ink);
                                using var p = new Pen(ink, 2.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
                                g.TranslateTransform(center, 30);
                                if (j >= 4)
                                    g.ScaleTransform(.91f, .91f);
                                if (j == 0)
                                {
                                    for (int i0 = 0; i0 < 4; i0++)
                                    {
                                        var tile = new RectangleF(i0 % 2 * 17 - 15, i0 / 2 * 17 - 15, 12, 12);
                                        if (i0 == 1)
                                            g.FillRoundedRectangle(b, tile, new SizeF(4, 4));
                                        else
                                            g.DrawRoundedRectangle(p, tile, new SizeF(4, 4));
                                    }
                                }
                                else if (j <= 3)
                                {
                                    if (tiles.Length == 0 && j == 2)
                                    {
                                        using var accent = new SolidBrush(C(0));
                                        g.DrawString(fav.Note != "" ? fav.Note : UiLanguage.T("+   Aggiungi preferiti", "+   Add favorites"), font, accent, 0, 0, fmt);
                                    }
                                }
                                else if (j == 4 || j == 6)
                                {
                                    int d = j == 4 ? -1 : 1;
                                    for (int shift = -1; shift <= 1; shift += 2)
                                        g.FillPolygon(b, new PointF[] { new(shift * 10 - d * 9, -13), new(shift * 10 + d * 10, 0), new(shift * 10 - d * 9, 13) });
                                }
                                else if (j == 5)
                                {
                                    if (track.Playing)
                                    {
                                        g.FillRoundedRectangle(b, new RectangleF(-12, -15, 8, 30), new SizeF(2, 2));
                                        g.FillRoundedRectangle(b, new RectangleF(4, -15, 8, 30), new SizeF(2, 2));
                                    }
                                    else
                                        g.FillPolygon(b, new PointF[] { new(-10, -16), new(15, 0), new(-10, 16) });
                                }
                                else if(j==12)DisplayLight.DrawSun(g,p);
 else if(j==7 && tools.Badge(tick) is string badge)
                                    g.DrawString("‹  "+badge,font,b,0,0,fmt);
                                else if(j==7)
                                {
                                    p.Width = 3.4f;
                                    g.DrawLines(p, new PointF[] { new(6, -13), new(-7, 0), new(6, 13) });
                                }
                                else if (j == 8 && desktop)
                                    g.DrawString("Fn", font, b, 0, 0, fmt);
                                else if (j == 8)
                                {
                                    g.DrawRoundedRectangle(p, new RectangleF(-20, -2, 40, 17), new SizeF(3, 3));
                                    for (int a = -2; a <= 2; a++)
                                    {
                                        g.DrawLine(p, a * 7 - 1, 4, a * 7 + 1, 4);
                                        g.DrawLine(p, a * 6, -8, a * 9, -15 + Math.Abs(a));
                                    }
                                    g.DrawLine(p, -9, 10, 9, 10);
                                }
                                else if (j == 9)
                                {
                                    g.DrawRoundedRectangle(p, new RectangleF(-5.5f, -16, 11, 21), new SizeF(5.5f, 5.5f));
                                    g.DrawArc(p, -12, -12, 24, 23, 0, 180);
                                    g.DrawLine(p, 0, 11, 0, 16);
                                    g.DrawLine(p, -6, 16, 6, 16);
                                }
                                else if (j == 10)
                                {
                                    g.DrawRoundedRectangle(p, new RectangleF(-18, -11, 25, 22), new SizeF(6, 6));
                                    g.DrawPolygon(p, new PointF[] { new(10, -6), new(20, -12), new(20, 12), new(10, 6) });
                                }
                                else
                                {
                                    g.FillPolygon(b, new PointF[] { new(-19, -6), new(-12, -6), new(-3, -14), new(-3, 14), new(-12, 6), new(-19, 6) });
                                    if (!off)
                                        for (int a = 0; a < 3; a++)
                                            if (sound.Level >= a * .33)
                                                g.DrawArc(p, -8 - a * 6, -7 - a * 6, 14 + a * 12, 14 + a * 12, -51, 102);
                                }
                                if (off)
                                {
                                    using var cut = new Pen(Color.FromArgb(43, 43, 45), 8);
                                    g.DrawLine(cut, -18, -18, 18, 18);
                                    g.DrawLine(p, -18, -18, 18, 18);
                                }
                                if (unknown)
                                    g.DrawString("?", font, b, 39, 0, fmt);
                                g.ResetTransform();
                            }
                        }
                        else
                            if (page == 6)
                            {
                                Key(0, 1, "‹  Home", 0);
                                var tiles = fav.Tiles;
                                for (int j = 0; j < tiles.Length; j++)
                                {
                                    Key(j + 1, 1, "", 1);
                                    g.DrawImageUnscaled(tiles[j].Image, (int)((j + 1.5) * w / 12) - 24, 5);
                                }
                                if (tiles.Length == 0)
                                    Key(1, 9, UiLanguage.T("Scegli le app da mostrare sulla Touch Bar", "Choose apps for your Touch Bar"), 2);
                                Key(10, 2, fav.Note != "" ? fav.Note : tiles.Length == 0 ? UiLanguage.T("+   Aggiungi app", "+   Add apps") : UiLanguage.T("+   Modifica", "+   Edit"), 0);
                            }
                            else if (page == 3)
                            {
                                Key(0, 1, "‹  Home", 0);
                                for (int j = 1; j <= 12; j++)
                                    Key(j, 1, "F" + j, 1);
                            }
                            else
                            {
                                Key(0, 1, "‹  Home", 0);
                                if (page == 2)
                                {
                                    Key(1, 2, "CPU   " + cpu + "%", 0);
                                    var bat = SystemInformation.PowerStatus.BatteryLifePercent;
                                    Key(3, 2, bat <= 1 ? "BAT   " + Math.Round(bat * 100) + "%" : "BAT   —", 1);
                                    Key(5, 2, DateTime.Now.ToString("HH:mm:ss"), 2);
                                    Key(7, 2, "‹  HOME", 0);
                                }
                                else
                                {
                                    int start = w / 12;
                                    for (int x = start + 12; x < w / 2 - 8; x += 10)
                                    {
                                        double z = (double)(x - start) / (w / 2 - start);
                                        float amp = (float)(3 + 22 * Math.Abs(Math.Sin(z * 11 + frame * .09) * Math.Cos(z * 25 - frame * .05)));
                                        using var pen = new Pen(C(Math.Min(2, (int)(z * 3))), 5);
                                        g.DrawLine(pen, x, 29 - amp, x, 29 + amp);
                                    }
                                    Key(6, 1, "|◀", 1);
                                    Key(7, 1, "▶  II", 1);
                                    Key(8, 1, "▶|", 1);
                                }
                                Key(9, 1, "VIDEO", 2);
                                Key(10, 1, sound.Muted ? UiLanguage.T("Muto", "Mute") : "Vol  " + volume, 0);
                                Key(11, 1, UiLanguage.T("TEMA", "THEME"), 0);
                            }
                    using var line = new LinearGradientBrush(new Point(0, 0), new Point(w, 0), C(0), C(2));
                }
                badgeShown=tools.Badge(tick)!=null;
                if (wideFrame != null) layout.Compose(wideFrame, content);
                // Discard touches queued during the transition before presenting new controls.
                if (shownPage != page) DiscardInput();
                if (window != null)
                {
                    if (!window.PaintFrame(bmp))
                        break;
                    shownPage = page;
                    if (tick >= nextStatus)
                    {
                        nextStatus=tick+1200;
                        link?.Online($"Desktop {frameWidth}x{h} frame={frame} favorites={fav.Tiles.Length}");
                        if (tick>=nextLog) { Log("Desktop frame=" + frame); nextLog=tick+7000; }
                    }
                    if (frame >= 4 && smoke)
                        break;
                    Thread.Sleep(drag == 0 ? 41 : 12);
                    continue;
                }
                if (test && page == 0 && strip.Max > 0 && strip.Offset == 0)
                {
                    bmp.Save("first.png", ImageFormat.Png);
                    strip.Offset = strip.Target = strip.Max;
                    continue;
                }
                if (test && page == 5 && frame == 7)
                    bmp.Save("panel5.png", ImageFormat.Png);
                if (test)
                    bmp.Save("panel" + page + (page == 5 ? "-" + (int)track.Position : "") + ".png", ImageFormat.Png);
                var data = bmp.LockBits(new Rectangle(0, 0, frameWidth, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
                try
                {
                    unsafe
                    {
                        byte* px = (byte*)data.Scan0;
                        for (int j = 0; j < frameWidth * h * 4; j += 4)
                        {
                            byte tmp = px[j];
                            px[j] = px[j + 2];
                            px[j + 2] = tmp;
                        }
                    }
                    if (test)
                    {
                        byte[] buf = new byte[frameWidth * h * 4];
                        Marshal.Copy(data.Scan0, buf, 0, buf.Length);
                        UsbIpTouchBarTransport.BuildFrame(buf, frameWidth, h, 1);
                    }
                    else
                        if (!dev!.SubmitRgbaFrame(data.Scan0, frameWidth * h * 4))
                        {
                            shownPage = -1;
                            link?.Offline();
                            continue;
                        }
                        else shownPage = page;
                }
                finally { bmp.UnlockBits(data); }
                if (test)
                {
                    if (page == 5 && frame < 7)
                        continue;
                    if(++page==10)
                    {
                        if (FunctionKey(w / 26) == 0)
                            page = 0;
                        if (page != 0)
                            throw new Exception("Home");
                        Log($"Offline OK lang={(UiLanguage.Italian ? "it" : "en")} cam={privacy.Cam} mic={privacy.Mic} light={light.Level} icons={fav.Tiles.Length} volume={sound.Level} media={player.Available}");
                        return 0;
                    }
                    continue;
                }
                sent++;
                if (tick>=nextStatus || link?.Status == "" || lastFavorites != fav.Tiles.Length || page!=lastPage)
                {
                    nextStatus=tick+1200;
                    bool newlyConnected = link?.Status == "";
                    var state = $"Live {frameWidth}x{h} frame={frame} touches={touches} page={page} screen={display.Level} light={light.Level} favorites={fav.Tiles.Length} offset={strip.Target} audio={sound.Level >= 0} media={player.Available} active={track.Source != null} seek={track.Seek} art={player.Art != null}";
                    state+=$" sent={sent}";
                    link?.Online(state);
                    if (newlyConnected || tick>=nextLog || lastFavorites != fav.Tiles.Length || page!=lastPage) { Log(state); nextLog=tick+6500; }
                    lastPage=page;
                    lastFavorites = fav.Tiles.Length;
                }
                Thread.Sleep(drag == 0 && strip.Target == strip.Offset && !tools.Touching ? 28 : 12);
            }
            Log("Stopped");
            return 0;
        }
        catch (Exception e) { Log(e.ToString()); if (!embedded && !test && !args.Contains("--smoke-desktop")) MessageBox.Show(e.Message, "HaloDeck"); return 1; }
    }
    static void Press(int key)
    {
        if (key == 0)
            return;
        keybd_event((byte)key, 0, 0, 0);
        keybd_event((byte)key, 0, 2, 0);
    }
}

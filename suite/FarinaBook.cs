using System;
using System.IO;
using System.Diagnostics;
using System.Management;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Input;
using System.Windows.Shapes;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using System.Runtime.InteropServices;
using IO = System.IO.Path;
using B = System.Windows.Controls.Border;
using F = System.Windows.Forms;
partial class FarinaBook : Window
{
    const string Brand = "FarinaBook Control Center";
    static bool en = false, dark = false, testing;
    static string T(string it, string eng)
    {
        return en ? eng : it;
    }
    static Brush C(string s)
    {
        return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#" + s));
    }
    static Brush Grad(string a, string b, double angle)
    {
        return new LinearGradientBrush(((SolidColorBrush)C(a)).Color, ((SolidColorBrush)C(b)).Color, angle);
    }
    string ink
    {
        get
        {
            return dark ? "FFFFFF" : "1A1A1A";
        }
    }
    string sub
    {
        get
        {
            return dark ? "BBC6D7" : "515E75";
        }
    }
    string card
    {
        get
        {
            return dark ? "272E39" : "FFFFFF";
        }
    }
    string accent
    {
        get
        {
            return WinAccent();
        }
    }
    string line
    {
        get
        {
            return dark ? "37404F" : "DCE2ED";
        }
    }
    Canvas root;
    int page;
    string status = "", plan = "—", display = "—", cpu = "—", gpu = "—", model = "—", ram = "—", level = "—";
    bool fn, live, wifi, busy;
    TouchBarProfile hardware = TouchBarProfile.Unknown;
    string selectedDisplay = "";
    static TouchBarProfile previewProfile;
    int speed;
    string[] labels
    {
        get
        {
            return new[] { T("Panoramica", "Overview"), "Farina Hub", "Trackpad", T("Schermo", "Display"), T("Audio", "Sound"), T("Rete", "Network"), T("Energia", "Power"), T("Preferenze", "Preferences"), T("Mixer applicazioni", "App mixer"), T("Luce tastiera", "Keyboard backlight"), T("Riunione", "Meeting"), T("Strumenti", "Tools"), T("Musica","Music"), T("AirPods e uscita","AirPods & output"), T("Servizi musicali","Music services"), T("Ascolto AirPods","AirPods listening") };
        }
    }
    string[] glyph = { "\uE80F", "\uE765", "\uEFA5", "\uE7F4", "\uE767", "\uE701", "\uE83F", "\uE713" };
    string[] colors = { "177CF7", "7660E5", "158ACF", "F29629", "E85379", "157FFA", "24AA77", "74859D" };
    static void Put(Canvas c, FrameworkElement e, double x, double y)
    {
        Canvas.SetLeft(e, x);
        Canvas.SetTop(e, y);
        c.Children.Add(e);
    }
    Canvas Box(Canvas c, double x, double y, double w, double h, double r, Brush fill, bool border = false)
    {
        var v = new Canvas { Width = w, Height = h };
        var b = new B { Width = w, Height = h, CornerRadius = new CornerRadius(r), Background = fill, Child = v, BorderBrush = C(line), BorderThickness = new Thickness(border ? 1 : 0) };
        Put(c, b, x, y);
        return v;
    }
    TextBlock Text(Canvas c, string text, double x, double y, double size, string color, bool bold = false, double width = 0, bool icon = false)
    {
        var t = new TextBlock { Text = text, Foreground = C(color), FontFamily = new FontFamily(icon ? "Segoe Fluent Icons" : "Segoe UI Variable Text, Segoe UI"), FontSize = size, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, TextTrimming = TextTrimming.CharacterEllipsis };
        if (width > 0)
            t.Width = width;
        Put(c, t, x, y);
        return t;
    }
    void Click(Canvas c, Action act, string tip)
    {
        var b = (B)c.Parent;
        b.Cursor = Cursors.Hand;
        b.ToolTip = tip;
        b.Focusable = !dock;
        b.MouseEnter += (s, e) => b.Opacity = .76;
        b.MouseLeave += (s, e) => b.Opacity = 1;
        b.MouseLeftButtonDown += (_, e) =>
        {
            e.Handled = true;
            b.CaptureMouse();
        };
        b.MouseLeftButtonUp += (_, e) =>
        {
            if (!b.IsMouseCaptured) return;
            e.Handled = true;
            var point = e.GetPosition(b);
            b.ReleaseMouseCapture();
            if (new Rect(b.RenderSize).Contains(point)) Run(act);
        };
        b.KeyDown += (s, e) => { if (e.Key == Key.Enter || e.Key == Key.Space) { e.Handled = true; Run(act); } };
    }
    void Run(Action a)
    {
        try
        {
            a();
        }
        catch (Exception e) { MessageBox.Show(e.Message, Brand); }
    }
    void Badge(Canvas c, int i, double x, double y, int size)
    {
        var a = Box(c, x, y, size, size, size * .27, C(colors[i]));
        Text(a, glyph[i], size * .21, size * .21, size * .58, "FFFFFF", false, 0, true);
    }
    void Arrow(Canvas c, double x, double y)
    {
        Text(c, "\uE76C", x, y, 13, sub, false, 0, true);
    }
    void Dot(Canvas c, double x, double y, bool ok)
    {
        Box(c, x, y, 8, 8, 4, C(ok ? "28BF82" : "96A3B8"));
    }
    void Navigate(int i)
    {
        listeningOpen=i==15;
        page = i;
        if (i != 8)
            mixPage = 0;
        Draw();
    }
    string active(bool a)
    {
        return a ? T("attivo", "active") : T("non attivo", "inactive");
    }
    string Field(string key)
    {
        var m = Regex.Match(status, @"\b" + key + @"=(\d+)");
        return live && m.Success ? m.Groups[1].Value : "—";
    }
    void Favorites() => HaloEngine.Edit();
    string Battery()
    {
        if(testing)return "83%";
        var b = F.SystemInformation.PowerStatus;
        return b.BatteryLifePercent <= 1 && b.BatteryLifePercent >= 0 ? Math.Round(100 * b.BatteryLifePercent) + "%" : "—";
    }
    string Power()
    {
        if(testing)return T("A batteria","On battery");
        return F.SystemInformation.PowerStatus.PowerLineStatus == F.PowerLineStatus.Online ? T("Alimentatore", "Plugged in") : T("A batteria", "On battery");
    }
    static bool WindowsDark() => Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme", 1)) == 0;
    static readonly Windows.UI.ViewManagement.UISettings palette = new Windows.UI.ViewManagement.UISettings();
    string WinAccent()
    {
        try
        {
            var c = palette.GetColorValue(dark ? Windows.UI.ViewManagement.UIColorType.AccentLight2 : Windows.UI.ViewManagement.UIColorType.AccentDark1);
            return c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2");
        }
        catch { return dark ? "60CDFF" : "0067C0"; }
    }
    void Draw()
    {
        root.Children.Clear();
        Width = root.Width = page == 0 ? 216 : 356;
        var panel = Box(root, 0, 0, root.Width, root.Height, 12, C(dark ? "1B2029" : "F3F6FB"), true);
        if (page == 0)
            Side();
        else
        {
            Tool(9, 8, "\uE72B", () => Navigate(page==15 ? 13 : page is 13 or 14 ? 12 : page == 8 ? 4 : 0), T("Indietro", "Back"));
            Text(root, labels[page], 51, 14, 15, ink, true, 232);
            Tool(310, 8, "\uE711", () => { if (dock) { skip = true; dock = false; } Hide(); }, T("Nascondi", "Hide"));
            Detail();
        }
        double h = ry + 6;
        panel.Height = h;
        ((B)panel.Parent).Height = h;
        root.Height = h;
        Height = h;
        Place();
    }

    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, System.Text.StringBuilder s, int n);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
    struct RECT
    {
        public int left, top, right, bottom;
    }
    bool dock, skip; IntPtr shell;
    [DllImport("user32.dll")] static extern int GetWindowLongW(IntPtr h, int i);
    [DllImport("user32.dll")] static extern int SetWindowLongW(IntPtr h, int i, int v);
    void Passive(bool on)
    {
        var h = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        int style = GetWindowLongW(h, -20);
        SetWindowLongW(h, -20, on ? style | 0x08000000 : style & ~0x08000000);
    }
    void Follow()
    {
        var h = GetForegroundWindow();
        var name = new System.Text.StringBuilder(80);
        if (h != IntPtr.Zero) GetClassName(h, name, 80);
        FollowCall(h, name.ToString() == "ControlCenterWindow");
        if (h == IntPtr.Zero || popup > 0 || dragging)
            return;
        if (name.ToString() == "ControlCenterWindow")
        {
            if (skip)
                return;
            shell = h;
            if (!dock)
            {
                dock = true;
                Passive(true);
                ShowActivated = false;
                Navigate(Meeting.Current==null ? 0 : 10);
                Show();
                Place();
                Refresh(false);
            }
            else
                Place();
        }
        else
        {
            skip = false;
            if (dock)
            {
                if (h == new System.Windows.Interop.WindowInteropHelper(this).Handle && shell != IntPtr.Zero && IsWindowVisible(shell))
                    return;
                Hide();
                dock = false;
                shell = IntPtr.Zero;
            }
        }
    }
    internal static Point ClampToWorkArea(Rect area, Point anchor, double width, double height)
    {
        return new Point(Math.Clamp(anchor.X - width, area.Left, Math.Max(area.Left, area.Right - width)),
            Math.Clamp(anchor.Y - height - 12, area.Top, Math.Max(area.Top, area.Bottom - height)));
    }
    void Place()
    {
        var wa = SystemParameters.WorkArea;
        double x = wa.Right - Width - 12, y = wa.Bottom - Height - 12;
        if (dock && GetWindowRect(shell, out var r))
        {
            var src = PresentationSource.FromVisual(this);
            var m = src?.CompositionTarget?.TransformFromDevice ?? Matrix.Identity;
            var p = m.Transform(new Point(r.left, r.bottom));
            var bounds = F.Screen.FromHandle(shell).WorkingArea;
            var area = new MatrixTransform(m).TransformBounds(new Rect(bounds.Left, bounds.Top, bounds.Width, bounds.Height));
            var pos = ClampToWorkArea(area, p, Width, Height);
            Left = pos.X;
            Top = pos.Y;
            return;
        }
        Left = x;
        Top = Math.Max(wa.Top, y);
    }
    void Side()
    {
        Put(root,HubBrand.Mark(30),14,13);
        Text(root,HubBrand.Name,53,9,16,ink,true);
        Text(root,"FarinaBook",54,30,10.5,sub);
        Tool(171,12,"\uE713",()=>Navigate(7),labels[7]);
        string primary=dark?"A0CAFF":"2259A7";
        string mint=dark?"78DFC4":"096E57";
        string violet=dark?"BEB6FF":"5A48A9";
        int Y(int i)=>60+i*39+(i>=3?9:0)+(i>=6?9:0)+(i==9?10:0);
        void Entry(int i,string icon,string label,Action action,string state=""){
            bool hub=i==9;
            var fill=hub?C(dark?"293C58":"DEEAFE"):Brushes.Transparent;
            var item=Box(root,9,Y(i),198,hub?42:38,8,fill);
            string color=i<3||hub?primary:i<6?mint:violet;
            Text(item,icon,11,hub?12:10,17,color,false,0,true);
            Text(item,label,40,hub?11:9,13.5,hub?primary:ink,hub,119);
            if(state=="")Text(item,"\uE76C",172,hub?14:12,12,sub,false,0,true);
            else Text(item,state,152,10,12,state=="On"?mint:sub,true,37).TextAlignment=TextAlignment.Center;
            Hot(item);
            Click(item,action,label+" "+state);
        }
        Entry(0,glyph[1],"Touch Bar",()=>Navigate(1));
        Entry(1,glyph[2],"Trackpad",()=>Navigate(2));
        Entry(2,"\uE706",T("Luce tastiera","Key lighting"),()=>Navigate(9));
        Box(root,20,Y(3)-5,176,1,0,C(line));
        Entry(3,micMute?"\uEC54":"\uE720",T("Microfono","Microphone"),()=>{if(micro>=0)Sound(true,-1);else Navigate(4);},micro<0?"—":micMute?"Off":"On");
        Entry(4,"\uE722",T("Webcam","Camera"),()=>{if(privacy.Cam>=0)Camera();else Navigate(4);},privacy.Cam<0?"—":privacy.Cam==1?"On":"Off");
        Entry(5,glyph[6],labels[6],()=>Navigate(6));
        Box(root,20,Y(6)-5,176,1,0,C(line));
        drawnCall=Meeting.Current;
        Entry(6,"\uE714",labels[10],()=>Navigate(10));
        Entry(7,"\uE74C",labels[11],()=>Navigate(11));
        var song=MusicServices.Shared.Current;
        if(!MusicServices.InCall && song.Music){
            var row=Box(root,9,Y(8),198,39,7,C(card));
            var art=Box(row,4,4,31,31,5,C(dark?"174230":"E2F8EE"));
            SetCover(art,song,7,18);
            Text(row,string.IsNullOrEmpty(song.Name)?labels[12]:song.Name,44,2,12,ink,true,145);
            Text(row,song.Service+"  ·  "+labels[12],44,19,11,sub,false,145);
            Hot(row);Click(row,()=>Navigate(12),labels[12]);
        }else Entry(8,"\uE8D6",labels[12],()=>Navigate(12));
        Entry(9,"\uECA5",T("Funzioni","Features"),()=>OpenCenter(null));
        ry=Y(9)+46;
    }
    void Hot(Canvas c)
    {
        var b = (B)c.Parent;
        var old = b.Background;
        b.MouseEnter += (s, e) => { b.Opacity = 1; b.Background = C(dark ? "323D4F" : "DFE8F7"); };
        b.MouseLeave += (s, e) => b.Background = old;
    }
    void Tool(int x, int y, string icon, Action act, string tip)
    {
        var b = Box(root, x, y, 34, 32, 4, Brushes.Transparent);
        Text(b, icon, 9, 8, 16, ink, false, 0, true);
        Click(b, act, tip);
        Hot(b);
    }
    int ry;
    int popup;
    void Toggle(string title, bool on, Action act)
    {
        var r = Box(root, 14, ry, 328, 52, 9, C(card), true);
        ry += 60;
        Text(r, title, 13, 16, 13, ink, false, 246);
        var sw = Box(r, 271, 15, 41, 21, 11, C(on ? accent : dark ? "686868" : "BBBBBB"));
        Box(sw, on ? 24 : 4, 4, 13, 13, 7, C(on && dark ? "191919" : "FFFFFF"));
        Click(r, act, title);
    }
    void Choices(string title, string[] items, int selected, Action<int> change)
    {
        var r = Box(root, 14, ry, 328, 52, 9, C(card), true);
        ry += 60;
        Text(r, title, 13, 16, 13, ink, false, 184);
        var chip = Box(r, 201, 8, 115, 34, 4, C(dark ? "454545" : "F6F6F6"), true);
        Text(chip, selected >= 0 && selected < items.Length ? items[selected] : "—", 9, 7, 13, ink, false, 82);
        Text(chip, "\uE70D", 92, 11, 12, accent, false, 0, true);
        Click(chip, () =>
        {
            var menu = new ContextMenu { FontSize = 15, MinWidth = 222, Padding = new Thickness(5), Background = C(card), Foreground = C(ink), BorderBrush = C(line), PlacementTarget = chip, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
            for (int i = 0; i < items.Length; i++)
            {
                int k = i;
                var item = new MenuItem { Header = items[k], IsChecked = selected == k, Padding = new Thickness(10, 6, 16, 6) };
                item.Click += (s, e) => { if (selected != k) Run(() => change(k)); };
                menu.Items.Add(item);
            }
            menu.Closed += (s, e) => popup = Math.Max(0, popup - 1);
            popup++;
            menu.IsOpen = true;
        }, title);
    }
    void Range(string title, int val, int lo, int hi, Action<int> set, bool continuous = false)
    {
        var r = Box(root, 14, ry, 328, 74, 9, C(card));
        ry += 82;
        int dest = page == 0 ? (lo == 1 ? 3 : 4) : 0;
        if (dest != 0)
        {
            Text(r, glyph[dest], 13, 10, 16, accent, false, 0, true);
            Arrow(r, 302, 12);
        }
        Text(r, title, dest == 0 ? 13 : 37, 9, 13, ink, false, 220);
        if (dest != 0)
        {
            var top = Box(r, 0, 0, 328, 32, 12, Brushes.Transparent);
            Click(top, () => Navigate(dest), labels[dest]);
        }
        if (val >= 0)
            Slide(r, 12, 34, 304, 30, val, lo, hi, set, continuous, title, "", dest == 0 ? 247 : 227, 8);
        else
            Text(r, NA(), 13, 38, 13, sub);
    }
    void Slide(Canvas c, int x, int y, int width, int h, int value, int lo, int hi, Action<int> set, bool continuous, string title, string icon, int tx, int ty)
    {
        var percent = Text(c, "", tx, ty, 12, sub, false, 55);
        percent.TextAlignment = TextAlignment.Right;
        var track = Box(c, x, y, width, h, 0, Brushes.Transparent);
        var rail = (B)track.Parent;
        rail.ClipToBounds = true;
        rail.Cursor = Cursors.Hand;
        rail.Focusable = !dock;
        System.Windows.Automation.AutomationProperties.SetName(rail, title);
        Box(track, 12, 13, width - 24, 4, 2, C(dark ? "939393" : "898989"));
        var fill = Box(track, 12, 13, width - 24, 4, 2, C(accent));
        var knob = Box(track, 5, 5, 20, 20, 10, C(dark ? "454545" : "FFFFFF"), true);
        Box(knob, 4, 4, 10, 10, 5, C(accent));
        ((B)knob.Parent).Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 3, ShadowDepth = 1, Opacity = .28 };
        int last = value;
        Action<int> paint = n =>
        {
            double z = Math.Clamp((n - lo) / (double)(hi - lo), 0, 1);
            double pos = z * (width - h);
            Canvas.SetLeft((B)knob.Parent, pos + 5);
            ((B)fill.Parent).Width = pos + 3;

            percent.Text = icon=="music"? MusicServices.Time(n) : n + (hi == 100 ? "%" : " / " + hi);
            last = n;
        };
        paint(value);
        Action<double> move = px =>
        {
            int n = (int)Math.Round(lo + Math.Clamp((px - h * .5) / (width - h), 0, 1) * (hi - lo));
            if (n == last)
                return;
            paint(n);
            if (continuous)
                Run(() => set(n));
        };
        rail.MouseLeftButtonDown += (s, e) => { e.Handled = true; if (!dock) rail.Focus(); dragging = rail.CaptureMouse(); if (dragging) move(e.GetPosition(rail).X); };
        rail.MouseMove += (s, e) => { if (rail.IsMouseCaptured) move(e.GetPosition(rail).X); };
        rail.LostMouseCapture += (s, e) =>
        {
            if (!dragging) return;
            dragging = false;
            if (!writing) Draw();
        };
        rail.MouseLeftButtonUp += (s, e) => { if (!rail.IsMouseCaptured) return; e.Handled = true; move(e.GetPosition(rail).X); dragging = false; rail.ReleaseMouseCapture(); if (!continuous) Run(() => set(last)); else if (!writing) Draw(); };
        rail.KeyDown += (s, e) => { if (e.Key != Key.Left && e.Key != Key.Right) return; e.Handled = true; int n = Math.Clamp(last + (e.Key == Key.Right ? 1 : -1), lo, hi); paint(n); Run(() => set(n)); };
    }
    void Row(string title, string value, Action action = null)
    {
        var r = Box(root, 14, ry, 328, 52, 9, C(card), true);
        ry += 60;
        Text(r, title, 13, 16, 13, ink, false, 146);
        Text(r, value, 157, 16, 13, action == null ? sub : accent, false, action == null ? 156 : 136).TextAlignment = TextAlignment.Right;
        if (action != null)
        {
            Arrow(r, 299, 19);
            Click(r, action, title);
        }
    }
    async void ToggleDesktop(string screen)
    {
        if (preparing) return;
        if (!Features.On(Mod.Simulator)){OpenCenter(Mod.Simulator);return;}
        if (HaloEngine.DesktopOpen) HaloEngine.CloseDesktop();
        else HaloEngine.OpenDesktop(screen, hardware.Wide);
        Draw();
        await Task.Delay(350);
        if (IsVisible && page == 1) Draw();
    }

    async void ShowCompatibility()
    {
        if (testing) return;
        try
        {
            var report = await Task.Run(() => TouchBarProfile.Read().Report());
            var note = T("Il controllo è locale. Vuoi copiare il riepilogo negli appunti per condividerlo tu su GitHub?",
                "This check runs locally. Copy the summary to your clipboard to share it yourself on GitHub?");
            if (MessageBox.Show(report + Environment.NewLine + Environment.NewLine + note,
                "FarinaBook · " + T("Compatibilità", "Compatibility"), MessageBoxButton.YesNo,
                MessageBoxImage.Information, MessageBoxResult.No) == MessageBoxResult.Yes)
                Clipboard.SetText(report);
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, Brand); }
    }

    void PanelControls()
    {
        if (hardware.Model.Length != 0) Row(T("Modello", "Model"), hardware.Model);
        if (HaloEngine.Physical)
        {
            string size = Regex.Match(status, @"^Live (\d+x\d+) ").Groups[1].Value;
            Row("Touch Bar", live ? size.Replace("x", " × ") : hardware.Summary(!en));
            Row(T("Preferiti", "Favorites"), live ? T("Gestisci app", "Manage apps") + " (" + Field("favorites") + ")" : "—", live ? (Action)Favorites : null);
            Row(T("Riconnetti Touch Bar", "Reconnect Touch Bar"), T("Riprova", "Retry"), () => { HaloEngine.Reconnect(); live = false; Draw(); });
            Row(T("Tasto Fn fisico", "Physical Fn key"), active(fn));
            Range(T("Luce tastiera", "Keyboard backlight"), keyboard, 0, 100, SetKeyboard);
            Row(T("Compatibilità", "Compatibility"), T("Diagnosi locale", "Local check"), ShowCompatibility);
            return;
        }

        bool open = HaloEngine.DesktopOpen;
        bool guide = hardware.Binding == PanelBinding.OtherDriver && hardware.Family == MacFamily.T2;
        if (!open && (hardware.CanPrepare || guide))
            Row("Touch Bar · T2", guide ? T("Guida", "Guide") : T("Configura", "Set up"), Prepare);
        else Row("Touch Bar", hardware.Summary(!en));
        if(testing){
            Row(T("Schermo","Display"),"1 · 1920 px");
            Toggle("Farina Hub Desktop",false,()=>{});
            Row(T("Compatibilità","Compatibility"),T("Diagnosi locale","Local check"),ShowCompatibility);
            return;
        }
        var screens = F.Screen.AllScreens;
        int index = Array.FindIndex(screens, s => s.DeviceName == selectedDisplay);
        if (index < 0) index = Array.FindIndex(screens, s => s.Primary);
        if (index < 0)
        {
            Row(T("Compatibilità", "Compatibility"), T("Diagnosi locale", "Local check"), ShowCompatibility);
            return;
        }
        var screen = screens[index];
        string[] labels = Array.ConvertAll(screens, s => s.DeviceName.Replace(@"\\.\DISPLAY", "") + " · " + s.Bounds.Width + " px");
        if (!open && screens.Length > 1)
            Choices(T("Schermo", "Display"), labels, index, i => { selectedDisplay = screens[i].DeviceName; Draw(); });
        else Row(T("Schermo", "Display"), labels[index]);
        Toggle("Farina Hub Desktop", open, () => ToggleDesktop(screen.DeviceName));
        if (open) Row(T("Preferiti", "Favorites"), T("Gestisci app", "Manage apps"), Favorites);
        else if (HaloEngine.DesktopFailed)
            Row("Farina Hub", T("Avvio non riuscito", "Could not start"));
        Row(T("Compatibilità", "Compatibility"), T("Diagnosi locale", "Local check"), ShowCompatibility);
    }

    void Detail()
    {
        ry = 57;
        switch (page)
        {
            case 12: MusicPanel(); break;
            case 13: OutputPanel(); break;
            case 14: ServicesPanel(); break;
            case 15: ListeningPanel(); break;
            case 11:
                Row(T("Lettore PDF","PDF reader"),T("Apri PDF","Open PDF"),DeskReader.Open);
                Row("Webex",!testing && WebexLink.Available ? T("Gestisci link","Manage link") : T("Imposta link","Set link"),WebexLink.Configure);
                if(!testing && WebexLink.Available)Row(T("Invito Webex","Webex invitation"),T("Apri nel browser","Open in browser"),()=>global::Favorites.Sta(WebexLink.Open));
                if(Features.On(Mod.AI) && (testing || AssistantKeys.Installed))
                    Row("ChatGPT / Codex",T("Apri app","Open app"),AssistantKeys.Open);
                Toggle(T("Controlli automatici per app","Automatic app controls"),DeskTools.Automatic,()=>{DeskTools.Automatic=!DeskTools.Automatic; Draw();});
                if(live || HaloEngine.DesktopOpen || testing)
                {
                    if(Meeting.Current==null && !Meeting.InBackground){
                        Row(T("Strumenti","Tools"),T("Mostra sulla barra","Show on bar"),()=>DeskTools.Request(DeskTools.Hub));
                        Row(T("Mixer audio","Audio mixer"),"Farina Hub",()=>DeskTools.Request(DeskTools.Mixer));
                        Row(T("Timer di studio","Focus timer"),"Farina Hub",()=>DeskTools.Request(DeskTools.Focus));
                        if(Features.On(Mod.Game))Row(T("Gioco","Gaming"),"Farina Hub",()=>DeskTools.Request(DeskTools.Game));
                    } else Row("Farina Hub",T("Riunione attiva","Meeting active"));
                } else Row("Farina Hub",T("Apri la barra","Open bar"),()=>Navigate(1));
                break;
            case 10:
                MeetingPanel();
                break;
            case 9:
                Range(labels[9], keyboard, 0, 100, SetKeyboard);
                break;
            case 1:
                PanelControls();
                break;
            case 2:
                if (testing || swipe?.Ready == true)
                    Toggle(T("Indietro e avanti con due dita", "Two-finger back and forward"), testing || swipe.Enabled, () => { swipe.Toggle(); Draw(); });
                else
                    Row(T("Gesti a due dita", "Two-finger gestures"), T("Riprova", "Retry"), () => { swipe.Start(); Draw(); });
                if (pad != null && (pad[3] & 1) != 0)
                {
                    Range(T("Velocità puntatore", "Pointer speed"), (int)pad[6], 1, 20, n => ChangePad(a => a[6] = (uint)n));
                    Choices(T("Sensibilità dopo la digitazione", "Sensitivity after typing"), en ? new[] { "Highest", "High", "Medium", "Low", "Lowest" } : new[] { "Massima", "Alta", "Media", "Bassa", "Minima" }, (int)pad[5], n => ChangePad(a => a[5] = (uint)n));
                    PadToggle(T("Tocca per fare clic", "Tap to click"), 4);
                    PadToggle(T("Clic destro con due dita", "Two-finger right click"), 16);
                    PadToggle(T("Scorrimento a due dita", "Two-finger scrolling"), 128);
                    PadToggle(T("Scorrimento naturale", "Natural scrolling"), 512, true);
                    PadToggle(T("Pizzica per ingrandire", "Pinch to zoom"), 256);
                }
                else
                    Row("Precision Touchpad", NA());
                break;
            case 3:
                Range(T("Luminosità schermo", "Display brightness"), brightness, 1, 100, SetBrightness, true);
                Range(T("Luce tastiera", "Keyboard backlight"), keyboard, 0, 100, SetKeyboard);
                Row(T("Risoluzione", "Resolution"), display);
                Row("GPU", gpu);
                break;
            case 4:
                Range(T("Volume uscita", "Output volume"), volume, 0, 100, n => Sound(false, n), true);
                if (volume >= 0)
                    Toggle(T("Audio attivo", "Sound enabled") + "   ·   " + speaker, !mute, () => Sound(false, -1));
                Range(T("Livello microfono", "Microphone level"), micro, 0, 100, n => Sound(true, n), true);
                if (micro >= 0)
                    Toggle(T("Microfono attivo", "Microphone enabled") + "   ·   " + micName, !micMute, () => Sound(true, -1));
                if (privacy.Cam >= 0)
                    Toggle(T("Fotocamera integrata", "Built-in camera"), privacy.Cam == 1, Camera);
                else
                    Row(T("Fotocamera integrata", "Built-in camera"), NA());
                Row(T("Mixer applicazioni", "App mixer"), T("Regola le singole app", "Adjust individual apps"), () => Navigate(8));
                break;
            case 5:
                if(testing){Row("Wi-Fi","1 Gbps");Row("Bluetooth",T("Attivo","On"));break;}
                RadioRow("Wi-Fi", wlan);
                RadioRow("Bluetooth", bluetooth);
                Row(T("Connessione Wi-Fi", "Wi-Fi connection"), wifi ? T("Connesso", "Connected") : T("Non connesso", "Offline"));
                foreach (var n in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces().Where(a => a.Speed > 0 && a.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up && (a.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Wireless80211 || a.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Ethernet)).Take(3))
                    Row(n.Name, n.Speed > 0 ? (n.Speed / 1000000) + " Mbps" : "—");
                break;
            case 6:
                Row(T("Batteria", "Battery"), Battery() + "   ·   " + Power());
                Row(T("Piano attivo", "Active plan"), testing?plan:Plan());
                if(Features.On(Mod.Power))Row("FarinaPower",T("Profili CPU","CPU profiles"),()=>OpenCenter(Mod.Power));
                if(testing)break;
                try
                {
                    TimeoutRow(false, false);
                    TimeoutRow(true, false);
                    TimeoutRow(false, true);
                    TimeoutRow(true, true);
                }
                catch { Row(T("Timer", "Timers"), NA()); }
                break;
            case 8:
                Row(T("Torna ad Audio", "Back to Sound"), speaker, () => Navigate(4));
                if(testing){Row("Music","46%");Row("Browser","72%");}else Mix();
                break;
            case 7:
                Row(T("Aspetto", "Appearance"), dark ? T("Scuro", "Dark") : T("Chiaro", "Light"), () => { dark = !dark; Draw(); });
                Row(T("Lingua", "Language"), en ? "English" : "Italiano");
                foreach (int p in new[] { 3, 4, 5 })
                    Row(labels[p], "›", () => Navigate(p));
                Row(T("Versione", "Version"), "FarinaBook " + HardwareSetup.Version);
                Row(T("Modello", "Model"), model);
                Row(T("Esci da FarinaBook", "Quit FarinaBook"), T("Ferma barra e gesti", "Stops bar and gestures"), () => Close());
                break;
        }
    }
    static bool Running(string name)
    {
        var all = Process.GetProcessesByName(name);
        foreach (var p in all)
            p.Dispose();
        return all.Length > 0;
    }
    static string Query(string ns, string table, string column)
    {
        try
        {
            using (var q = new ManagementObjectSearcher(ns, "SELECT " + column + " FROM " + table))
            using (var results = q.Get())
            {
                foreach (ManagementObject row in results)
                using (row)
                {
                    return Convert.ToString(row[column]);
                }
            }
        }
        catch { }
        return "";
    }
    static string Plan()
    {
        try
        {
            var key = @"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Power\User\PowerSchemes";
            string id = (string)Registry.GetValue(key, "ActivePowerScheme", "");
            if (id == "381b4222-f694-41f0-9685-ff5bb260df2e")
                return T("Bilanciato", "Balanced");
            string s = (string)Registry.GetValue(key + @"\" + id, "FriendlyName", "");
            if (s.Length > 0)
                return s.Substring(s.LastIndexOf(';') + 1);
        }
        catch { }
        return "—";
    }
    void Refresh(bool first)
    {
        if (testing || WindowState == WindowState.Minimized || busy || dragging || writing || popup > 0)
            return;
        busy = true;
        int revision = lightRevision;
        Task.Run(async () =>
        {
            try
            {
                status = HaloEngine.Status;
                live = status.StartsWith("Live ", StringComparison.Ordinal);
                if (first || page == 1 && !live && !HaloEngine.DesktopOpen)
                    hardware = TouchBarProfile.Read();
                if (first)
                {
                    model = Query(@"root\cimv2", "Win32_ComputerSystem", "Model");
                    cpu = Query(@"root\cimv2", "Win32_Processor", "Name").Replace("(R)", "").Replace("(TM)", "").Split('@')[0].Replace(" CPU", "").Trim();
                    long bytes;
                    if (long.TryParse(Query(@"root\cimv2", "Win32_ComputerSystem", "TotalPhysicalMemory"), out bytes))
                        ram = Math.Round(bytes / 1073741824d) + " GB";
                    gpu = Query(@"root\cimv2", "Win32_VideoController", "Name");
                    string w = Query(@"root\cimv2", "Win32_VideoController", "CurrentHorizontalResolution"), h = Query(@"root\cimv2", "Win32_VideoController", "CurrentVerticalResolution");
                    if (w != "" && h != "")
                        display = w + " × " + h;
                }
                GetSound();
                privacy.Read();
                try
                {
                    pad = PadPrefs.Read();
                }
                catch { }
                await Radios();
                int keyValue = -1, screenValue = -1;
                try { keyValue = WindowsTouchBar.Interop.KeyboardBacklightAPI.GetCurrentBrightness(); }
                catch { }
                try { screenValue = DisplayLight.Apply(null); }
                catch { }
                await Dispatcher.InvokeAsync(() =>
                {
                    if (revision != lightRevision || writing || dragging) return;
                    keyboard = keyValue;
                    brightness = screenValue;
                    level = brightness < 0 ? "—" : brightness + "%";
                });
                fn = Running("HaloDeckFn");
                speed = Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\PrecisionTouchPad", "CursorSpeed", 10));
                plan = Plan();
                wifi = false;
                foreach (var n in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
                if (n.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Wireless80211 && n.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up)
                    wifi = true;

            }
            catch { }
            _ = Dispatcher.BeginInvoke(new Action(() => { busy = false; if (!dragging && !writing && popup == 0 && Mouse.LeftButton != MouseButtonState.Pressed && Mouse.Captured == null) Draw();  }));
        });
    }
    Swipe swipe;
    [DllImport("user32.dll")] static extern void keybd_event(byte k, byte scan, uint flags, UIntPtr info);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k);
    async void Reveal()
    {
        await Task.Delay(130);
        skip = false;
        var cls = new System.Text.StringBuilder(80);
        GetClassName(GetForegroundWindow(), cls, 80);
        if (cls.ToString() == "ControlCenterWindow")
        {
            Follow();
            Navigate(Meeting.Current==null ? 0 : 10);
            return;
        }
        foreach (var k in new[] { 16, 17, 18, 91, 92, 65 })
        if (GetAsyncKeyState(k) < 0)
            return;
        keybd_event(91, 0, 1, UIntPtr.Zero);
        keybd_event(65, 0, 0, UIntPtr.Zero);
        keybd_event(65, 0, 2, UIntPtr.Zero);
        keybd_event(91, 0, 3, UIntPtr.Zero);
    }
    public FarinaBook()
    {
        dock = testing;
        Title = Brand;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = !testing;
        ShowInTaskbar = false;
        Width = 356;
        Height = 379;
        root = new Canvas { Width = 356, Height = 379 };
        Content = root;
        if(testing){
            hardware=previewProfile??TouchBarProfile.Identify("MacBookPro16,1",PanelBinding.VBoxUsb,true);
            live=HaloEngine.Physical;fn=true;
            status=live?"Live 2008x60 favorites=5 ":"";
            speaker=T("Altoparlanti","Speakers");micName=T("Integrato","Built-in");
            volume=46;micro=72;keyboard=45;brightness=68;level="68%";privacy.Cam=0;micMute=true;
            model="MacBookPro16,1";cpu="Intel Core i7";ram="16 GB";display="3072 × 1920";
            plan=T("Bilanciato","Balanced");gpu="AMD Radeon Pro";pad=new uint[]{0,0,0,1,1,1,11,0,0,0};
        }
        Draw();
        if(!testing)Loaded += (s, e) => Refresh(true);
        if (!testing)
        {
            SourceInitialized += (s, e) => { var src = (System.Windows.Interop.HwndSource)PresentationSource.FromVisual(this); src.AddHook((IntPtr h, int msg, IntPtr wp, IntPtr lp, ref bool handled) => { if (dock && msg == 0x21) { handled = true; return (IntPtr)3; } return IntPtr.Zero; }); };
            var watch = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(155) };
            watch.Tick += (s, e) => { Follow(); RefreshMusic(); };
            watch.Start();
            swipe = new Swipe();
            try
            {
                swipe.Start();
            }
            catch { swipe.Dispose(); swipe = new Swipe(); }
            Closed += (s, e) => { watch.Stop(); swipe.Dispose();center?.Close(); };
            Deactivated += (s, e) => { if (!dock && popup == 0 && !dragging) Hide(); };
            var tick = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6) };
            tick.Tick += (s, e) => { if (IsVisible) Refresh(false); };
            tick.Start();
        }
        IsVisibleChanged+=(_,_)=>listeningOpen=IsVisible && page==15;
        KeyDown += (s, e) => { if (e.Key == Key.Escape) { if (page == 0) Hide(); else Navigate(0); } if (e.Key == Key.F5) Refresh(true); };
    }
    bool restart, preparing;
    async void Prepare()
    {
        if (preparing || HaloEngine.DesktopOpen)
            return;
        preparing = true;
        try
        {
            using var helper = Process.Start(IO.Combine(HaloEngine.Root, "HaloDeck.exe"), "--prepare");
            await helper.WaitForExitAsync();
            if (helper.ExitCode == 0 && HaloEngine.Prepared)
            {
                restart = true;
                Close();
            }
        }
        catch (Exception e) { MessageBox.Show(e.Message, Brand); }
        finally { preparing = false; }
    }
    static int previewPage;
    void LaunchDesktop(){
        if(MusicServices.InCall || HaloEngine.Physical){Reveal();return;}
        if(!Features.On(Mod.Simulator)){OpenCenter(Mod.Simulator);return;}
        if(!HaloEngine.DesktopOpen)HaloEngine.OpenDesktop("",false);
        else OpenCenter(Mod.Simulator);
    }
    [STAThread]
    static void Main(string[] args)
    {

        if (args.Length > 0 && args[0].StartsWith("chrome-extension:", StringComparison.OrdinalIgnoreCase))
        {
            Environment.ExitCode = MeetingBridge.Forward(args[0],args.Length==3 && args[1]=="--test-pipe" && Guid.TryParse(args[2],out var pipe) ? pipe : null).GetAwaiter().GetResult();
            return;
        }
        if (args.Length == 1 && args[0] is "--register-meetings" or "--unregister-meetings")
        {
            Environment.ExitCode = MeetingBridge.Register(args[0]=="--unregister-meetings");
            return;
        }
        if (args.Length == 1 && args[0] == "--compatibility")
        {
            Console.WriteLine(TouchBarProfile.Read().Report());
            return;
        }
        if (args.Length == 1 && args[0] == "--test-desktop")
        {
            var dir = Directory.CreateTempSubdirectory("FarinaBook-desktop-");
            string original = Environment.CurrentDirectory;
            try
            {
                Directory.SetCurrentDirectory(dir.FullName);
                Environment.ExitCode = HaloEngine.TestDesktop() ? 0 : 1;
            }
            finally
            {
                HaloEngine.Stop();
                Directory.SetCurrentDirectory(original);
                File.Delete(IO.Combine(dir.FullName, "status.txt"));
                dir.Delete();
            }
            return;
        }
        if (args.Contains("--self-test"))
        {
            Environment.ExitCode = Regression();
            return;
        }
        if (args.Contains("--test-swipe"))
        {
            Environment.ExitCode = Swipe.Tests() ? 0 : 1;
            return;
        }
        if (args.Length > 0)
            int.TryParse(args.Last(), out previewPage);
        testing = args.Contains("--preview");
        dark = args.Contains("--dark") || (!args.Contains("--light") && WindowsDark());
        en = args.Contains("--en") || (!args.Contains("--it") && !UiLanguage.Italian);
        if (testing)
        {
            if(args.Contains("--brand")){HubBrand.Export(new FarinaBook().root);return;}
            if(args.Contains("--center")){new FeatureCenter(dark).Preview(dark?"night-":"day-");return;}
            if(args.Contains("--music-panels")){
                var test=new FarinaBook();
                foreach(int index in new[]{0,12,13,14,10}){
                    Meeting.Current=index==10?CallState.Sample:null;
                    test.Navigate(index);
                    var area=test.root;
                    var size=new Size(area.Width,area.Height);
                    area.Measure(size);
                    area.Arrange(new Rect(size));
                    area.UpdateLayout();
                    var bitmap=new RenderTargetBitmap((int)area.Width,(int)area.Height,96,96,PixelFormats.Pbgra32);
                    bitmap.Render(area);
                    var png=new PngBitmapEncoder();
                    png.Frames.Add(BitmapFrame.Create(bitmap));
                    using var target=File.Create(IO.Combine(AppContext.BaseDirectory,"panel-"+index+".png"));
                    png.Save(target);
                }
                return;
            }
            if (args.Contains("--t1-demo")) previewProfile = TouchBarProfile.Identify("MacBookPro14,3", PanelBinding.Missing, false);
            if (args.Contains("--meeting-demo")) Meeting.Current=CallState.Sample;
            if (previewPage < 0 || previewPage > 15) { Environment.ExitCode = 2; return; }
            var preview=new FarinaBook();
            preview.Navigate(previewPage);
            var dimensions=new Size(preview.root.Width,preview.root.Height);
            preview.root.Measure(dimensions);preview.root.Arrange(new Rect(dimensions));preview.root.UpdateLayout();
            var render=new RenderTargetBitmap((int)dimensions.Width,(int)dimensions.Height,96,96,PixelFormats.Pbgra32);
            render.Render(preview.root);
            var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(render));
            using var output=File.Create(IO.Combine(AppContext.BaseDirectory,"preview.png"));encoder.Save(output);
            return;
        }
        bool desktopRequested=args.Contains("--desktop");
        using var desktopEvent=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\FarinaBookDesktopV1");
        using var signal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\FarinaBookPanel05", out bool owner);
        if (!owner)
        {
            if(desktopRequested)desktopEvent.Set();
            else if (!args.Contains("--tray"))signal.Set();
            return;
        }
        if (!desktopRequested && !HaloEngine.Physical && HaloEngine.Prepared &&
            TouchBarProfile.Identify(TouchBarProfile.ReadModel(), PanelBinding.Unknown, false).Family == MacFamily.T2)
        {
            signal.Dispose();
            var child = new ProcessStartInfo(HaloEngine.HardwareExe);
            if(desktopRequested)child.ArgumentList.Add("--desktop");
            if (args.Contains("--tray")) child.ArgumentList.Add("--tray");
            if (args.Contains("--browser-preview")) child.ArgumentList.Add("--browser-preview");
            Process.Start(child);
            return;
        }
        var app = new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};
        var win = new FarinaBook();
        app.MainWindow=win;
        var w = ThreadPool.RegisterWaitForSingleObject(signal, (s, t) => win.Dispatcher.BeginInvoke(new Action(win.Reveal)), null, -1, false);
        win.ShowActivated = false;
        win.Opacity = 0;
        win.Show();
        win.Hide();
        win.Opacity = 1;
        if (!desktopRequested && !args.Contains("--tray"))win.Reveal();
        MeetingMonitor.Start();
        HaloEngine.Start(args.Contains("--browser-preview"));
        win.StartCenter();
        var desktopWait=ThreadPool.RegisterWaitForSingleObject(desktopEvent,(_,_)=>win.Dispatcher.BeginInvoke(new Action(win.LaunchDesktop)),null,-1,false);
        if(desktopRequested)win.LaunchDesktop();
        if(args.Contains("--show-music"))DeskTools.Request(MusicDeck.Now);
        try
        {
            app.Run();
        }
        finally { CenterService.Stop(); MeetingMonitor.Stop(); HaloEngine.Stop(); w.Unregister(null);desktopWait.Unregister(null); }
        if (win.restart)
        {
            signal.Dispose();
            Process.Start(HaloEngine.HardwareExe);
        }
    }
}

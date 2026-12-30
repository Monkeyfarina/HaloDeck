using System.Collections.Concurrent;
using WindowsTouchBar.Events;

// Pointer events and the WinForms message pump run on the renderer thread.
internal sealed class DesktopPointer(ConcurrentQueue<TouchEventArgs> input, int height)
{
    bool held;
    internal void Reset()
    {
        held = false;
        input.Clear();
        input.Enqueue(new TouchEventArgs(-1, 0, TouchEventType.TouchUp));
    }
    internal void LostCapture()
    {
        if (held) Reset();
    }
    internal void Send(int x, TouchEventType type)
    {
        if (type == TouchEventType.TouchDown) held = true;
        if (!held) return;
        if (x < 0) { Reset(); return; }
        if (type == TouchEventType.TouchUp) held = false;
        input.Enqueue(new TouchEventArgs(x, height / 2, type));
    }
}

// Use the Windows display and primary pointer, without claiming a USB device.
// A tap should leave the target application (including the active call) focused.
sealed class DesktopBar : Form
{
    const int WM_MOUSEACTIVATE = 0x21, MA_NOACTIVATE = 3, WS_EX_NOACTIVATE = 0x08000000;
    sealed class Surface : PictureBox
    {
        protected override void WndProc(ref Message m)
        {
            // Let a long press reach HaloDeck instead of the pen context menu.
            if (m.Msg == 0x02CC) { m.Result = (IntPtr)1; return; }
            if (m.Msg == WM_MOUSEACTIVATE) { m.Result = (IntPtr)MA_NOACTIVATE; return; }
            base.WndProc(ref m);
        }
    }
    readonly Surface panel = new() { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.StretchImage };
    readonly string? target;
    readonly DesktopPointer pointer;
    readonly int canvasWidth, canvasHeight;
    long nextCheck;
    Rectangle lastArea;
    protected override bool ShowWithoutActivation => true;
    protected override CreateParams CreateParams
    {
        get { var p = base.CreateParams; p.ExStyle |= WS_EX_NOACTIVATE; return p; }
    }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_MOUSEACTIVATE) { m.Result = (IntPtr)MA_NOACTIVATE; return; }
        if (m.Msg is 0x007E or 0x02E0) // WM_DISPLAYCHANGE, WM_DPICHANGED
        {
            pointer?.Reset();
            nextCheck = 0;
            lastArea = Rectangle.Empty;
        }
        base.WndProc(ref m);
    }
    internal static int Map(Point point, Size surface, int width) =>
        point.X < 0 || point.Y < 0 || point.X >= surface.Width || point.Y >= surface.Height
        ? -1 : (int)((long)point.X * width / surface.Width);

    internal static Rectangle Fit(Rectangle area, int width, int height, bool dock)
    {
        int size = Math.Clamp(area.Width - (dock ? 0 : 48), 1, width);
        int h = Math.Min(Math.Max(1, area.Height), Math.Max(46, size * height / width));
        return new Rectangle(area.Left + (area.Width - size) / 2, area.Bottom - h, size, h);
    }
    int zoom;
    bool Place()
    {
        Screen? screen = target == null ? Screen.PrimaryScreen :
            Screen.AllScreens.FirstOrDefault(s => s.DeviceName == target);
        if (screen == null) return false;
        var area = screen.WorkingArea;
        int scale=Features.On(Mod.Simulator)?Features.Settings.Zoom:100;
        if (lastArea == area && scale==zoom) return true;
        zoom=scale;
        if (!lastArea.IsEmpty) pointer.Reset();
        lastArea = area;
        var bounds = Fit(area, canvasWidth, canvasHeight, target != null);
        int scaled=Math.Clamp(bounds.Width*zoom/100,1,area.Width);
        int height=Math.Clamp(bounds.Height*zoom/100,30,Math.Max(30,area.Height));
        bounds=new Rectangle(area.Left+(area.Width-scaled)/2,area.Bottom-height,scaled,height);
        ClientSize = bounds.Size;
        Location = target != null ? bounds.Location :
            new Point(area.Left + (area.Width - Width) / 2, Math.Max(area.Top, area.Bottom - Height - 18));
        return true;
    }

    public DesktopBar(int width, int height, ConcurrentQueue<TouchEventArgs> input, bool smoke, string? screenId)
    {
        target = screenId;
        pointer = new DesktopPointer(input, height);
        canvasWidth = width;
        canvasHeight = height;
        if (smoke) Enabled = false;
        Text = "Farina Hub   •   Desktop";
        FormBorderStyle = target == null ? FormBorderStyle.FixedSingle : FormBorderStyle.None;
        ShowInTaskbar = target == null;
        MaximizeBox = false;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        if (!Place()) throw new IOException("Display unavailable");
        Controls.Add(panel);
        int X(MouseEventArgs e) => Map(e.Location, panel.ClientSize, width);
        panel.MouseDown += (_, e) => { if (e.Button == MouseButtons.Left) pointer.Send(X(e), TouchEventType.TouchDown); };
        panel.MouseMove += (_, e) => pointer.Send(X(e), TouchEventType.TouchMove);
        panel.MouseUp += (_, e) => { if (e.Button == MouseButtons.Left) pointer.Send(X(e), TouchEventType.TouchUp); };
        panel.MouseCaptureChanged += (_, _) => { if (!panel.Capture) pointer.LostCapture(); };
        Show();
    }
    public bool PaintFrame(Bitmap image)
    {
        if (IsDisposed) return false;
        if ((target != null || lastArea.IsEmpty) && Environment.TickCount64 >= nextCheck)
        {
            nextCheck = Environment.TickCount64 + 1000;
            if (!Place()) return false;
        }
        panel.Image = image;
        panel.Invalidate();
        Application.DoEvents();
        return !IsDisposed;
    }
}

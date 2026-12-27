using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Drawing.Drawing2D;

sealed class BrowserPreview : IDisposable
{
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint id);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out Rectangle r);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, ref Point point);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point point);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder text, int max);
    [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
    static string Normalize(string s) => new string(s.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
    public Bitmap? Thumb;
    long next;
    IntPtr window;
    string title = "";
    public void Dispose()
    {
        Thumb?.Dispose();
        Thumb = null;
        window = IntPtr.Zero;
        title = "";
        next = 0;
    }
    public void Begin(string media)
    {
        Dispose();
        window = GetForegroundWindow();
        title = Normalize(media);
        next = Environment.TickCount64 + 140;
    }
    public void Update()
    {
        if (window == IntPtr.Zero || window != GetForegroundWindow())
        {
            Dispose();
            return;
        }
        if (Environment.TickCount64 < next)
            return;
        next = Environment.TickCount64 + 130;
        var old = SetThreadDpiAwarenessContext(new IntPtr(-4));
        try
        {
            GetWindowThreadProcessId(window, out uint pid);
            using var proc = Process.GetProcessById((int)pid);
            if (proc.ProcessName.ToLowerInvariant() is not ("chrome" or "msedge"))
            {
                Dispose();
                return;
            }
            var caption = new StringBuilder(1024);
            GetWindowText(window, caption, caption.Capacity);
            if (title.Length < 3 || !Normalize(caption.ToString()).Contains(title[..Math.Min(title.Length, 32)]))
            {
                Dispose();
                return;
            }
            if (!GetClientRect(window, out Rectangle r) || r.Width < 360 || r.Height < 320)
            {
                Dispose();
                return;
            }
            Point center = new(r.Width / 2, r.Height / 2);
            if (!ClientToScreen(window, ref center))
            {
                Dispose();
                return;
            }
            int unit = Math.Min(36, Math.Min(r.Width / 22, (r.Height - 230) / 9));
            int width = 16 * unit, height = 9 * unit;
            var rect = new Rectangle(center.X - width / 2, center.Y - height / 2, width, height);
            if (!SystemInformation.VirtualScreen.Contains(rect))
            {
                Dispose();
                return;
            }
            for (int x = 0; x <= 4; x++)
                for (int y = 0; y <= 3; y++)
                    if (GetAncestor(WindowFromPoint(new Point(rect.Left + (width - 1) * x / 4, rect.Top + (height - 1) * y / 3)), 2) != window)
                    {
                        Dispose();
                        return;
                    }
            if (GetForegroundWindow() != window)
            {
                Dispose();
                return;
            }
            using var frame = new Bitmap(width, height);
            using (var g = Graphics.FromImage(frame))
                g.CopyFromScreen(rect.Location, Point.Empty, rect.Size, CopyPixelOperation.SourceCopy);
            if (GetForegroundWindow() != window)
            {
                Dispose();
                return;
            }
            Thumb ??= new Bitmap(100, 56);
            using var small = Graphics.FromImage(Thumb);
            small.InterpolationMode = InterpolationMode.HighQualityBilinear;
            small.DrawImage(frame, 0, 0, 100, 56);
        }
        catch { Dispose(); }
        finally { if (old != IntPtr.Zero) SetThreadDpiAwarenessContext(old); }
    }
}

sealed class ScrubQueue(Player player)
{
    readonly object gate = new();
    (Track item, double seconds, bool final)? pending;
    bool busy;
    public void Push(Track item, double seconds, bool final)
    {
        lock (gate)
        {
            pending = (item, seconds, final);
            if (busy)
                return;
            busy = true;
        }
        _ = Task.Run(Run);
    }
    async Task Run()
    {
        while (true)
        {
            (Track item, double seconds, bool final) job;
            lock (gate)
            {
                if (!pending.HasValue)
                {
                    busy = false;
                    return;
                }
                job = pending.Value;
                pending = null;
            }
            await player.SeekTo(job.item, job.seconds);
            if (!job.final)
                await Task.Delay(170);
        }
    }
}

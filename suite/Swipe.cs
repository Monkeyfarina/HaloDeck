using System;
using System.IO;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Drawing;
sealed class Swipe : NativeWindow, IDisposable
{
    [StructLayout(LayoutKind.Sequential)]
    struct Dev
    {
        public IntPtr handle; public uint type;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Reg
    {
        public ushort page, usage; public uint flags; public IntPtr target;
    }
    [DllImport("user32")] static extern uint GetRawInputDeviceList([Out] Dev[] list, ref uint count, uint size);
    [DllImport("user32")] static extern uint GetRawInputDeviceInfoW(IntPtr dev, uint cmd, IntPtr data, ref uint len);
    [DllImport("user32")] static extern bool RegisterRawInputDevices(Reg[] regs, uint n, uint size);
    [DllImport("user32")] static extern uint GetRawInputData(IntPtr h, uint cmd, IntPtr data, ref uint size, uint header);
    [DllImport("hid")] static extern int HidP_GetCaps(IntPtr pre, [Out] ushort[] caps);
    [DllImport("hid")] static extern int HidP_GetValueCaps(int t, [Out] byte[] caps, ref ushort count, IntPtr pre);
    [DllImport("hid")] static extern int HidP_GetUsageValue(int t, ushort page, ushort link, ushort usage, out uint val, IntPtr pre, IntPtr report, uint len);
    [DllImport("hid")] static extern int HidP_GetUsages(int t, ushort page, ushort link, [Out] ushort[] usages, ref uint count, IntPtr pre, IntPtr report, uint len);
    IntPtr device, pp;
    int xmax, ymax;
    ushort reportId;
    List<ushort> links = new List<ushort>();
    void Scan()
    {
        if (pp != IntPtr.Zero)
            Marshal.FreeHGlobal(pp);
        pp = device = IntPtr.Zero;
        gesture.state = 0;
        links.Clear();
        xmax = ymax = 0;
        uint n = 0, s = (uint)Marshal.SizeOf(typeof(Dev));
        GetRawInputDeviceList(null, ref n, s);
        var ds = new Dev[n];
        if (GetRawInputDeviceList(ds, ref n, s) == uint.MaxValue)
            return;
        foreach (var d in ds)
        {
            if (d.type != 2)
                continue;
            uint l = 0;
            GetRawInputDeviceInfoW(d.handle, 0x20000005, IntPtr.Zero, ref l);
            if (l == 0 || l > 1000000)
                continue;
            var mem = Marshal.AllocHGlobal((int)l);
            try
            {
                var caps = new ushort[32];
                if (GetRawInputDeviceInfoW(d.handle, 0x20000005, mem, ref l) == uint.MaxValue || HidP_GetCaps(mem, caps) < 0 || caps[0] != 5 || caps[1] != 13)
                    continue;
                ushort count = caps[24];
                var data = new byte[72 * count];
                if (HidP_GetValueCaps(0, data, ref count, mem) < 0)
                    continue;
                for (int i = 0; i < count; i++)
                {
                    int k = i * 72;
                    ushort page = BitConverter.ToUInt16(data, k), link = BitConverter.ToUInt16(data, k + 6), usage = BitConverter.ToUInt16(data, k + 56);
                    int max = BitConverter.ToInt32(data, k + 44);
                    if (page == 1 && usage == 48)
                    {
                        links.Add(link);
                        xmax = max;
                        reportId = data[k + 2];
                    }
                    if (page == 1 && usage == 49)
                        ymax = max;
                }
                if (links.Count < 2 || xmax <= 0 || ymax <= 0)
                {
                    links.Clear();
                    xmax = ymax = 0;
                    continue;
                }
                device = d.handle;
                pp = mem;
                return;
            }
            finally { if (pp != mem) Marshal.FreeHGlobal(mem); }
        }
    }
    [DllImport("user32")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32")] static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32")] static extern bool PostMessageW(IntPtr h, uint msg, IntPtr wp, IntPtr lp);
    [DllImport("user32")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32", CharSet = CharSet.Unicode, ExactSpelling = true)] static extern int GetClassNameW(IntPtr h, System.Text.StringBuilder buf, int max);
    static readonly HashSet<string> skip = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "brave", "chrome", "msedge", "firefox", "opera", "vivaldi", "zen", "arc", "msedgewebview2", "waterfox", "librewolf", "chromium" };
    static bool Allowed(IntPtr h)
    {
        if (h == IntPtr.Zero || GetForegroundWindow() != h)
            return false;
        var cls = new System.Text.StringBuilder(256);
        GetClassNameW(h, cls, 256);
        if (cls.ToString() == "Progman" || cls.ToString() == "WorkerW" || cls.ToString().StartsWith("Shell_"))
            return false;
        int pid;
        GetWindowThreadProcessId(h, out pid);
        try
        {
            using (var p = Process.GetProcessById(pid))
                    return !skip.Contains(p.ProcessName) && !WorkContext.IsGame(p.ProcessName);
        }
        catch { return false; }
    }
    class Gesture
    {
        public int state; int x, y, sep, start, last, dir; IntPtr window;
        public int Step(int n, int a, int b, int gap, int now, IntPtr win)
        {
            if (unchecked(now - last) > 160)
                state = 0;
            last = now;
            if (n == 0)
            {
                int result = state == 2 && win == window && unchecked(now - start) < 800 ? dir : 0;
                state = 0;
                return result;
            }
            if (n > 2 || state == 3 || (state != 0 && win != window))
            {
                state = 3;
                return 0;
            }
            if (n == 1)
            {
                if (state == 1)
                    state = 3;
                return 0;
            }
            if (state == 0)
            {
                state = 1;
                window = win;
                x = a;
                y = b;
                sep = gap;
                start = now;
                return 0;
            }
            int dx = a - x, dy = Math.Abs(b - y), elapsed = unchecked(now - start);
            if (elapsed > 750 || dy > 850 || Math.Abs(gap - sep) > 950 || (dy > 390 && dy > Math.Abs(dx)))
            {
                state = 3;
                return 0;
            }
            if (state == 2 && dx * dir < 2050)
            {
                state = 3;
                return 0;
            }
            if (elapsed >= 65 && elapsed <= 575 && Math.Abs(dx) >= 2600 && Math.Abs(dx) > 4 * dy)
            {
                dir = Math.Sign(dx);
                state = 2;
            }
            return 0;
        }
    }
    Gesture gesture = new Gesture();
    ushort[] usages = new ushort[32]; bool paused;
    int Value(ushort page, ushort link, ushort usage, IntPtr ptr, uint len)
    {
        uint v;
        return HidP_GetUsageValue(0, page, link, usage, out v, pp, ptr, len) >= 0 ? (int)v : -1;
    }
    void ReadFrame(IntPtr ptr, uint len)
    {
        if (paused || xmax <= 0 || ymax <= 0 || Marshal.ReadByte(ptr) != reportId)
            return;
        int count = Value(13, 0, 84, ptr, len);
        if (count < 0 || count > links.Count)
        {
            gesture.state = 3;
            return;
        }
        int n = 0, x = 0, y = 0, gap = 0;
        for (int i = 0; i < count; i++)
        {
            ushort link = links[i];
            uint size = (uint)usages.Length;
            if (HidP_GetUsages(0, 13, link, usages, ref size, pp, ptr, len) < 0)
            {
                gesture.state = 3;
                return;
            }
            bool tip = false, conf = false;
            for (int j = 0; j < size; j++)
            {
                tip |= usages[j] == 66;
                conf |= usages[j] == 71;
            }
            if (!tip)
                continue;
            if (!conf)
            {
                gesture.state = 3;
                return;
            }
            int a = Value(1, link, 48, ptr, len), b = Value(1, link, 49, ptr, len);
            if (a < 0 || b < 0)
            {
                gesture.state = 3;
                return;
            }
            a = a * 10000 / xmax;
            b = b * 10000 / xmax;
            if (n == 1)
                gap = (int)Math.Sqrt((a - x) * (a - x) + (b - y) * (b - y));
            x += a;
            y += b;
            n++;
        }
        var win = GetForegroundWindow();
        foreach (int key in keys)
        {
            if (GetAsyncKeyState(key) >= 0) continue;
            gesture.state = n == 0 ? 0 : 3;
            return;
        }
        int d = gesture.Step(n, x / 2, y / 2, gap, Environment.TickCount, win);
        if (d != 0 && Allowed(win))
        {
            int cmd = d > 0 ? 1 : 2;
            PostMessageW(win, 0x319, win, new IntPtr((0x8000 | cmd) << 16));
        }
    }
    static int[] keys = { 1, 2, 16, 17, 18, 91, 92 };
    IntPtr buf = Marshal.AllocHGlobal(65536);
    protected override void WndProc(ref Message m)
    {
        try
        {
            if (m.Msg == 0xfe && m.LParam == device && m.WParam.ToInt32() == 2)
            {
                device = IntPtr.Zero;
                gesture.state = 0;
            }
            if (m.Msg == 0xff && !paused)
            {
                uint len = 65536;
                uint bytes = GetRawInputData(m.LParam, 0x10000003, buf, ref len, 24);
                if (bytes >= 32 && bytes <= 65536 && Marshal.ReadInt32(buf) == 2)
                {
                    var h = Marshal.ReadIntPtr(buf, 8);
                    if (device == IntPtr.Zero)
                        Scan();
                    if (device == h && pp != IntPtr.Zero)
                    {
                        int size = Marshal.ReadInt32(buf, 24), cnt = Marshal.ReadInt32(buf, 28);
                        if (size > 0 && cnt > 0 && 32L + (long)size * cnt <= bytes)
                        for (int j = 0; j < cnt; j++)
                            ReadFrame(buf + 32 + j * size, (uint)size);
                    }
                }
            }
        }
        catch { gesture.state = 3; }
        finally { base.WndProc(ref m); }
    }

    System.Threading.Mutex gate;
    bool registered;
    public bool Ready => registered && device != IntPtr.Zero && links.Count >= 2;
    public bool Enabled => registered && !paused;
    public void Toggle()
    {
        paused = !paused;
        gesture.state = 0;
    }
    public void Start()
    {
        if (registered)
        {
            Scan();
            return;
        }
        gate?.Dispose();
        gate = new System.Threading.Mutex(false, @"Local\FarinaBookSwipe", out bool first);
        if (!first)
        {
            gate.Dispose();
            gate = null;
            return;
        }
        if (Handle == IntPtr.Zero)
            CreateHandle(new CreateParams() { Caption = "FarinaBook.Trackpad", Parent = new IntPtr(-3) });
        Scan();
        registered = RegisterRawInputDevices(new[] { new Reg { page = 13, usage = 5, flags = 0x2100, target = Handle } }, 1, (uint)Marshal.SizeOf<Reg>());
        if (registered && Ready)
            SetWindowTextW(Handle, "FarinaBook.Trackpad.Ready");
    }
    [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)] static extern bool SetWindowTextW(IntPtr hwnd, string text);
    public void Dispose()
    {
        if (registered)
            RegisterRawInputDevices(new[] { new Reg { page = 13, usage = 5, flags = 1 } }, 1, (uint)Marshal.SizeOf<Reg>());
        registered = false;
        if (Handle != IntPtr.Zero)
            DestroyHandle();
        if (buf != IntPtr.Zero)
            Marshal.FreeHGlobal(buf);
        if (pp != IntPtr.Zero)
            Marshal.FreeHGlobal(pp);
        buf = pp = device = IntPtr.Zero;
        gate?.Dispose();
        gate = null;
    }
    static int Test(int dx, int dy, int zoom, int n, int wait, bool switchWindow)
    {
        var g = new Gesture();
        var h = new IntPtr(1);
        g.Step(2, 4500, 2000, 1100, 0, h);
        for (int t = 50; t < wait; t += 50)
            g.Step(2, 4500, 2000, 1100, t, h);
        g.Step(n, 4500 + dx, 2000 + dy, 1100 + zoom, wait, h);
        return g.Step(0, 0, 0, 0, wait + 10, switchWindow ? IntPtr.Zero : h);
    }
    static bool CancelledAfterArm()
    {
        foreach (bool changeWindow in new[]{ true, false })
        {
            var g = new Gesture();
            var app = new IntPtr(1);
            g.Step(2, 3000, 2000, 1100, 0, app);
            g.Step(2, 5900, 2000, 1100, 100, app);
            if (changeWindow) g.Step(1, 0, 0, 0, 120, new IntPtr(2));
            else g.Step(2, 4400, 2000, 1100, 120, app);
            if (g.Step(0, 0, 0, 0, 150, app) != 0) return false;
        }
        return true;
    }
    public static bool Tests() => CancelledAfterArm() && Test(3000, 0, 0, 2, 200, false) == 1 && Test(-3000, 0, 0, 2, 200, false) == -1 && Test(1000, 0, 0, 2, 200, false) == 0 && Test(3100, 1600, 0, 2, 200, false) == 0 && Test(3000, 0, 1500, 2, 200, false) == 0 && Test(3000, 0, 0, 3, 200, false) == 0 && Test(3000, 0, 0, 2, 900, false) == 0 && Test(3000, 0, 0, 2, 200, true) == 0;
}

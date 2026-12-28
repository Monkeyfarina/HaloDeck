using System.Runtime.InteropServices;
using System.Collections.Concurrent;
using WindowsTouchBar.Device;
using WindowsTouchBar.Events;
#if HARDWARE
using HidSharp;
#endif

// The T2 panel has separate interfaces for pixels, touch and backlighting.
sealed class PanelSession : NativeWindow, IDisposable
{
    static readonly Guid Lid = new("BA3E0F4D-B817-4094-A2D1-D56379E6A0F3");
    static readonly Guid Display = new("6FE69556-704A-47A0-8F24-C28D936FDA47");
    [DllImport("user32.dll")] static extern IntPtr RegisterPowerSettingNotification(IntPtr window, in Guid setting, uint flags);
    [DllImport("user32.dll")] static extern bool UnregisterPowerSettingNotification(IntPtr registration);
    readonly IntPtr lidHook, displayHook;
    readonly ConcurrentQueue<TouchEventArgs> queue;
    UsbIpTouchBarTransport? current;
    bool closed, sleeping, dark, consume, resetInput;
    int failed, generation, attempts;
    long reconnectAt, lastFrame, wakeUntil, checkAt;
    bool wakeOnConnect = true;
    static long Now => Environment.TickCount64;
    public int Width
    {
        get; private set;
    }
    public int Height
    {
        get; private set;
    }

    static void Note(string message)
    {
        try
        {
            const string name = "panel.log";
            if (File.Exists(name) && new FileInfo(name).Length > 128000)
                File.Move(name, "panel.previous.log", true);
            File.AppendAllText(name, DateTime.Now.ToString("s") + " " + message + Environment.NewLine);
        }
        catch { }
    }

    public PanelSession(ConcurrentQueue<TouchEventArgs> input)
    {
        queue = input;
        CreateHandle(new CreateParams { Caption = "Touch Bar power notifications" });
        lidHook = RegisterPowerSettingNotification(Handle, in Lid, 0);
        displayHook = RegisterPowerSettingNotification(Handle, in Display, 0);
        Note($"notifications lid={lidHook != 0} display={displayHook != 0}");
        try
        {
            Connect();
        }
        catch { Dispose(); throw; }
    }

    void Connect()
    {
        var link = UsbIpTouchBarTransport.Open();
        if (Width != 0 && (link.Width != Width || link.Height != Height))
        {
            link.Dispose();
            throw new IOException("Panel dimensions changed");
        }
        Width = link.Width;
        Height = link.Height;
        current = link;
        int token = Interlocked.Increment(ref generation);
        Volatile.Write(ref failed, 0);
        link.Event += touch => { if (Volatile.Read(ref generation) == token) queue.Enqueue(touch); };
        link.Failed += error => { if (Volatile.Read(ref generation) == token) Interlocked.Exchange(ref failed, 1); };
        lastFrame = Now;
        attempts = 0;
        reconnectAt = 0;
        Note("connected " + Width + " x " + Height);
    }

    void Drop()
    {
        Interlocked.Increment(ref generation);
        var link = current;
        current = null;
        try
        {
            link?.Dispose();
        }
        catch (Exception e) { Note(e.GetType().Name); }
        queue.Clear();
        consume = false;
        wakeUntil = 0;
    }

    void Resume(string reason)
    {
        Note(reason);
        resetInput = true;
        sleeping = false;
        dark = false;
        reconnectAt = Now + 850;
        wakeOnConnect = true;
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x218)
        {
            int kind = (int)m.WParam;
            if (kind == 4)
            {
                sleeping = true;
                Note("suspend");
            }
            if (kind == 7 || kind == 18)
                Resume("resume");
            if (kind == 0x8013 && m.LParam != 0 && Marshal.ReadInt32(m.LParam, 16) == 4)
            {
                var id = Marshal.PtrToStructure<Guid>(m.LParam);
                int value = Marshal.ReadInt32(m.LParam, 20);
                if (id == Lid)
                {
                    bool before = closed;
                    closed = value == 0;
                    if (closed)
                        Note("lid closed");
                    else if (before)
                        Resume("lid open");
                }
                if (id == Display)
                {
                    bool before = dark;
                    dark = value == 0;
                    if (before != dark) resetInput = true;
                    if (dark)
                    {
                        wakeUntil = 0;
                        Note("display off");
                    }
                    else if (before && !closed)
                    {
                        if (sleeping)
                            Resume("display resume");
                        wakeOnConnect = true;
                        Note("display on");
                    }
                }
            }
        }
        base.WndProc(ref m);
    }

    public bool Ready(PanelLink? link = null)
    {
        Application.DoEvents();
        if (link?.TakeReconnect() == true)
        {
            // A retry also interrupts an outstanding USB backoff without faking a power event.
            reconnectAt = Math.Max(1, Now);
            wakeOnConnect = !dark;
        }
        if (link == null && File.Exists("reconnect.flag"))
        {
            try
            {
                File.Delete("reconnect.flag");
                Resume("requested reconnect");
            }
            catch (IOException) { }
        }
        if (closed || sleeping || dark)
        {
            wakeUntil = 0;
            queue.Clear();
            Thread.Sleep(160);
            return false;
        }
        if (resetInput)
        {
            resetInput = consume = false;
            queue.Clear();
            return false;
        }
        if (current != null && (Volatile.Read(ref failed) != 0 || Now - lastFrame > 10000 || reconnectAt != 0))
        {
            Drop();
            if (reconnectAt == 0)
            {
                Note("transport reset");
                reconnectAt = Now + 1000;
                wakeOnConnect = !dark;
            }
            // Even an immediate reconnect must invalidate the previous gesture.
            return false;
        }
        if (current == null)
        {
            if (Now < reconnectAt)
            {
                Thread.Sleep(80);
                return false;
            }
            try
            {
                Connect();
            }
            catch (Exception e)
            {
                Note("retry " + e.GetType().Name);
                reconnectAt = Now + Math.Min(15000, 1000L << Math.Min(++attempts, 4));
                return false;
            }
        }
        if (!dark && wakeOnConnect)
        {
            wakeOnConnect = false;
            wakeUntil = Now + 8000;
            checkAt = Now + 500;
            Wake(true);
        }
        if (!dark && Now < wakeUntil && Now >= checkAt)
        {
            checkAt = Now + 800;
            Wake(false);
        }
        return true;
    }

    public bool WakeOnly(TouchEventType type)
    {
        if (type == TouchEventType.TouchDown)
        {
            consume = Wake(true);
            checkAt = Now + 400;
            wakeUntil = Now + 20000;
        }
        bool ignore = consume;
        if (type == TouchEventType.TouchUp)
            consume = false;
        return ignore;
    }

#if HARDWARE
    long lastWarning=-60000;
#endif
    public void WakeForFn() { if (!closed && !sleeping && !dark) Wake(true); }
    bool Wake(bool renew)
    {
#if HARDWARE
        try{
            var devices=DeviceList.Local.GetHidDevices(0x05ac,0x8102).Where(d=>{
                if(d.GetMaxFeatureReportLength()!=116)return false;
                var r=d.GetReportDescriptor().DeviceItems
                    .Where(c=>c.Usages.ContainsValue(0xff120001))
                    .SelectMany(c=>c.FeatureReports).FirstOrDefault(f=>f.ReportID==1 && f.Length==116);
                if(r==null)return false;
                var fields=r.DataItems.ToArray();
                return fields.Length>=2 && fields.Take(2).All(f=>f.ElementBits==8&&f.ElementCount==1)
                    &&fields[0].Usages.ContainsValue(0xff120020)&&fields[1].Usages.ContainsValue(0xff120021)
                    &&fields[1].LogicalMinimum<=1 && fields[1].LogicalMaximum>=4;
            }).Single();
            using var io=devices.Open();
            io.ReadTimeout=io.WriteTimeout=750;
            byte[] data=new byte[116];data[0]=1;
            io.GetFeature(data);
            if(data[0]!=1||data[2]<1||data[2]>4)throw new IOException("Unexpected backlight mode");
            int mode=data[2];
            if(mode!=1||renew){
                data[1]=1;data[2]=1;
                io.SetFeature(data);
                io.GetFeature(data);
                if(renew||mode==4)Note($"backlight {mode} -> {data[2]}");
            }
            return mode==4;
        }catch(Exception e){
            if(Now-lastWarning>30000){Note("backlight unavailable: "+e.GetType().Name);lastWarning=Now;}
        }
#endif
        return false;
    }

    public bool SubmitRgbaFrame(IntPtr ptr, int count)
    {
        try
        {
            current!.SubmitRgbaFrame(ptr, count);
            lastFrame = Now;
            return true;
        }
        catch (Exception e) { Note("frame " + e.GetType().Name); Interlocked.Exchange(ref failed, 1); return false; }
    }
    public void Dispose()
    {
        Drop();
        if (lidHook != 0)
            UnregisterPowerSettingNotification(lidHook);
        if (displayHook != 0)
            UnregisterPowerSettingNotification(displayHook);
        if (Handle != 0)
            DestroyHandle();
    }
}

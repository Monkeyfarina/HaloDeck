using System.Management;

sealed class DisplayLight
{
    readonly object gate = new();
    int? pending;
    bool running;
    public volatile int Level = -1;
    public volatile bool Error;
    public void Set(int value) => Schedule(Math.Clamp(value, 0, 100));
    public void Refresh() => Schedule(null);
    public void Step(int delta)
    {
        if (Level >= 0) Set(Level + delta);
        else Refresh();
    }
    void Schedule(int? value)
    {
        lock (gate)
        {
            if (value.HasValue)
            {
                Level = value.Value;
                pending = value;
            }
            if (running) return;
            running = true;
            _ = Task.Run(Process);
        }
    }
    async Task Process()
    {
        while (true)
        {
            int? request;
            lock (gate) { request = pending; pending = null; }
            int result = -1;
            try { result = Apply(request); }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex.Message); }
            lock (gate)
            {
                if (!pending.HasValue)
                {
                    Level = result;
                    Error = result < 0;
                    running = false;
                    return;
                }
            }
            await Task.Delay(55);
        }
    }
    static ManagementObject Active(string name)
    {
        using var search = new ManagementObjectSearcher(@"root\WMI", "SELECT * FROM " + name + " WHERE Active = TRUE");
        using var items = search.Get();
        return items.Cast<ManagementObject>().Single();
    }
    public static int Apply(int? target)
    {
        using var panel = Active("WmiMonitorBrightness");
        if (!target.HasValue) return Convert.ToInt32(panel["CurrentBrightness"]);
        using var control = Active("WmiMonitorBrightnessMethods");
        if (!string.Equals(panel["InstanceName"] as string, control["InstanceName"] as string, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Display mismatch");
        var levels = (byte[])panel["Level"];
        var value = levels.MinBy(v => Math.Abs(v - Math.Clamp(target.Value, 0, 100)));
        var rc = control.InvokeMethod("WmiSetBrightness", new object[] { 0u, value });
        if (Convert.ToUInt32(rc) != 0) throw new IOException("Unable to set display brightness");
        return value;
    }
    public static int HomeSlot(int x, int w)
    {
        int baseSlot = x * 12 / w;
        if (baseSlot < 8) return baseSlot;
        int cell = (int)((long)x * 15 / w) - 10;
        return cell == 0 ? 12 : cell + 7;
    }
    public static void DrawSun(Graphics g, Pen p)
    {
        g.DrawEllipse(p,-8,-8,16,16);
        for (int i=0;i<8;i++){
            float a = i * MathF.PI / 4;
            float x = MathF.Cos(a), y = MathF.Sin(a);
            g.DrawLine(p,13*x,13*y,18*x,18*y);
        }
    }
}

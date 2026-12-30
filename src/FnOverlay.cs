using System.Runtime.InteropServices;

// The Apple bridge exposes one bit. Never intercept keys or change modifier state.
sealed class FnOverlay
{
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr OpenEventW(uint access, bool inherit, string name);
    [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(IntPtr handle, uint timeout);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
    int prior = -1;
    long began, retry;
    public bool Active => prior >= 0;
    public bool Read(long now)
    {
        if (now < retry) return false;
        var h = OpenEventW(0x100000, false, @"Local\HaloDeckAppleFnHeldV1");
        if (h == IntPtr.Zero) { retry = now + 1500; return false; }
        try { return WaitForSingleObject(h, 0) == 0; }
        finally { CloseHandle(h); }
    }

    public bool Change(bool pressed, long now, ref int page, ref long deadline)
    {
        if (pressed == Active) return false;
        if (pressed) { prior = page; began = now; page = 3; }
        else
        {
            page = prior;
            prior = -1;
            if (page is 4 or 8 or 9) deadline += now - began;
        }
        return true;
    }
    public static void Check()
    {
        for (int i = 0; i <= DeskTools.Library; i++)
        {
            var fn = new FnOverlay();
            int p = i;
            long deadline = 100;
            if (!fn.Change(true, 10, ref p, ref deadline) || p != 3 ||
                fn.Change(true, 20, ref p, ref deadline) ||
                !fn.Change(false, 40, ref p, ref deadline) || p != i ||
                deadline != (i is 4 or 8 or 9 ? 130 : 100))
                throw new Exception("Fn overlay");
        }
    }
}

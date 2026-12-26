using System.Runtime.InteropServices;
using System.Diagnostics;
using NAudio.CoreAudioApi;
sealed class Privacy
{
    static readonly string CameraId = FindCamera();
    static string FindCamera()
    {
        try
        {
            const string parent = @"SYSTEM\CurrentControlSet\Enum\USB\VID_05AC&PID_8514&MI_00";
            using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(parent);
            var devices = key?.GetSubKeyNames().Where(x => System.Text.RegularExpressions.Regex.IsMatch(x, "^[0-9A-Za-z&_-]+$")).Select(x => @"USB\VID_05AC&PID_8514&MI_00\" + x).Where(id => CM_Locate_DevNodeW(out _, id, 0) == 0).ToArray();
            if (devices?.Length == 1)
                return devices[0];
        }
        catch { }
        return "";
    }
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern uint CM_Locate_DevNodeW(out uint node, string id, uint flags);
    [DllImport("cfgmgr32.dll")] static extern uint CM_Get_DevNode_Status(out uint status, out uint problem, uint node, uint flags);
    public volatile int Cam = -1, Mic = -1;
    public int Busy;
    static int Camera()
    {
        if (CameraId.Length == 0 || CM_Locate_DevNodeW(out uint node, CameraId, 0) != 0 || CM_Get_DevNode_Status(out uint s, out uint problem, node, 0) != 0)
            return -1;
        return problem == 22 ? 0 : problem == 0 && (s & 8) != 0 ? 1 : -1;
    }
    public void Read(bool toggle = false)
    {
        if (Busy == 0)
            Cam = Camera();
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            using var mic = enumerator.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Multimedia);
            var v = mic.AudioEndpointVolume;
            if (toggle)
                v.Mute = !v.Mute;
            Mic = v.Mute ? 0 : 1;
        }
        catch { Mic = -1; }
    }
    public void ToggleCamera()
    {
        if (Interlocked.Exchange(ref Busy, 1) != 0)
            return;
        Task.Run(() =>
        {
            try
            {
                int state = Camera();
                if (state < 0 || state != Cam)
                    return;
                var info = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "pnputil.exe"))
                {
                    UseShellExecute = true,
                    Verb = "runas",
                    WindowStyle = ProcessWindowStyle.Hidden,
                    Arguments = (state == 1 ? "/disable-device " : "/enable-device ") + ((char)34) + CameraId + ((char)34)
                };
                using var p = Process.Start(info);
                p?.WaitForExit(30000);
            }
            catch (Exception e) { Debug.WriteLine(e); }
            finally { Cam = Camera(); Interlocked.Exchange(ref Busy, 0); }
        });
    }
}

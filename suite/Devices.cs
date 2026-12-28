global using System;
global using System.IO;
global using System.Linq;
global using System.Threading;
global using System.Threading.Tasks;
global using System.Collections.Generic;
global using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;
using Windows.Devices.Radios;
using System.Windows;
using System.Management;
using System.Diagnostics;
using System.Windows.Input;
using KB = WindowsTouchBar.Interop.KeyboardBacklightAPI;

public static class PadPrefs
{
    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", SetLastError = true)]
    static extern bool Info(uint op, uint size, [In, Out] uint[] data, uint flags);
    public static uint[] Read()
    {
        var a = new uint[11];
        a[0] = 1;
        if (!Info(174, 44, a, 0))
            throw new System.ComponentModel.Win32Exception();
        return a;
    }
    public static void Set(uint[] a)
    {
        if (!Info(175, 44, a, 3))
            throw new System.ComponentModel.Win32Exception();
    }
}
partial class FarinaBook
{
    int volume = -1, micro = -1, keyboard = -1, brightness = -1;
    bool mute, micMute, dragging;
    bool writing => adjustments.Running;
    readonly Adjustments adjustments = new();
    string speaker = "", micName = "";
    uint[] pad;
    Radio wlan, bluetooth;
    Privacy privacy = new Privacy();
    static void Endpoint(bool mic, Action<MMDevice> doIt)
    {
        using var manager = new MMDeviceEnumerator();
        using var device = manager.GetDefaultAudioEndpoint(mic ? DataFlow.Capture : DataFlow.Render, Role.Multimedia);
        doIt(device);
    }
    void GetSound()
    {
        try
        {
            Endpoint(false, d => { speaker = d.FriendlyName; volume = (int)Math.Round(d.AudioEndpointVolume.MasterVolumeLevelScalar * 100); mute = d.AudioEndpointVolume.Mute; });
        }
        catch { volume = -1; }
        try
        {
            Endpoint(true, d => { micName = d.FriendlyName; micro = (int)Math.Round(d.AudioEndpointVolume.MasterVolumeLevelScalar * 100); micMute = d.AudioEndpointVolume.Mute; });
        }
        catch { micro = -1; }
    }
    void Sound(bool mic, int value)
    {
        Endpoint(mic, d => { var a = d.AudioEndpointVolume; if (value < 0) a.Mute = !a.Mute; else a.MasterVolumeLevelScalar = value / 100f; });
        GetSound();
        if (!dragging)
            Draw();
    }
    void ChangePad(Action<uint[]> update)
    {
        var a = PadPrefs.Read();
        update(a);
        PadPrefs.Set(a);
        pad = PadPrefs.Read();
        speed = (int)pad[6];
        if (!dragging)
            Draw();
    }
    void PadToggle(string label, uint mask, bool inverted = false)
    {
        bool on = ((pad[4] & mask) != 0) ^ inverted;
        Toggle(label, on, () => ChangePad(a => a[4] ^= mask));
    }
    // The WPF dispatcher owns the queue. Coalesce each slider independently.
    internal sealed class Adjustments
    {
        int? display, keyboard;
        public bool Running { get; private set; }

        public async Task Set(bool keys, int value, Func<bool, int, Task> apply, Action<Exception> error)
        {
            if (keys) keyboard = value;
            else display = value;
            if (Running) return;
            Running = true;
            try
            {
                while (keyboard.HasValue || display.HasValue)
                {
                    bool isKeyboard = keyboard.HasValue;
                    int target = (keyboard ?? display).Value;
                    if (isKeyboard) keyboard = null;
                    else display = null;
                    try { await apply(isKeyboard, target); }
                    catch (Exception ex) { error(ex); }
                }
            }
            finally { Running = false; }
        }
    }

    void SetBrightness(int n) => ChangeLight(false, n);
    void SetKeyboard(int n) => ChangeLight(true, n);
    int lightRevision;
    async void ChangeLight(bool keys, int value)
    {
        lightRevision++;
        await adjustments.Set(keys, value, async (isKeyboard, target) =>
        {
            if (isKeyboard)
                keyboard = await Task.Run(() => KB.Adjust(target - KB.GetCurrentBrightness()));
            else
            {
                brightness = await Task.Run(() => DisplayLight.Apply(target));
                level = brightness + "%";
                await Task.Delay(45);
            }
        }, ex => MessageBox.Show(ex.Message, Brand));
        if (!writing && !dragging) Draw();
    }
    async Task Radios()
    {
        try
        {
            var radios = await Radio.GetRadiosAsync();
            wlan = radios.FirstOrDefault(r => r.Kind == RadioKind.WiFi);
            bluetooth = radios.FirstOrDefault(r => r.Kind == RadioKind.Bluetooth);
        }
        catch { }
    }
    async void SwitchRadio(Radio r)
    {
        try
        {
            bool off = r.State == RadioState.On;
            if (off && MessageBox.Show(T("Disattivare ", "Turn off ") + r.Kind + T("? I dispositivi collegati perderanno la connessione.", "? Connected devices will disconnect."), Brand, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
                return;
            if (await Radio.RequestAccessAsync() != RadioAccessStatus.Allowed || await r.SetStateAsync(off ? RadioState.Off : RadioState.On) != RadioAccessStatus.Allowed)
                throw new Exception(T("Windows non ha consentito la modifica.", "Windows denied this change."));
            await Task.Delay(600);
            await Radios();
            Refresh(false);
            Draw();
        }
        catch (Exception e) { MessageBox.Show(e.Message, Brand); }
    }
    void RadioRow(string name, Radio r)
    {
        if (r == null || r.State == RadioState.Disabled || r.State == RadioState.Unknown)
            Row(name, NA());
        else
            Toggle(name, r.State == RadioState.On, () => SwitchRadio(r));
    }
    string NA()
    {
        return T("Non disponibile", "Unavailable");
    }
    async void Camera()
    {
        if (privacy.Busy != 0)
            return;
        if (MessageBox.Show(T("Cambiare lo stato della fotocamera integrata per tutte le app? Windows chiederà conferma.", "Change the built-in camera for all apps? Windows will ask for confirmation."), Brand, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
            return;
        int old = privacy.Cam;
        privacy.ToggleCamera();
        while (privacy.Busy != 0)
            await Task.Delay(250);
        if (old == privacy.Cam)
            MessageBox.Show(T("Stato della fotocamera invariato.", "Camera status unchanged."), Brand);
        Draw();
    }
    int mixPage;
    void Mix()
    {
        int used = 0, seen = 0;
        try
        {
            Endpoint(false, d =>
            {
                var sessions = d.AudioSessionManager.Sessions;
                for (int i = 0; i < sessions.Count; i++)
                {
                    using var session = sessions[i];
                    uint id = session.GetProcessID;
                    if (id == 0 || session.State != NAudio.CoreAudioApi.Interfaces.AudioSessionState.AudioSessionStateActive)
                        continue;
                    string key = session.GetSessionInstanceIdentifier;
                    string name;
                    try
                    {
                        using var p = Process.GetProcessById((int)id);
                        name = p.ProcessName;
                    }
                    catch { continue; }
                    if (seen++ / 4 != mixPage)
                        continue;
                    double v = session.SimpleAudioVolume.Volume;
                    Range(name, (int)Math.Round(v * 100), 0, 100, n => SetApp(key, n), true);
                    used++;
                }
            });
        }
        catch { }
        if (mixPage > 0 && used == 0) { mixPage = 0; Mix(); return; }
        if (seen > 4 || mixPage > 0)
            Row(T("Pagina ", "Page ") + (mixPage + 1), T("Pagina successiva", "Next page"), () => { mixPage = (mixPage + 1) % Math.Max(1, (seen + 3) / 4); Draw(); });
        if (used == 0)
            Row(T("Mixer applicazioni", "App mixer"), T("Nessuna riproduzione attiva", "No active playback"));
    }
    void SetApp(string key, int value)
    {
        Endpoint(false, d =>
        {
            var list = d.AudioSessionManager.Sessions;
            for (int i = 0; i < list.Count; i++)
            {
                using var s = list[i];
                if (s.GetSessionInstanceIdentifier == key)
                {
                    s.SimpleAudioVolume.Volume = value / 100f;
                    return;
                }
            }
        });
    }
    [DllImport("powrprof.dll")] static extern uint PowerGetActiveScheme(IntPtr root, out IntPtr ptr);
    [DllImport("kernel32.dll")] static extern IntPtr LocalFree(IntPtr p);
    [DllImport("powrprof.dll")] static extern uint PowerReadACValueIndex(IntPtr root, ref Guid scheme, ref Guid group, ref Guid setting, out uint value);
    [DllImport("powrprof.dll")] static extern uint PowerReadDCValueIndex(IntPtr root, ref Guid scheme, ref Guid group, ref Guid setting, out uint value);
    static Guid ActivePlan()
    {
        IntPtr p;
        if (PowerGetActiveScheme(IntPtr.Zero, out p) != 0)
            throw new Exception("Power plan unavailable");
        try
        {
            return Marshal.PtrToStructure<Guid>(p);
        }
        finally { LocalFree(p); }
    }
    void TimeoutRow(bool ac, bool sleep)
    {
        var id = ActivePlan();
        Guid group = sleep ? new Guid("238c9fa8-0aad-41ed-83f4-97be242c8f20") : new Guid("7516b95f-f776-4464-8c53-06167f40cc99");
        Guid setting = sleep ? new Guid("29f6c1db-86da-48c5-9fdb-f2b67b1f44da") : new Guid("3c0bc021-c8a8-4e07-a973-6b14cbcb2b7e");
        uint seconds;
        uint rc = ac ? PowerReadACValueIndex(IntPtr.Zero, ref id, ref group, ref setting, out seconds) : PowerReadDCValueIndex(IntPtr.Zero, ref id, ref group, ref setting, out seconds);
        string label = (sleep ? T("Sospensione", "Sleep") : T("Schermo", "Display off")) + "  ·  " + (ac ? T("corrente", "plugged in") : T("batteria", "battery"));
        if (rc != 0)
        {
            Row(label, NA());
            return;
        }
        string[] opts = { T("Mai", "Never"), "2 min", "5 min", "10 min", "15 min", "30 min", "1 h", "2 h", "3 h" };
        int[] mins = { 0, 2, 5, 10, 15, 30, 60, 120, 180 };
        int index = Array.FindIndex(mins, m => m * 60 == seconds);
        if (index < 0)
        {
            index = opts.Length;
            opts = opts.Append((seconds / 60.0).ToString("0.#") + " min").ToArray();
        }
        Choices(label, opts, index, k =>
        {
            if (k >= mins.Length || ActivePlan() != id)
                return;
            using var p = Process.Start(new ProcessStartInfo(System.IO.Path.Combine(Environment.SystemDirectory, "powercfg.exe"), "/change " + (sleep ? "standby" : "monitor") + "-timeout-" + (ac ? "ac " : "dc ") + mins[k]) { UseShellExecute = false, CreateNoWindow = true });
            if (!p.WaitForExit(3500) || p.ExitCode != 0)
                throw new Exception(T("Modifica non riuscita", "Change failed"));
            Draw();
        });
    }
}

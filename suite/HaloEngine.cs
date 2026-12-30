using System;
using System.IO;
using System.Threading;
using System.Diagnostics;

internal static class HaloEngine
{
    internal static string Root => AppContext.BaseDirectory;
    internal static string HardwareExe => Path.Combine(Root, "Hardware", "FarinaBook.exe");
    internal static bool Prepared => HardwareSetup.Installed(Path.Combine(Root, "Hardware"));
#if HARDWARE
    internal static bool Physical => true;
#else
    internal static bool Physical => false;
#endif
    static readonly CancellationTokenSource stop = new();
    static Thread worker;
    static CancellationTokenSource desktop;
    static bool browserPreview;
    internal static bool DesktopOpen => !Physical && worker?.IsAlive == true;
    internal static bool DesktopFailed { get; private set; }
    static readonly PanelLink link = new();
    internal static string Status => link.Status;
    internal static void Edit() => link.Edit();
    internal static void Reconnect() => link.Reconnect();
    internal static void Start(bool preview)
    {
        browserPreview = preview;
        var data = File.Exists(Path.Combine(Root, "portable.flag"))
            ? Path.Combine(Root, "Data")
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HaloDeck", "Data");
        Directory.CreateDirectory(data);
        Directory.SetCurrentDirectory(data);
        Features.Load();
        MusicServices.LoadOptions();
        SpotifyPresets.Start(stop.Token);
        _=System.Threading.Tasks.Task.Run(()=>MusicServices.Shared.Watch(stop.Token));
        if (!Physical)
            return;
        worker = new Thread(() =>
        {
            int failures = 0;
            while (!stop.IsCancellationRequested)
            {
                try
                {
                    using var attempt = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
                    try
                    {
                        if (HaloDeck.Run(preview ? ["--browser-preview"] : [], attempt.Token, link) == 0)
                            return;
                    }
                    finally { link.Offline(); attempt.Cancel(); }
                }
                catch (Exception e) { Debug.WriteLine(e); }
                if (!link.WaitForRetry(stop.Token, failures++ < 12 ? 5000 : 30000))
                    return;
            }
        })
        {
            IsBackground = true,
            Name = "HaloDeck"
        };
        worker.SetApartmentState(ApartmentState.STA);
        worker.Start();
    }
    // Called on the suite UI thread. The renderer owns its WinForms window
    // and shares the meeting state and favorites with the Win+A panel.
    internal static void OpenDesktop(string screen, bool wide, bool smoke = false)
    {
        if (!Features.On(Mod.Simulator) || Physical || DesktopOpen || stop.IsCancellationRequested) return;
        desktop?.Dispose();
        desktop = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
        DesktopFailed = false;
        var args = new System.Collections.Generic.List<string> { "--desktop" };
        if(!string.IsNullOrEmpty(screen))args.AddRange(["--display",screen]);
        if (wide) args.Add("--wide");
        if (smoke) args.Add("--smoke-desktop");
        if (browserPreview) args.Add("--browser-preview");
        var source = desktop;
        worker = new Thread(() =>
        {
            try
            {
                DesktopFailed = HaloDeck.Run(args.ToArray(), source.Token, link) != 0;
            }
            catch (Exception ex) { Debug.WriteLine(ex); DesktopFailed = true; }
            finally { link.Offline(); link.TakeEdit(); source.Cancel(); }
        }) { IsBackground = true, Name = "HaloDeck Desktop" };
        worker.SetApartmentState(ApartmentState.STA);
        worker.Start();
    }

    internal static void CloseDesktop() => desktop?.Cancel();

    // Run in a separate process, without the suite's normal startup or user data.
    internal static bool TestDesktop()
    {
        var screen = System.Windows.Forms.Screen.PrimaryScreen;
        if (Physical || screen == null) return false;
        foreach (bool wide in new[] { false, true })
        {
            OpenDesktop(screen.DeviceName, wide, smoke: true);
            string expected = wide ? "Desktop 2170x60 " : "Desktop 2008x60 ";
            bool started = SpinWait.SpinUntil(() => Status.StartsWith(expected, StringComparison.Ordinal), 5000);
            CloseDesktop();
            if (!worker.Join(4000) || DesktopOpen || DesktopFailed || !started || Status != "") return false;
        }
        return true;
    }

    internal static void Stop()
    {
        stop.Cancel();
        worker?.Join(2500);
        if (worker?.IsAlive != true) desktop?.Dispose();
    }
}

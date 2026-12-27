using System;
using System.IO;
using System.Threading;
using System.Diagnostics;

internal static class HaloEngine
{
    internal static string Root => AppContext.BaseDirectory;
    internal static string HardwareExe => Path.Combine(Root, "Hardware", "FarinaBook.exe");
    internal static bool Prepared => File.Exists(HardwareExe) && File.Exists(Path.Combine(Root, "Hardware", "ready.txt"));
#if HARDWARE
    internal static bool Physical => true;
#else
    internal static bool Physical => false;
#endif
    static readonly CancellationTokenSource stop = new();
    static Thread worker;
    internal static string Status
    {
        get
        {
            if (!Physical)
                return "";
            try
            {
                if (DateTime.UtcNow - File.GetLastWriteTimeUtc("status.txt") > TimeSpan.FromSeconds(15))
                    return "";
                var line = File.ReadAllText("status.txt");
                var index = line.IndexOf("Live ", StringComparison.Ordinal);
                return index < 0 ? "" : line.Substring(index);
            }
            catch (IOException) { return ""; }
        }
    }
    internal static void Edit() => File.WriteAllText("open-favorites.flag", "");
    internal static void Reconnect() => File.WriteAllText("reconnect.flag", "");
    internal static void Start()
    {
        var data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HaloDeck", "Data");
        Directory.CreateDirectory(data);
        Directory.SetCurrentDirectory(data);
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
                        if (HaloDeck.Run(Array.Empty<string>(), attempt.Token) == 0)
                            return;
                    }
                    finally { attempt.Cancel(); }
                }
                catch (Exception e) { Debug.WriteLine(e); }
                if (stop.Token.WaitHandle.WaitOne(failures++ < 12 ? 5000 : 30000))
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
    internal static void Stop()
    {
        stop.Cancel();
        worker?.Join(2500);
    }
}

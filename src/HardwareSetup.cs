using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;

static class HardwareSetup
{
    const string Guide = "https://github.com/Monkeyfarina/Farinabook-hub/blob/main/docs/HARDWARE.md";
    const string Upstream = "https://raw.githubusercontent.com/LOVEgithub12/touchbar/24a0037d7a8c1cdbfd352f9f02efc8806a393df3/WindowsTouchBar-master/WindowsTouchBar/";
    const string Sdk = "https://builds.dotnet.microsoft.com/dotnet/Sdk/10.0.405/dotnet-sdk-10.0.405-win-x64.zip";
    const string Digest = "0F6F74B00A3A610520F722AE54EF00FDD5039DF797EAE23F42ED705A0D7D156759CA4AEDBF888F5039D60D75E9A547E330E03E3F73A567A06C519FB09237C282";
    static readonly string Root = AppContext.BaseDirectory;
    static readonly string Target = Path.Combine(Root, "Hardware");
    static readonly HttpClient Client = new() { Timeout = TimeSpan.FromMinutes(15) };
    static readonly bool Italian = UiLanguage.Italian;
    static string T(string it, string en) => Italian ? it : en;

    internal const string Version = "0.13.0";
    internal static bool Installed(string directory)
    {
        try
        {
            string marker = Path.Combine(directory, "ready.txt");
            if (!File.Exists(marker) || File.ReadAllText(marker).Trim() != Version) return false;
            return new[] { "FarinaBook.exe", "FarinaBook.dll", "HaloDeck.dll", "HidSharp.dll", "FarinaBook.deps.json", "FarinaBook.runtimeconfig.json" }
                .All(file => File.Exists(Path.Combine(directory, file)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    public static int Run(bool check)
    {
        using var mutex = new Mutex(true, @"Local\HaloDeckHardwareSetup", out var first);
        if (!first)
            return 2;
        var profile = check ? TouchBarProfile.Unknown : TouchBarProfile.Read();
        if (!check && !profile.CanPrepare)
        {
            if (profile.Family != MacFamily.T2 || profile.Binding != PanelBinding.OtherDriver)
            {
                MessageBox.Show(profile.Summary(Italian) + Environment.NewLine +
                    T("Usa Farina Hub Desktop da Win+A. La preparazione USB è disponibile solo per un singolo display T2 compatibile.",
                      "Use Farina Hub Desktop in Win+A. USB setup requires one compatible T2 display."), "Farina Hub");
                return 2;
            }
            if (MessageBox.Show(T("La Touch Bar richiede una configurazione USB/IP separata. Il driver Apple non è stato modificato. Puoi usare Farina Hub Desktop dal menu Start. Aprire la guida?",
                "This Touch Bar needs separate USB/IP setup. The Apple driver was left unchanged. Farina Hub Desktop is available in Start. Open the guide?"), "Farina Hub", MessageBoxButtons.YesNo) == DialogResult.Yes)
                Process.Start(new ProcessStartInfo(Guide) { UseShellExecute = true });
            return 2;
        }
        if (!check && Installed(Target))
        {
            return 0;
        }
        if (!check && MessageBox.Show(T("Il PC compilerà il supporto fisico da sorgenti esterni. Servono Internet e circa 2 GB liberi. Verranno scaricati SDK Microsoft, pacchetti NuGet e sette sorgenti GitHub. I driver restano invariati. Chiudi prima gli altri gestori della barra. Continuare?",
            "Build hardware support locally? This downloads the Microsoft SDK, NuGet packages and seven GitHub source files. Allow 2 GB free space. Drivers are unchanged. Close other Touch Bar apps first."), "Farina Hub", MessageBoxButtons.OKCancel) != DialogResult.OK)
            return 2;
        using var ui = new Form { Text = "Farina Hub   /   Touch Bar", ClientSize = new Size(500, 120), StartPosition = FormStartPosition.CenterScreen, ControlBox = false, Font = new Font("Segoe UI", 11) };
        var status = new Label { Bounds = new Rectangle(22, 16, 462, 46) };
        ui.Controls.Add(status);
        ui.Controls.Add(new ProgressBar { Bounds = new Rectangle(22, 70, 452, 16), Style = ProgressBarStyle.Marquee });
        int result = 1;
        ui.Shown += async (_, _) =>
        {
            try
            {
                await Build(new Progress<string>(s => status.Text = s), check);

                result = 0;
            }
            catch (Exception e)
            {
                try
                {
                    File.WriteAllText(Path.Combine(Root, "setup-error.txt"), e.ToString());
                }
                catch { }
                if (!check)
                    MessageBox.Show(e.Message, "Farina Hub");
            }
            finally { ui.Close(); }
        };
        Application.Run(ui);
        return result;
    }
    static async Task Fetch(string url, string dest, string expected, bool sdk = false)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
        using (var response = await Client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead))
        {
            response.EnsureSuccessStatusCode();
            await using var file = File.Create(dest);
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(15));
            await response.Content.CopyToAsync(file, timeout.Token);
        }
        await using var read = File.OpenRead(dest);
        byte[] hash = sdk ? await SHA512.HashDataAsync(read) : await SHA256.HashDataAsync(read);
        if (!Convert.ToHexString(hash).Equals(expected, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Checksum mismatch: " + Path.GetFileName(dest));
    }
    static async Task Execute(string exe, string dir, params string[] args)
    {
        var info = new ProcessStartInfo(exe) { WorkingDirectory = dir, UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true, RedirectStandardOutput = true };
        info.Environment["DOTNET_CLI_HOME"] = dir;
        info.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        info.Environment["NUGET_PACKAGES"] = Path.Combine(dir, "packages");
        foreach (string arg in args)
            info.ArgumentList.Add(arg);
        using var p = Process.Start(info)!;
        var stdout = p.StandardOutput.ReadToEndAsync();
        var stderr = p.StandardError.ReadToEndAsync();
        await p.WaitForExitAsync();
        if (p.ExitCode != 0)
            throw new IOException(T("Compilazione o verifica fallita. Vedi setup-error.txt.", "Build or check failed. See setup-error.txt."), new Exception(await stdout + await stderr));
    }
    static async Task Build(IProgress<string> progress, bool check)
    {
        var temp = Directory.CreateTempSubdirectory("HaloDeck-");
        try
        {
            string dir = temp.FullName, ext = Path.Combine(dir, "upstream"), src = Path.Combine(dir, "src");
            Directory.CreateDirectory(src);
            foreach (string file in Directory.GetFiles(Path.Combine(Root, "Source")))
            {
                if (Path.GetExtension(file) is ".cs" or ".csproj" or ".ico")
                    File.Copy(file, Path.Combine(src, Path.GetFileName(file)));
            }
            var suite = Directory.CreateDirectory(Path.Combine(dir,"suite")).FullName;
            foreach (var file in Directory.GetFiles(Path.Combine(Root,"Source","suite")))
                if (Path.GetExtension(file) is ".cs" or ".csproj")
                    File.Copy(file,Path.Combine(suite,Path.GetFileName(file)));
            var browser = Directory.CreateDirectory(Path.Combine(dir,"browser")).FullName;
            foreach (var file in Directory.GetFiles(Path.Combine(Root,"browser")))
                if (Path.GetExtension(file) is ".js" or ".json" or ".html")
                    File.Copy(file,Path.Combine(browser,Path.GetFileName(file)));
            progress.Report(T("1/4  Verifica dei sorgenti hardware", "1/4  Checking hardware sources"));
            foreach (string line in File.ReadAllLines(Path.Combine(Root, "Source", "upstream.txt")))
            {
                var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length != 2 || parts[0].Contains("..") || Path.IsPathRooted(parts[0]))
                    throw new InvalidDataException();
                await Fetch(Upstream + parts[0], Path.Combine(ext, parts[0]), parts[1]);
            }
            progress.Report(T("2/4  Download e verifica di .NET 10 (304 MB)", "2/4  Downloading and verifying .NET 10 (304 MB)"));
            string zip = Path.Combine(dir, "sdk.zip");
            var cached = check ? Environment.GetEnvironmentVariable("HALODECK_TEST_SDK") : null;
            if (cached != null)
            {
                using var file = File.OpenRead(cached);
                if (Convert.ToHexString(await SHA512.HashDataAsync(file)) != Digest)
                    throw new InvalidDataException();
                zip = cached;
            }
            else
                await Fetch(Sdk, zip, Digest, true);
            string sdk = Path.Combine(dir, "sdk");
            await Task.Run(() => ZipFile.ExtractToDirectory(zip, sdk));
            progress.Report(T("3/4  Compilazione di Farina Hub", "3/4  Building Farina Hub"));
            string build = Path.Combine(dir, "publish");
            await Execute(Path.Combine(sdk, "dotnet.exe"), dir, "publish", Path.Combine(suite, "FarinaBook.csproj"), "-r", "win-x64", "-c", "Release", "--self-contained", "true", "--source", "https://api.nuget.org/v3/index.json", "-p:TouchBarRoot=" + ext, "-p:UseSharedCompilation=false", "--disable-build-servers", "-o", build);
            progress.Report(T("4/4  Prova senza accesso USB", "4/4  Testing without USB access"));
            await Execute(Path.Combine(build, "HaloDeck.exe"), dir, "--test");
            if (!File.ReadAllText(Path.Combine(build, "status.txt")).Contains("Offline OK"))
                throw new InvalidDataException();
            await Execute(Path.Combine(build, "FarinaBook.exe"), dir, "--self-test");
            if (check)
                return;
            if (!TouchBarProfile.Read().CanPrepare)
                throw new IOException(T("La Touch Bar non è più disponibile. Riprova dopo la riconnessione.",
                    "The Touch Bar is no longer available. Reconnect and try again."));
            Directory.CreateDirectory(Target);
            string marker = Path.Combine(Target, "ready.txt");
            File.Delete(marker);
            foreach (var file in Directory.GetFiles(build, "*", SearchOption.AllDirectories))
            {
                var rel = Path.GetRelativePath(build, file);
                if (Path.GetExtension(rel) is ".png" or ".txt" or ".pdb")
                    continue;
                var dest = Path.Combine(Target, rel);
                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                File.Copy(file, dest, true);
            }
            File.WriteAllText(marker + ".tmp", Version);
            File.Move(marker + ".tmp", marker, true);
        }
        finally { try { temp.Delete(true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Debug.WriteLine(e.Message); } }
    }
}

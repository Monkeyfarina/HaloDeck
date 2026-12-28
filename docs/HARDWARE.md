# Hardware build

This is an experimental developer build for a Touch Bar already configured with local USB/IP. The preview target is independent of that setup. Use a separate output folder for each target.

## Installed version

The [public beta installer](https://github.com/Monkeyfarina/HaloDeck/releases/tag/v0.9.0) contains the desktop app and original source. For the 0.10.0 preview, check [Windows compatibility](WINDOWS-COMPATIBILITY.md) first. On an already prepared T2 Mac, close other renderers and choose **Win+A → HaloDeck → Set up** in FarinaBook. The helper requests confirmation before downloading and compiling. Allow 2 GB of free space. Close the suite from the gear in Win+A.

The helper pins seven external files by SHA-256 and checks the temporary Microsoft SDK 10.0.405 archive by SHA-512. NuGet restores other packages from nuget.org. The hardware build stays on the PC. If the build fails, check `setup-error.txt` under `%LOCALAPPDATA%\Programs\FarinaBook`. Never post that file without removing local paths. The original Boot Camp driver configuration is outside the scope of the installer and uninstaller.

Desktop and the hardware build share the installer language stored in the installation folder. Run setup again to change it. In Italian, the Fn shortcuts are **HaloDeck Fn - Attiva** and **HaloDeck Fn - Rimuovi**.

## Physical Fn

After preparing the panel, choose **HaloDeck Fn - Enable** from Start. Use an administrator account and confirm UAC as the same user. The helper requires AppleKeyboardInternalUSB.sys. The physical key was tested on a MacBookPro16,1 running Windows 11 with the stock Apple display driver inactive and the USB/IP panel connected. Driver updates may change or suppress the events.

The helper uses a real-time ETW session for the Apple keyboard provider and filters for Fn down and up (28 and 29). It shares a held/released flag with HaloDeck in the current Windows session. It does not record typed text or save a trace file. It installs in Program Files under HaloDeckFn and registers the elevated **HaloDeck - Fn** task at sign-in, including on battery. This does not start the main app.

To disable it, choose **HaloDeck Fn - Remove** from Start. Interactive uninstall also prompts to remove the helper. Remove it first if uninstalling silently. If Fn does not respond, use the Home chevron and choose **F1 – F12**.

## Dependencies

Obtain the upstream project separately and review [its notices](https://github.com/LOVEgithub12/touchbar/blob/24a0037d7a8c1cdbfd352f9f02efc8806a393df3/THIRD_PARTY_NOTICES.md). From a HaloDeck checkout on Windows with Git and the .NET 10 SDK, use PowerShell.

```powershell
git clone --filter=blob:none https://github.com/LOVEgithub12/touchbar.git external/touchbar
git -C external/touchbar checkout --detach 24a0037d7a8c1cdbfd352f9f02efc8806a393df3
$root = (Resolve-Path external/touchbar/WindowsTouchBar-master/WindowsTouchBar).Path
dotnet publish suite/FarinaBook.csproj -r win-x64 --self-contained true -c Release -o bin/hardware "-p:TouchBarRoot=$root"
bin/hardware/HaloDeck.exe --test
bin/hardware/FarinaBook.exe --test-swipe
```

## Before connecting

The external transport expects usbipd-win 5.3.0 on loopback with exactly one shared Apple Touch Bar 05ac:8302. Block inbound LAN access. This project does not install USB services or change the Apple display binding. If Windows is still using the factory Apple driver, use the preview build until you have a verified recovery path.

Read the [upstream setup notes](https://github.com/LOVEgithub12/touchbar/blob/24a0037d7a8c1cdbfd352f9f02efc8806a393df3/docs/INSTALL.en.md). Upstream helper scripts can contain a machine-specific Apple INF name and require a saved filter snapshot. Check your actual Apple driver, export it and record its original filters before any changes. Do not run another machine’s binding or restore scripts unmodified. Keep alternative input devices available.

## Run and stop

On a prepared device close other renderers, then run `bin/hardware/FarinaBook.exe` as a regular desktop user. Check `%LOCALAPPDATA%\HaloDeck\Data\status.txt` for increasing frame counts. To quit, open the gear in Win+A and choose **Quit FarinaBook**. For a standalone renderer, close FarinaBook first and launch `bin/hardware/HaloDeck.exe`. The standalone renderer accepts `--browser-preview` and has its own tray menu.

Stopping does not restore Apple controls. To revert, use your verified device-specific unbind and driver recovery procedure, then check the Apple driver, filters and device status in Windows.

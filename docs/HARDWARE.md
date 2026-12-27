# Hardware build

This is an experimental developer build for a Touch Bar already configured with local USB/IP. The preview target is independent of that setup. Use a separate output folder for each target.

## Installed version

The [beta installer](https://github.com/Monkeyfarina/HaloDeck/releases/tag/v0.1.3) contains the desktop app and original source. On an already prepared Mac, close other renderers and choose **HaloDeck Touch Bar** from Start. If the device is unavailable the helper offers this guide. If it is bound, the helper requests confirmation before downloading and compiling. Allow 2 GB of free space. Close the physical renderer via the notification area.

The helper pins seven external files by SHA-256 and checks the temporary Microsoft SDK 10.0.405 archive by SHA-512. NuGet restores other packages from nuget.org. The hardware build stays on the PC. If the build fails, check `setup-error.txt` under `%LOCALAPPDATA%\Programs\HaloDeck`. Never post that file without removing local paths. The original Boot Camp driver configuration is outside the scope of the installer and uninstaller.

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
dotnet publish src/HaloDeck.csproj -c Release -o bin/hardware "-p:TouchBarRoot=$root"
dotnet bin/hardware/HaloDeck.dll --test
```

## Before connecting

The external transport expects usbipd-win 5.3.0 on loopback with exactly one shared Apple Touch Bar 05ac:8302. Block inbound LAN access. This project does not install USB services or change the Apple display binding. If Windows is still using the factory Apple driver, use the preview build until you have a verified recovery path.

Read the [upstream setup notes](https://github.com/LOVEgithub12/touchbar/blob/24a0037d7a8c1cdbfd352f9f02efc8806a393df3/docs/INSTALL.en.md). Upstream helper scripts can contain a machine-specific Apple INF name and require a saved filter snapshot. Check your actual Apple driver, export it and record its original filters before any changes. Do not run another machine’s binding or restore scripts unmodified. Keep alternative input devices available.

## Run and stop

On a prepared device close other renderers, then run `dotnet bin/hardware/HaloDeck.dll` as a regular desktop user. Append `--browser-preview` only if you want the screen crop described in the README. Check `bin/hardware/status.txt` for increasing frame counts.

Create an empty file named `stop.flag` in the same folder as HaloDeck.dll for a clean stop. Remove that flag before starting again. Stopping does not restore Apple controls. To revert, use your verified device-specific unbind and driver recovery procedure, then check the Apple driver, filters and device status in Windows.

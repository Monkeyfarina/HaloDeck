# Hardware build

This is an experimental developer build for a Touch Bar already configured with local USB/IP. The preview target is independent of that setup. Use a separate output folder for each target.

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

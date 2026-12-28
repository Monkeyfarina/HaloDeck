# Build FarinaBook Setup

Use Windows x64 with PowerShell 7, .NET SDK 10.0.405 and NSIS 3.13. The compiler used for 0.1.0 was the [Windows build in the NSIS bundle](https://github.com/electron-userland/electron-builder-binaries/releases/tag/nsis%402.0.4) from electron-builder-binaries. Set NSISDIR to the extracted windows directory. From the repository root run

```powershell
./setup/Build.ps1 -Out "$PWD/bin/release" -Compiler "$env:NSISDIR\makensis.exe"
```

The build produces FarinaBook-Setup.exe and its SHA-256 file. The package includes FarinaBook, the desktop build and the optional Fn setup tool, compiled with the Windows .NET Framework 4.x x64 C# compiler. FnSetup.exe --check verifies its embedded helper without elevation. The regular user installation writes to %LOCALAPPDATA%\Programs\FarinaBook and adds four Start shortcuts. The optional sign-in component creates a per-user Startup shortcut. Setup requires no elevation and changes no drivers or firewall settings.

The physical mode helper uses the paths and hashes in upstream.txt. Check the upstream project revision in HardwareSetup.cs before making changes. Never package a locally combined hardware build as part of the MIT installer.

For isolated testing, create an empty test directory with an isolated-test.flag file. Run the installer with /S and /D= followed by the absolute path as the last argument. The marker suppresses Start links and uninstall registration. In that copy, run `FarinaBook.exe --test-swipe` and `FarinaBook.exe --preview 2`. Test HaloDeck.exe with --test, --desktop --smoke-desktop and --verify-build separately. The last test needs network access and validates a local hardware build without opening the USB device. Run Uninstall.exe /S from that test folder. Only files on the removal list are deleted.

Interactive setup asks for English or Italian. For silent installations pass `/S /LANG=en` or `/S /LANG=it` before `/D=`. If omitted, the previous choice or Windows default applies. The installer stores the two-letter code in `language.txt` next to HaloDeck.exe.

The offline `FarinaBook.exe --self-test` command checks the input, favorites, reconnect and installer state logic without claiming the USB panel. It returns a nonzero exit code on failure. The smoke test uses a disabled desktop preview and simulated input.

Run `./setup/Test.ps1 -Installer ./bin/release/FarinaBook-Setup.exe` to exercise both languages, offline checks and uninstall in a fresh temporary directory. Add `-VerifyHardware` for the network-dependent build test. No physical panel is opened by this test.

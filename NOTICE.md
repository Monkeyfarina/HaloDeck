# Third-party notices

The MIT license in this repository applies to original FarinaBook and HaloDeck source and documentation. No external driver binaries, upstream application code, game artwork or user data are included.

The optional hardware target references a separate checkout of [LOVEgithub12/touchbar](https://github.com/LOVEgithub12/touchbar/tree/24a0037d7a8c1cdbfd352f9f02efc8806a393df3). It uses the USB/IP client, touch events, keyboard lighting and diagnostics. See the [upstream notices](https://github.com/LOVEgithub12/touchbar/blob/24a0037d7a8c1cdbfd352f9f02efc8806a393df3/THIRD_PARTY_NOTICES.md). UsbIpTouchBarTransport.cs is marked GPL-2.0-only. Other files do not all carry a verified redistribution license. Do not assume that combined hardware binaries can be redistributed under MIT. This repository distributes no such binaries.

NuGet restores [NAudio.Wasapi](https://www.nuget.org/packages/NAudio.Wasapi/2.2.1) and [HidSharp](https://www.nuget.org/packages/HidSharp/2.1.0). Their original terms apply. See the [NAudio notice](docs/NAudio-LICENSE.txt). Windows, Apple, Boot Camp and Touch Bar belong to their respective owners.

## Installer

The desktop installer distributes the self-contained Windows x64 .NET runtime, Windows SDK projections and NAudio. Runtime license files and third-party notices are included in the installation directory. The hardware-only HidSharp reference and separately obtained USB/IP sources are resolved locally on request. The setup executable is built with [NSIS](https://nsis.sourceforge.io/License).

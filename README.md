# HaloDeck

A swipeable Touch Bar for Intel MacBook Pro running Windows under Boot Camp.

[Guida italiana](docs/ITALIANO.md) · [Hardware setup](docs/HARDWARE.md) · [Licensing](NOTICE.md)

![Home with media controls and the compact system strip](docs/home.png)

**Developer preview** · Windows x64 · .NET 10 · Italian interface

Keep your four most-used apps on the left. Swipe across their icons to reach up to nine favorites without moving the playback keys. Tap the chevron for system information, themes and F1–F12.

![Video controls with a seek slider and separate time labels](docs/video.png)

When a compatible player starts, HaloDeck shows the timeline. Drag to seek, tap **+15 s** to skip ahead, or tap **Home** to dismiss. Browser metadata can be ambiguous. Some players only supply a title or a read-only timeline.

## Try it without hardware

Install the .NET 10 SDK on Windows. From the repository root in PowerShell, run

```powershell
dotnet publish src/HaloDeck.csproj -c Release -o bin/preview
dotnet bin/preview/HaloDeck.dll --test
Get-Content bin/preview/status.txt
```

The default build renders sample panels as PNG files in the output directory and checks swipe gestures, F-key mapping and slider limits. It exits after rendering. It does not install drivers or connect to a physical panel.

## Using the physical panel

See [hardware setup and recovery](docs/HARDWARE.md). The original prototype ran on a MacBookPro16,1 with a 2008 × 60 panel on Windows 11. The public variant has been compiled with the external hardware sources. Its device support has not been independently tested on other models.

- The keyboard button opens a backlight slider. The speaker opens system volume.
- Mic toggles the default recording endpoint. The camera button requests elevation to disable or enable the supported built-in FaceTime camera system-wide. A red slash indicates mute or disablement. A white icon does not indicate recording.
- Use the grid to manage favorites. Search for applications, choose them in order and press **Salva**.

## Privacy

The optional `--browser-preview` switch enables a temporary screen crop while scrubbing. With Chrome or Edge in front and matching title metadata, the crop covers the center of the window and may include other visible page content. It is processed in memory. Protected video may be blank. Leave the switch off for shared or sensitive screens.

Favorites, including local app paths, and status logs stay in the local build folder. Do not attach these to public issues. Report the model identifier, OS build, behavior and reproduction steps instead.

[MIT](LICENSE) covers the original source in this repository. Hardware support requires separately obtained code with its own terms. Independent project, unaffiliated with Apple or Microsoft.

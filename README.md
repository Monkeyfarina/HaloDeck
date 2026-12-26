<p align="center">
  <img src="docs/cover.png" width="100%" alt="HaloDeck — Touch Bar for Windows">
</p>

<h3 align="center">Your MacBook Pro’s Touch Bar, at home on Windows.</h3>

<p align="center">
  <a href="docs/ITALIANO.md">Italiano</a> &nbsp; · &nbsp;
  <a href="#try-the-preview">Try the preview</a> &nbsp; · &nbsp;
  <a href="docs/HARDWARE.md">Hardware setup</a> &nbsp; · &nbsp;
  <a href="LICENSE">MIT license</a>
</p>

HaloDeck brings app shortcuts, media playback and system controls to the Touch Bar on Intel MacBook Pro models running Windows through Boot Camp. Swipe through your apps with one finger while the playback and volume buttons stay in place.

> [!NOTE]
> **Developer preview** for Windows x64 and .NET 10. The interface is in Italian. The default build generates sample screens without changing your drivers. Physical hardware requires a separate build.

## A tour of the Touch Bar

### Keep your favorite apps within reach

![Home with an app grid, playback buttons and four system controls](docs/home.png)

Tap the grid, choose up to nine apps in the order you want, then press **Salva**. The first four appear on Home. Swipe left across the icons for the rest. The thin line below them tracks your position.

### Jump to the right moment

![Playback timeline with separate elapsed and total times](docs/video.png)

Start a video in a compatible player and the timeline appears automatically. Drag to seek, tap **+15 s** to skip ahead or tap **Home** to dismiss it. Some sites provide only a title or a read-only timeline. Browsers can also report music as video.

### Adjust the keyboard by feel

![Keyboard backlight slider at 65 percent](docs/light.png)

Tap the keyboard icon, drag the slider and lift your finger to set the backlight. Use **−** and **+** for smaller steps. Tap the speaker on Home for the volume slider.

### Bring back the function row

![Function keys F1 through F12 and a dedicated Home button](docs/keys.png)

Open the chevron on Home and choose **F1 – F12**. The Home button stays on the left. The same menu also offers system information and three color themes.

## Try the preview

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) on Windows. Open PowerShell in the [source folder](https://github.com/Monkeyfarina/HaloDeck/archive/refs/heads/main.zip) after extracting it.

```powershell
dotnet publish src/HaloDeck.csproj -c Release -o bin/preview
dotnet bin/preview/HaloDeck.dll --test
Get-Content bin/preview/status.txt
```

Look for **Offline OK** in the status file. Open `bin/preview` to see the PNGs. The app exits after checking swipe gestures, slider limits and function-key mapping.

| Want to… | Start here |
| --- | --- |
| Connect a physical Touch Bar | [Hardware build and recovery](docs/HARDWARE.md) |
| Understand driver and library terms | [Third-party notices](NOTICE.md) |
| Report a problem | [Open an issue](https://github.com/Monkeyfarina/HaloDeck/issues) with your Mac model, Windows build and steps to reproduce it. Omit logs and favorites. |

The original prototype ran on a **MacBookPro16,1** with a **2008 × 60** panel under Windows 11. The public hardware target compiles with separately obtained sources. Other models remain unverified.

## Privacy and device controls

- **Microphone** toggles the default recording endpoint. Apps using other inputs may still capture sound.
- **Camera** requests administrator approval to disable or enable the supported FaceTime HD camera across Windows. A red slash indicates mute or disablement. A white icon does not indicate recording.
- **Browser preview** is off by default. With `--browser-preview`, dragging the timeline may display an in-memory crop of the center of the foreground Chrome or Edge window when the title matches. It can include other page content. Protected video may appear blank.
- **Local files** include status logs and favorites with app paths. Keep them out of public issues.

---

Original HaloDeck source is available under the [MIT license](LICENSE). External hardware components have [separate terms](NOTICE.md). HaloDeck is an independent project unaffiliated with Apple or Microsoft.

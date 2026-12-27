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

## [Download HaloDeck for Windows x64 ↓](https://github.com/Monkeyfarina/HaloDeck/releases/download/v0.1.3/HaloDeck-Setup.exe)

**0.1.3 beta** · [Release notes and SHA-256](https://github.com/Monkeyfarina/HaloDeck/releases/tag/v0.1.3) · [Italian guide](docs/ITALIANO.md)

1. Run **HaloDeck-Setup.exe** and choose **English** or **Italiano**, then select **Install**. This beta is unsigned. Windows may show a publisher warning.
2. Open **HaloDeck Desktop** for a clickable on-screen bar. No SDK or drivers required. Drag with the mouse to scroll. **Fn** opens the function row.
3. For a [prepared physical panel](docs/HARDWARE.md), close Desktop and choose **HaloDeck Touch Bar** from Start. Initial setup builds the hardware component locally and needs internet and about 2 GB of free space.

> [!IMPORTANT]
> The installer leaves Apple drivers unchanged. The physical panel requires separate USB/IP configuration. Your selection applies to Desktop, the Touch Bar, favorites and the Fn helper. Run setup again to switch languages and keep your favorites.

## A tour of the Touch Bar

![English menu with Favorites, Playback, System, F1–F12 and Theme](docs/menu-en.png)

### Keep your favorite apps within reach

![Home with an app grid, playback buttons and four system controls](docs/home.png)

Tap the grid, choose up to nine apps in the order you want, then press **Save**. The first four appear on Home. Swipe left across the icons for the rest. The thin line below them tracks your position.

### Jump to the right moment

![Playback timeline with separate elapsed and total times](docs/video.png)

Start a video in a compatible player and the timeline appears automatically. Drag to seek, tap **+15 s** to skip ahead or tap **Home** to dismiss it. Some sites provide only a title or a read-only timeline. Browsers can also report music as video.

### Adjust the display

![Display brightness slider at 42 percent](docs/display-en.png)

Tap the sun on Home and drag to adjust the built-in display. The slider requires Windows brightness support. After sleep or a lid close, HaloDeck tries to reconnect automatically. If the bar is dark, tap once to wake it.

### Adjust the keyboard by feel

![Keyboard backlight slider at 65 percent](docs/light-en.png)

Tap the keyboard icon, drag the slider and lift your finger to set the backlight. Use **−** and **+** for smaller steps. Tap the speaker on Home for the volume slider.

### Hold Fn for F1–F12

On a prepared MacBookPro16,1, open **HaloDeck Fn - Enable** from Start and approve the administrator prompt. Hold the physical **Fn** key to show F1–F12. Release it to restore the previous page, including playback or brightness controls. Use **HaloDeck Fn - Remove** to turn off the helper.

The optional helper runs at sign-in and listens for two Apple driver events. Only the helper runs elevated. Other models and driver versions are unverified. See [Fn setup and removal](docs/HARDWARE.md#physical-fn).

### Open the function row manually

![Function keys F1 through F12 and a dedicated Home button](docs/keys.png)

Open the chevron on Home and choose **F1 – F12**. The Home button stays on the left. The same menu also offers system information and three color themes.

## Try the preview

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) on Windows. Extract the [source ZIP](https://github.com/Monkeyfarina/HaloDeck/archive/refs/heads/main.zip) and open PowerShell in the folder containing `src`. See [Building the installer](setup/README.md) to reproduce the package.

```powershell
dotnet publish src/HaloDeck.csproj -c Release -o bin/preview
dotnet bin/preview/HaloDeck.dll --test
Get-Content bin/preview/status.txt
```

Look for **Offline OK** in the status file. Open `bin/preview` to see the PNGs. In test mode the app exits after checking swipe gestures, slider limits and function-key mapping.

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

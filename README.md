# FarinaBook
**A single Windows 11 companion for your Intel MacBook Pro.**

[Download FarinaBook Setup · x64](https://github.com/Monkeyfarina/HaloDeck/releases/download/v0.9.0/FarinaBook-Setup.exe) · [Italiano](docs/ITALIANO.md) · [Release notes and checksum](https://github.com/Monkeyfarina/HaloDeck/releases/tag/v0.9.0) · [Build from source](setup/README.md)

![HaloDeck Touch Bar on Windows](docs/cover.png)

Press **Win+A**. FarinaBook opens beside Quick Settings and hides when you dismiss it. The side panel runs in your session without adding a tray icon. HaloDeck is now the Touch Bar module of FarinaBook.

| Open | What you can do |
| --- | --- |
| **Meeting Mode** | Control the foreground meeting from the Touch Bar and Win+A. Web meetings require the [included extension](docs/MEETINGS.md#english). |
| **Trackpad** | Adjust sensitivity, tap to click, natural scrolling and pinch to zoom. A long horizontal two-finger swipe sends Back or Forward to supported apps. Browsers with native gestures are excluded. |
| **HaloDeck** | Try the on-screen bar or set up a prepared physical Touch Bar. Manage favorite apps, reconnect the panel and check Fn. |
| **Keyboard, microphone and camera** | Adjust supported keyboard lighting, mute the default mic or change camera availability with Windows confirmation. |
| **Power and settings** | Check battery and power plan, edit screen and sleep timers, open audio, display and network controls. |

## New experimental beta · 0.11.0

[Download and release notes](https://github.com/Monkeyfarina/HaloDeck/releases/tag/v0.11.0) · [Tools guide](docs/TOOLS.md#english) · [Verification](docs/VERIFICATION-0.11.0.md)

![The Tools page on HaloDeck with PDF, mixer, focus, gaming and call preparation](docs/tools-en.png)

Open **Win+A → Tools** or tap **‹ → Tools** on Home. Preview PDF pages by dragging, adjust individual audio sessions, start a silent focus timer and check your devices before a call. Pin a Webex invitation with its own icon. Automatic pages support selected desktop Office apps, PDF viewers and games.

The unsigned beta replaces a previous installation. Physical mode requires a fresh local build. The link at the top still downloads 0.9.0. Review [supported hardware](docs/WINDOWS-COMPATIBILITY.md) before upgrading.

## Previous experimental beta · 0.10.0

[Try the experimental build](https://github.com/Monkeyfarina/HaloDeck/releases/tag/v0.10.0) · [Check your model](docs/WINDOWS-COMPATIBILITY.md#english) · [Report a result](https://github.com/Monkeyfarina/HaloDeck/issues/new?template=compatibility.md)

Try **Win+A → HaloDeck → Compatibility** for a local summary. Share it only if you choose. This beta adds virtual Esc on wide panels and lets desktop users choose an extended Windows display. The physical T2 layouts have been tested offline. T1 models use HaloDeck Desktop. We welcome reports of successful tests and problems.

The download at the top remains 0.9.0. The unsigned beta replaces an existing installation and requires a fresh local build for physical mode. Keep the previous installer available.

## New in 0.9.0 beta

![Meeting Mode on the Touch Bar with a simulated Webex call](docs/meeting.png)

Bring a supported lobby or call to the front. Tap to mute, toggle video, share or raise your hand when available. Hold **Leave** for 1.2 seconds and release on the same button. Press **Win+A** for more controls. Minimizing returns to Home unless a recognized picture-in-picture window stays visible.

We verified detection with **Webex desktop** and **Google Meet in Brave**. Teams, Zoom, Chrome and Edge still need live testing. See the [setup guide and test coverage](docs/MEETINGS.md#english).

## Install

1. Run **FarinaBook-Setup.exe** on Windows 11 x64. Choose English or Italian and decide whether to start at sign-in. This beta is unsigned.
2. Launch **FarinaBook** from Start. Press **Win+A** or click the network and volume area. Use the gear to quit the suite, including its gestures and physical renderer.
3. Choose **HaloDeck → Preview** to explore the desktop bar. If your device is already [prepared for USB/IP](docs/HARDWARE.md), close the preview, choose **HaloDeck → Set up** and confirm the local build. Physical Fn is a separate optional helper in Start.

> [!IMPORTANT]
> Setup leaves Apple drivers unchanged. Physical mode requires a prepared panel, internet and about 2 GB free for the first local build. The panel and gestures then run in one FarinaBook process. The optional privileged Fn helper and USB service run separately. No other hardware manager should own the panel.

Upgrading from HaloDeck 0.1.3? Quit the previous app and disable any custom startup shortcut. The suite reuses `%LOCALAPPDATA%\HaloDeck\Data`. The two installers are separate. After reinstalling FarinaBook, repeat the physical setup to rebuild the hardware module.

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

- In **Meeting Mode**, mic and camera operate the meeting's own controls. The volume slider changes system output.
- On **Home**, **Microphone** toggles the default recording endpoint. Apps using other inputs may still capture sound.
- On **Home**, **Camera** requests administrator approval to disable or enable the supported FaceTime HD camera across Windows. A red slash indicates mute or disablement. A white icon does not indicate recording.
- **Browser preview** is off by default. Pass `--browser-preview` to FarinaBook when starting a prepared physical build to opt in for that session. With `--browser-preview`, dragging the timeline may display an in-memory crop of the center of the foreground Chrome or Edge window when the title matches. It can include other page content. Protected video may appear blank.
- **Local files** include status logs and favorites with app paths. Keep them out of public issues. A successful edit keeps the previous favorites in `preferiti.json.bak`. If a damaged file is replaced, the original is retained as `preferiti.json.damaged`.

---

Original FarinaBook and HaloDeck source is available under the [MIT license](LICENSE). External hardware components have [separate terms](NOTICE.md). FarinaBook is an independent project unaffiliated with Apple or Microsoft.

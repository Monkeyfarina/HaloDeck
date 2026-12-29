<div align="center">

# FarinaBook

**Your Intel MacBook Pro, in tune with Windows 11**

[![Get the Windows x64 beta](https://img.shields.io/badge/Download_Windows_x64-0.12.0_beta-86d5ff?style=for-the-badge)](https://github.com/Monkeyfarina/HaloDeck/releases/download/v0.12.0/FarinaBook-Setup.exe)
[![MIT](https://img.shields.io/badge/License-MIT-91ebc0?style=for-the-badge)](LICENSE)

[Italiano](docs/ITALIANO.md) · [Release notes & SHA-256](https://github.com/Monkeyfarina/HaloDeck/releases/tag/v0.12.0) · [Hardware compatibility](docs/WINDOWS-COMPATIBILITY.md) · [Build](setup/README.md)

![Home with favorites, centered playback controls and the active audio output](docs/home.png)

</div>

Press **Win+A** to open FarinaBook beside Quick Settings. Use **HaloDeck** on the Touch Bar for the controls you need while your hands are on the keyboard. The suite also handles trackpad navigation, brightness and app volume.

> **Before installing** · Experimental, unsigned x64 build. Choose English or Italian. Desktop preview works without changing Apple drivers. Physical mode requires [separate preparation](docs/HARDWARE.md) and a fresh local build after upgrading. Tested on MacBookPro16,1. Other models need confirmation.

## Now playing

![Sample track with album artwork, seek bar, shuffle, repeat and AirPods volume](docs/music.png)

Tap the note to see artwork, track position and playback controls. Supported music apps can open this view automatically. A recognized meeting takes priority. The previews use sample data.

**Switch output, keep the same button.** When AirPods are the selected output, the volume key opens their panel. Otherwise it opens the regular volume slider.

![Music controls with the standard volume button](docs/speakers.png)

[Music and AirPods guide](docs/MUSIC.md#english) · Listening modes and Conversation Awareness require a compatible local NTPods service. Its current driver requires reduced boot protection. FarinaBook installs no such driver. This integration has been tested with simulated state only.

## Arrange your Home

Hold a favorite still for **0.52 seconds**. When the highlight appears, drag it to its new position and release. Pause near an edge to reach the next icon. A quick swipe just scrolls. The grid opens all nine slots.

## Tools at your fingertips

![Tools for PDF, mixer, focus, games and meetings](docs/tools-en.png)

| While you… | Try this |
| --- | --- |
| Read a PDF | Jump to a page, save a bookmark and return to it. |
| Work in Office | Use shortcuts for the supported foreground window. |
| Play a game | Check elapsed time and battery or open the mixer. |
| Take a break | Start a focus timer and keep its countdown on Home. |

[Explore the tools](docs/TOOLS.md#english) · [Set up a private Webex shortcut](docs/TOOLS.md)

## Meeting Mode

![Meeting Mode on the Touch Bar with a simulated Webex call](docs/meeting.png)

Bring a supported lobby or call to the front. Tap to mute, toggle video, share or raise your hand when available. Hold **Leave** for 1.8 seconds and release on the same button. Press **Win+A** for more controls. Minimizing returns to Home unless a recognized picture-in-picture window stays visible.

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

Tap the grid, choose up to nine apps in the order you want, then press **Save**. The first four appear on Home. Swipe left across the icons for the rest. The marker tracks your position. Drag a favorite on Home or in the full grid to move it.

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

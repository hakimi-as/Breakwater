# Breakwater Eclipse

[Update to 11.1.0 RC 2 or try a separate profile](docs/ECLIPSE_PREVIEW.md) · [Changes](docs/CHANGELOG.md)

A replacement for the Windows 11 taskbar: a glass dock, a top bar with a live notch, and a Control Center. While you work, they shrink to a thin handle and a slim notch, and disappear under a full-screen game. Close Breakwater and the Windows taskbar comes back, even after a crash.

![The dock over a harbour at night, with one icon enlarged and the glass rising around it](docs/pictures/dock.jpg)

*Pictures show the real app; those below the notch section are from version 8, and some have changed since. The background is art from Pebblewick, and the Wi-Fi name is painted out.*

- [What it does](#what-it-does)
- [Install](#install)
- [Everyday use](#everyday-use)
- [Volt and Pebblewick](#volt-and-pebblewick)
- [If something goes wrong](#if-something-goes-wrong)
- [Known limits](#known-limits)
- [Build it yourself](#build-it-yourself)

## What it does

### Dock

Icons grow under the pointer and the glass rises with them. Click to open, switch to or minimize an app. Windows fold into their icon, and apps with open windows show live previews. A small player appears at the end when something is playing.

With the **Adaptive** dock, the default for a new install, opening an app folds the dock into a thin glass handle and the notch into a sliver, so apps use the whole screen. Move to the handle and the dock opens over the app, which never changes size. Settings, Desktop has four other ways, including one that always keeps its own space.

### In place of the taskbar

While Breakwater runs, the Windows taskbar is off the screen. Explorer itself keeps running, so the desktop, File Explorer, notifications and the Windows key work as before; the Windows key still opens the Windows Start menu.

Other apps' tray icons exist only in the Windows bar. The tray button at the right of the top bar brings it up while you use it.

To run Breakwater beside the taskbar instead, turn off **Replace the Windows taskbar** in Settings, Desktop.

### The notch

<img src="docs/pictures/notch-home.png" width="560" alt="Home in the notch, with a song, weather, the next prayer and a focus timer">

A black shape in the middle of the top bar shows what is going on: music, a running timer, a device that just connected, volume. Click it for **Home**. Six workspaces change the two middle tiles, and can follow the app in front. The row below leads to files, capture, alerts, Studio and everything else.

<img src="docs/pictures/notch-vinyl.png" width="400" alt="Now playing as a vinyl record"> <img src="docs/pictures/notch-studio.png" width="400" alt="Studio, with light, widget glass and notch shape">

- **Desktop widgets.** Pull a tile out of the notch, or pick one of 15 under **Edit your layout**. They sit under your windows. Drag one back onto the notch to return it.
- **Dock widgets.** Drag Weather, Prayer or Focus onto the dock and it becomes a small live tile. Music becomes the dock's player.
- **Now playing** as a cover, a record, a cassette or lyrics.
- **Live lyrics** in the closed notch while Spotify plays, or the song's title and cover where there are none. Rest the pointer on it for a larger view where a click on a line jumps there. Off by default: it sends the song title, artist and length to LRCLIB.
- **Commands** such as `focus 25`, `volume 35` or `open Spotify`, here and in Search. None of them can switch off the PC.
- **Capture** a region, a display, a window or a colour, draw on it and read its text. Breakwater leaves itself out of the picture.
- **Game mode** clears one display and holds alerts until you finish. **Standby** is a full-screen clock.
- **English and Malay** for the notch, widgets and Start.

Weather, prayer times and exchange rates are off until you choose a place or press the button. Each shows its source.

To get the version 10 notch back, turn off **Home with live widgets** in Settings, Home and widgets.

### Control Center

<img src="docs/pictures/control.jpg" width="420" alt="Control Center with Bluetooth, Wi-Fi, microphone, brightness and volume">

Bluetooth, Wi-Fi, microphone, brightness, volume and the current track. Each control shows what Windows reports, so a change made elsewhere shows up here too.

### Start and search

Click the Windows logo on the dock for Start. Right-click it for the options Windows 11 keeps behind Win+X.

<img src="docs/pictures/start.jpg" width="360" alt="Start panel with pinned apps, file shelf and scenes">

Pinned apps, all apps, recent apps, groups of your own, a shelf for files you are working with, and your account. The power button offers lock, sleep, sign out, restart and shut down. Search never runs a power action, and the ones that close your work ask first. Search covers apps, settings, devices and desktop actions.

<img src="docs/pictures/search.jpg" width="640" alt="Search showing Paint and Paint 3D">

### Workspaces and Rewind

<img src="docs/pictures/spaces.jpg" width="420" alt="Workspaces panel with scenes">

Seven scenes change the glass and how the dock behaves. Each lists what it will change before you use it, and none of them touch your volume, radios or apps. Presentation hides tasks, notes, clips and messages in the notch. **Rewind** keeps the last six window layouts of the session and puts your windows back. It stores positions only, never pictures or documents.

### Focus timer

<img src="docs/pictures/focus.jpg" width="460" alt="Focus timer with the current track and buttons to pause or end">

25 minutes, with the current track beside it.

### Glass and settings

<img src="docs/pictures/finish.jpg" width="420" alt="Glass finishes">

Nine finishes, with Keel, a neutral smoked glass, as the first. In Settings, every change shows at once but is kept only when you press Apply, and the last change can be undone.

<img src="docs/pictures/settings.jpg" width="640" alt="Settings window on the Dock page">

There is also a calendar, a list of your audio devices, and shortcuts into Windows Settings.

## Install

You need 64-bit Windows 11. The packaged app needs nothing else installed, and no administrator rights.

1. Get `Breakwater-Eclipse-11.0.3-portable.zip`. It is not stored in this repository; [build it](#build-it-yourself) with `sh tools/package.sh`.
2. Unzip it.
3. Run `Breakwater.exe` to try it, or install it for your account:

   ```powershell
   powershell -ExecutionPolicy Bypass -File install.ps1
   ```

To remove it, run `uninstall.ps1` from the same folder. Your settings stay unless you add `-RemoveSettings`.

## Everyday use

| To | Do this |
| --- | --- |
| Open settings | **Help**, Breakwater settings |
| Change the glass | **View**, Glass finish |
| Start or stop the focus timer | Click the notch, then the play button on Focus |
| Reach tray icons and notifications | Click the tray button in the top bar |
| See the motion | **Help**, Play motion tour |
| Close a panel | Press Esc |
| Quit | Tray icon, Exit Breakwater |

Keyboard shortcuts are off until you turn them on in Settings, Desktop:

| Keys | Action |
| --- | --- |
| Ctrl Alt K | Search |
| Ctrl Alt W | Window switcher |
| Ctrl Alt D | Move to the dock |
| Ctrl Alt N | Open the notch |

The same page can hide the dock until needed, keep space for it, open Breakwater at sign-in, or show it on every display.

## Volt and Pebblewick

Breakwater can link to two companion apps on the same PC. Neither is required, and each works without it.

- **[Volt](https://github.com/hakimi-as/volt-studio-pet)**, a desktop pet, can stand on the dock, moves away from the pointer and sleeps during focus.
- **[Pebblewick](https://github.com/hakimi-as/Pebblewick)**, a small town wallpaper, shares its light and weather, and Breakwater can open its newspaper.

Both need a build that includes the link. For Volt that is the `breakwater-link` branch.

The link is a pipe on this PC that only your account can open. It carries short status messages and cannot run programs or read files.

## If something goes wrong

| Problem | Run |
| --- | --- |
| The Windows taskbar stays hidden | `Breakwater.exe --restore` |
| It misbehaves after a settings change | `Breakwater.exe --safe` |
| You want it closed | `Breakwater.exe --exit` |

Settings and the error log are in `%LOCALAPPDATA%\Breakwater`. The log never holds window titles, file names or device numbers. More in [RECOVERY.md](docs/RECOVERY.md).

## Known limits

- **Tested on one PC:** a single 1920×1080 display at 125%, 144 Hz. More displays, other scaling and high contrast are untested.
- **Headsets:** arrival cards were tested with simulated events, not with a real headset.
- **Not tried live:** switching Wi-Fi and Bluetooth, brightness, per-app volume, and the real sleep, restart, shut down and sign out.
- **Smoothness:** on a quiet PC, 95% of frames while sweeping the dock arrive within 7.0 ms, which matches a 144 Hz screen. When other programs are busy it can fall to 14 to 28 ms.
- **Sharing with a phone (Drop) is off.** A phone's browser needs a certificate it trusts, which takes an app or a public address. The page says so and nothing listens on your network.
- **Google and Outlook calendars** cannot be connected yet: Breakwater is not registered with either service.
- **Malay** does not cover the Settings window and the top bar.
- **Game mode** shows processor, graphics and memory use. Windows offers no frame rate or temperature.
- **Not available:** phone calls, download progress, other apps' notifications and translation. Nothing on this PC supplies them to Breakwater, so it does not pretend to have them.
- **Changing the default speaker** opens Windows Settings.
- **AirPods animation:** Apple's own is not included. AirPods Pro (first and second generation) turn as a model drawn for Breakwater by `tools/pods.py`; footage or photos you supply come first. Other devices show a symbol.
- **Glass** blurs what is behind it but does not bend it, which would need constant screen capture.

What was and was not checked is listed row by row for [version 11](docs/evidence/v11-acceptance.csv) and [version 10](docs/evidence/acceptance.csv). Measurements are in [CAPABILITIES.md](docs/CAPABILITIES.md).

## Build it yourself

You need the .NET 10 SDK and a POSIX shell such as Git Bash. The scripts use the `dotnet` on your PATH. Set `DOTNET` or `NUGET_PACKAGES` to use another SDK or package folder; if `D:\Caches` exists, those are looked for there first.

| To | Run |
| --- | --- |
| Build | `sh tools/build.sh` |
| Make the portable zip in `dist/` | `sh tools/package.sh` |
| Check the logic | `Breakwater.exe --selftest` |
| Measure this PC | `Breakwater.exe --probe`, adding `--stress` to open every panel 20 times |

The live checks in `tools/` move the real pointer and press real controls, then put them back.

| Folder | Holds |
| --- | --- |
| `src/Breakwater` | The app: C#, WPF and Windows composition |
| `tools` | Build, packaging, install and live checks |
| `docs` | Recovery, changes, measurements and pictures |
| `design` | The original design package and specifications |

Changes are listed in [CHANGELOG.md](docs/CHANGELOG.md).

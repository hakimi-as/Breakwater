# Changes

## 11.0.3

- Presentation also hides the audio device in the desktop widgets, on the Audio and Game mode pages and when one connects, and the song and the note in what a screen reader says.
- In high contrast the notch has a white outline, open and at rest.

## 11.0.2

- Prayer times for the new year are fetched in the last week of December, so the next prayer is known after Isyak on 31 December.
- Prayer reminders come even if nothing has shown the prayer times since Breakwater started.

## 11.0.1

- The slim notch no longer takes clicks meant for the window below. Rest the pointer on it to open it; a click passes through, and a dragged file can still be dropped on it. The top bar no longer wakes over the notch.
- With several displays, a taskbar comes back when Breakwater leaves its screen, and a preview in Settings no longer hides one.
- After Alt+Tab from a game that started Game mode by itself, the dock and top bar are there again. Game mode started by hand still keeps the screen.
- Presentation also hides names in Search, Start, Control Center, the player, audio devices and window previews.
- A workspace that follows the app in front no longer replaces what Undo would undo.
- Headset battery is read again when it is shown and over a minute old.
- Product models and turntables load without holding up the screen, and photos turn in the order of their numbers.
- Media buttons follow the player's current session when a browser closes one and opens another.
- Rewind brings back the exact rules of the dock and the top bar.
- `--safe` also works while Breakwater is running.
- A capture that cannot be saved leaves no broken file, and the alert list stays at twelve during a game.

## 11.0.0

- Adaptive dock, now the default for a new install: the whole dock, top bar and notch on the desktop; a thin handle and a slim notch while an app is open. Move to the handle and the dock opens over the app, which never changes size. An existing choice is kept; pick Adaptive in Settings, Desktop.
- Under a full-screen game, film or presentation all of it disappears on that screen, edges and messages included, and comes back afterwards.
- Right-clicking the Windows logo on the dock, or pressing Up on it, opens the Windows 11 options, from Installed apps to Shut down or sign out. Clicking it still opens Start.
- The notch opens on Home: music, two tiles you choose and a focus timer, in six workspaces.
- 15 widgets can be pulled onto the desktop and dropped back.
- Now playing as a cover, record, cassette or lyrics.
- Commands in the notch and in Search.
- Screen capture with marks and text reading, game mode, Standby, Studio, a day planner, clocks with a countdown, and a photo frame.
- App groups in Start.
- Short and long breaks, a stopwatch, and a timer that survives a restart.
- Malay for the notch, widgets and Start.

Not working yet: Drop to and from a phone, and Google and Outlook calendars. Both pages say why.

Settings from version 10 are read as they are. The first change keeps a copy as `settings.json.v10`. The version 10 notch is one switch away in Settings, Home and widgets.

## 10.0.1

- Notepad and other packaged apps no longer appear twice in the dock. Their windows join the pinned icon.
- A settings or notes file that cannot be read is kept as a `.damaged` file, and Breakwater says so. Before, the second save erased it.
- Low cards and notices no longer show a faint box below them.
- System.Management updated to 10.0.16.

## 10.0.0 Eclipse

- Start has pinned, all and recent apps, your account and a power menu.
- The top bar has menus, status icons and a notch with music, tasks, weather, prayer times, files, devices, a timer, notes, clips and tools.
- The dock can float, keep its own space, hide when a window is maximized, or always hide.
- Devices are matched by their Windows identity, and Settings, Devices shows why a card did or did not appear.
- Presentation scene.

Fixed:
- Dragging a settings slider no longer rebuilds the dock and bar or moves your windows.
- Maximized windows keep the right space after the dock's size or hiding changes.

Settings from version 8 are read as they are. The first start keeps a copy as `settings.json.v8`.

## 8.0.0 Tide

First native Windows version: glass dock, top bar, Start, search, Control Center, audio devices, workspaces with Rewind, calendar, focus timer, mini player, file shelf and settings. Links to Pebblewick and Volt when builds with the link are running.

Breakwater replaces the Windows taskbar by default. A guard program brings the taskbar back if Breakwater ends in any way.

Fixed during testing:
- An empty clip shape crashed the Windows compositor. Every shape now has an outline before it is used, and Breakwater closes if the compositor restarts.
- The fold animation never ended, which kept drawing and stopped later folds.
- Control Center settled into one slab instead of separate tiles.
- File Explorer appeared twice.
- Rewind moved snapped windows to where they were before snapping. It now records where they are and leaves unmoved ones alone.
- Rewind brings back the dock's hiding and the scene as well as the finish.
- The Gaming scene uses solid glass, as it says.
- Switches did nothing when flipped by Narrator.
- Keeping space for the dock made Breakwater rebuild itself without end.

# Getting your desktop back

Breakwater takes the Windows taskbar off the screen while it runs, but never closes Explorer. A small second program, `BreakwaterGuard.exe`, waits for Breakwater to end and puts the taskbar back, including after a crash or End task.

| Problem | Do this |
| --- | --- |
| You want it gone for now | Tray icon, Exit. Or run `Breakwater.exe --exit` |
| The taskbar is still missing after both programs were ended | Run `Breakwater.exe --restore`. Starting Breakwater again also puts it back |
| It misbehaves after a settings change | Run `Breakwater.exe --safe`, whether or not it is running: the Windows taskbar back, a fixed top bar, no auto-hide, no shortcuts, one display. If Breakwater no longer answers, end it first. These changes are saved, so set them back in Settings afterwards |
| You can't reach anything | Ctrl+Shift+Esc, end Breakwater.exe, then run `--restore` |
| The screen flickers and Breakwater closes | Windows' compositor restarted. Breakwater closes itself so it cannot repeat. The time is in `breakwater.log` |

Settings, layouts and the log are in `%LOCALAPPDATA%\Breakwater`. The log holds no window titles, file names or device numbers.

If a settings or notes file cannot be read, Breakwater starts with the last good copy, or fresh if there is none, and keeps the unreadable file beside it with `.damaged` at the end.

To go back to version 8: exit Breakwater, rename `settings.json.v8` to `settings.json` in that folder, and install the version 8 build.

To go back to version 10: exit Breakwater, rename `settings.json.v10` to `settings.json` in that folder, and install the version 10 build. To keep version 11 with the old notch, turn off **Home with live widgets** in Settings, Home and widgets.

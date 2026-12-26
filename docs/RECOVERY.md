# Getting your desktop back

Breakwater never replaces Explorer and never hides the Windows taskbar by force. The taskbar only tucks away if you turn that on, using Windows' own auto-hide.

| Problem | Do this |
| --- | --- |
| You want it gone for now | Tray icon, Exit. Or run `Breakwater.exe --exit` |
| The taskbar stays tucked away after a crash | Run `Breakwater.exe --restore`. Starting Breakwater again also puts it back |
| It misbehaves after a settings change | Run `Breakwater.exe --safe`: no auto-hide, no reserved space, no shortcuts, one display |
| You can't reach anything | Ctrl+Shift+Esc, end Breakwater.exe, then run `--restore` |
| The screen flickers and Breakwater closes | Windows' compositor restarted. Breakwater closes itself so it cannot repeat. The time is in `breakwater.log` |

Settings, layouts and the log are in `%LOCALAPPDATA%\Breakwater`. The log holds no window titles, file names or device numbers.

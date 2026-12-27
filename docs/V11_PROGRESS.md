# Version 11: where it stands

All phases of the package are built. `docs/evidence/v11-acceptance.csv` has one row for each acceptance check, with what was done and what was not.

| Part | Code |
| --- | --- |
| Settings, workspaces, commands | Settings.cs, Boards.cs |
| Home and pages | Home.cs, Home2.cs, Tiles.cs |
| Desktop widgets | Widgets.cs |
| Capture | Shot.cs |
| Drop, rules only | Share.cs |
| Game mode and Standby | Game.cs |
| Planner | Planner.cs |
| Malay | Lang.cs, assets/ms.txt |
| Tests | Checks11.cs, Checks11b.cs |

## Adaptive dock

Option 6 of the dock comparison, added after the package. Checked live: resting, near, opening, icons, closing, the bare desktop, a borderless full-screen window, and a pet standing in front. Not checked: a game that owns the display outright, a second monitor, and a touch screen. Volt and Pebblewick hide or pause under full screen by themselves; Volt does not go behind windows while an app is open, which would be a change to Volt.

## Waiting for a decision or for hardware

1. **Drop**: how a phone should trust this PC. A companion app, a public address with a certificate, or leaving it out. `IDropTransport` in Share.cs is where it plugs in.
2. **Calendars**: a client id from Google and from Microsoft. `ICalendar` in Planner.cs is where they plug in.
3. **Other apps' notifications**: needs Breakwater as an MSIX package.
4. A second monitor, a real headset, a touch screen, and a test PC for restarting Explorer.

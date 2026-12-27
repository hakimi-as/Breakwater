# Eclipse progress

Branch `eclipse`, cut from `697be5c`.

| Stage | State |
| --- | --- |
| 0 Baseline and counters | Done. 38/38 before any change; slider drags in `evidence/slider-drag-before.md` |
| 1 Start, account, power | Done. `Start.cs`, `Power.cs`, `Checks.cs`. Seen live with the dry dispatcher |
| 2 Settings flicker, edges, maximized | Done. Before and after in `evidence/slider-drag-*.md` |
| 3 Devices | Done. `Devices.cs`, cards in the notch, diagnostics under Settings > Devices. No real headset has been connected during tests |
| 4 Rail, notch, activities, dock | Done. `Notch.cs`, `Pages.cs`, `Activity.cs`, `Menus.cs`. Seen live in all four styles |
| 5 Windows pages | `Daily.cs`. Seen live: weather, prayer, tasks, files. Gaps: calls, transfers, Windows notifications, translation |
| 6 Companions, seven profiles | Presentation added; Volt visit offered over the existing protocol |
| 7 58 rows, traces, evidence | Done. `evidence/acceptance.csv`; 12 traces are in the self-test |

Rules: the real power calls exist only in a run without `--data`, `--probe`, `--drag` or `--selftest`.
Test: `sh tools/build.sh`, `Breakwater --selftest`, `sh tools/live.sh <folder> "<steps>"` (press controls by name with `i Name`; keys are sent only while Breakwater is in front).

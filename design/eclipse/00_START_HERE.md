# Breakwater V10  /  Eclipse
## Approved native Windows implementation handoff

**Start with the Windows tile and the full Start menu.** Then fix settings flicker, the gap under maximized apps and the missing connected-headset preview. These are release blockers. Continue through the entire approved desktop. The first working slice alone does not complete this brief.

Open **INDEX.html** after extracting the full folder. For Claude Code, open the existing [Breakwater checkout](https://github.com/hakimi-as/Breakwater), provide the extracted folder as a readable reference directory, then paste **CLAUDE_PROMPT.txt**. Keep references outside normal project build inputs. If Claude already has the repository, this archive is the only design handoff it needs. No Windows source checkout or built app is bundled.

### Authority and efficient reading

1. Read this page and the relevant spec before each phase. The approved reference is **design/Breakwater_Eclipse.html**. Open it locally, never dump its 15 MB of inline assets into chat. Read the smaller **reference/preview.js** and **reference/preview.css** excerpts as needed. The unmodified HTML is the executable browser reference. The JS reading copy excludes the embedded artwork.
2. **spec/** governs production behavior, safety, edge cases and features abbreviated in the prototype. **design/states/**, **motion/** and **reference/tokens.json** govern visual fidelity. Still images use a sample profile. Desktop capture size is 1440 × 900 DIPs for the crops. The mobile recording demonstrates touch and readability. Build the Windows desktop experience.
3. The user's existing repository, stored preferences, live Windows signals and companion capabilities govern actual services and migration. File names and observations at commit 697be5c are earlier investigation notes. The current remote branch could not be independently verified while assembling this package. Inspect the user's live revision and document differences. Do not apply the historical code blindly.
4. Eclipse supersedes previous Tide and Aurora placements. Windows Start appears once in the bottom dock. No Breakwater wordmark on the top bar. The default attached notch owns live activities. A separate secondary bubble is intentional. No duplicate standalone device banner, second player or permanent Focus capsule. The original app icons, native tray recovery, taskbar guard, Pebblewick and Volt remain.

### Delivery sequence

| Stage | Read and implement | Exit evidence |
| --- | --- | --- |
| 0 | tests/REVIEW.md and the actual project documentation | Existing branch, working tree, baseline build, regression traces, viable recovery |
| 1 | spec/01_START.md and stills 01–11 | Start, account, search, Power, safe cancellation and mocked dispatch in the native app |
| 2 | spec/02_SETTINGS.md | Stable live preview, independent rail/dock reservation and maximized/fullscreen behavior |
| 3 | spec/03_DEVICES.md and fixtures | Reliable closed-panel detection and route identity first, verified artwork second |
| 4 | spec/04_SURFACES.md and reference/tokens.json | Dock, glass, rail, four notch modes, split activities, interruption and motion parity |
| 5 | spec/05_WINDOWS.md and spec/07_FEATURES.md | Every command connected, capability-aware controls, real data, local tools, settings and privacy |
| 6 | spec/06_COMPANIONS.md and fixtures/bridge.json | Compatible integration, seven profiles, Rewind and safe absence behavior |
| 7 | tests/acceptance.csv, tests/replay.json and tests/REVIEW.md | Regression suite, actual Windows evidence, build and rollback instructions, explicit remaining gaps |

Work in reviewable increments. Test throughout. Continue without asking for routine phase approvals. If context runs short, save a compact progress note with the exact branch, tests run, checklist IDs, blockers and next executable step. Resume from that note on the next session.

### Reference map

- **design/** contains the approved self-contained prototype, desktop image and 32 state references. T starts the tour, D opens the audio list, W opens Workspaces. Try the bottom Windows button first. The browser simulates power and uses some Windows settings links. The demo cannot fix the installed application.
- **reference/** includes the final JS and CSS reading copies, markup, vector path data, colours, motion, workspace and tour data. In tokens.json a five-value easing array is [duration in ms, x1, y1, x2, y2]. Profile tuples are [name, subtitle, wallpaper index, finish index, Volt visibility, sample app indices]. Replace sample IDs with the user's own settings. jobs.json strings and tour.json timing are demonstration data.
- **fixtures/** includes the 72-frame original fictional Tide One rotation, an intentionally unbound device catalog and local message examples. These are development inputs. No Apple footage or commercial manufacturer asset pack is supplied.
- **tools/** contains optional offline utilities. Run python tools/export_art.py from the package root for the embedded reference scenes, boat and Volt atlas in a new exported-reference folder. This does not extract third-party app icons. The trusted local clip workflow is in spec/03_DEVICES.md. Do not ship the utilities as runtime dependencies.
- **tests/** provides reproducible expectations and a blank Windows result ledger. The browser references were reviewed separately. No native implementation or physical device was tested in this package.
- **SHA256SUMS.txt** covers every other file. Run python tools/verify.py from the extracted root for an offline integrity and content check. It requires only Python 3's standard library and makes no system changes.

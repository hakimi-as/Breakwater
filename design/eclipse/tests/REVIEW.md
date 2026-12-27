# Windows evidence and sign-off

Use acceptance.csv as a living checklist. The order column marks the first work to tackle. Every row stays in scope. Record Passed, Failed, Blocked or Unrun and link actual evidence. Add one row per additional regression. The cases in replay.json are inputs and expectations for the project's test framework. They are deliberately independent of UI libraries. No native tests have run as part of this design handoff.

## Before implementation

- Record branch, commit, working changes, existing build/test commands and current build status. Read project guidance, projects, CI and recovery paths. Follow the actual desktop stack. Preserve concurrent edits. Use the currently checked-out version, never reset it to an older hash.
- Reproduce the missing Power control, preview flicker, visible band under Chrome and missing headset card. Record a short privacy-safe baseline. If no longer present, prove it and keep regression coverage. Avoid rewriting working code to match an outdated filename.
- Log OS version, GPU and driver, refresh, DPI, monitor geometry, packaging, capability grants and what is simulated. Do not log private text or hardware identifiers. Use consented test profiles. Do not collect credentials or clipboard payloads.

## Native verification

Run deterministic reducer tests against replay.json plus UI Automation checks of the real panels with an injected fake power dispatcher. Prevent real power dispatch in CI, tours, screenshots, automation and stress runs. Exercise actual hardware and system-changing operations only where explicitly authorized in a supervised session. Never perform unattended sleep, shutdown, restart, sign-out, radio changes or live-call actions. Mark unavailable hardware and manual power tests separately.

Use a warmed trace at 60, 120 and 144 Hz where available. Compare rendered p95 against 16.67, 8.33 and 6.94 ms respectively. Target at least 99% of sweep frames on time, response by the next frame and no repeat allocation spikes. Capture unfiltered measurements, environment and known outliers. Record cold and warm event-to-first-text and event-to-first-media separately. No idle render loop on settled surfaces. Suspend offscreen animations and retained thumbnails. Probe per-monitor DPI, mixed refresh displays, Windows text scaling, touch, keyboard, Narrator, reduced motion, reduced transparency, battery saver, disconnect, sleep/wake and Explorer restart.

At 1920 × 1080 and 125% with Chrome maximized, drag Size 100 → 79 → 100 for ten seconds, then Gap, Magnification, Corner, Tint and Clarity. Record separate before/after counts for frame dispatch, HWND identity changes, shell rebuilds, AppBar add/remove/set, guard starts, taskbar calls, shadow rebuilds, raster decodes and lost capture. Show the baseline and patch under identical conditions. Compare actual work areas and click-through zones. Refer to spec/02_SETTINGS.md for the zero-change conditions.

## Required return from Claude

1. Actual root causes with current file names, changed files and scoped diff summary.
2. Exact restore, build, test, run, install, safe-start and rollback commands used. Describe migration and how to return to the prior taskbar. No publication implied.
3. Filled checklist, adapter matrix, before/after counters and any provider, monitor, media, hardware or live checks outstanding. A Settings shortcut is a fallback, not a successful direct write.
4. Native evidence of Start → Power → Restart → Cancel and Account → Sign out → Cancel, settings scrub, maximized and fullscreen behavior, device available versus default, correct art and unknown fallback, split timer, call interruption, companions, Rewind and recovery. Use authorized test data.
5. List confirmed model, variant, source, poster, supported controls and rights status per device asset. Count identity, card visibility and correct artwork separately. Never report universal model coverage from a demo.

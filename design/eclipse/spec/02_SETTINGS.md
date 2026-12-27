# 02  /  Settings flicker and maximized windows

**Engineering handoff for Claude**  
Reviewed the Windows C# / WPF implementation in [hakimi-as/Breakwater, commit 697be5c](https://github.com/hakimi-as/Breakwater/tree/697be5cf44f465b91798f70d94bf60bd53d9ee5a). Re-check the current branch before editing. Keep any work that has landed since this revision.

## 1. Fix live previews first

At rest, Breakwater should feel attached to the display. When I drag Size, the dock should expand from its centre while its bottom gap stays fixed. When I drag Gap, the dock should move vertically as a single object. The top bar, other apps, focus, wallpaper and player should remain steady. A slider change must never look like a fresh launch.

### What the earlier source review found at 697be5c

| File under src/Breakwater | Finding |
| --- | --- |
| [Ui.cs, line 104](https://github.com/hakimi-as/Breakwater/blob/697be5cf44f465b91798f70d94bf60bd53d9ee5a/src/Breakwater/Ui.cs#L104) and [SettingsWindow.cs, line 37](https://github.com/hakimi-as/Breakwater/blob/697be5cf44f465b91798f70d94bf60bd53d9ee5a/src/Breakwater/SettingsWindow.cs#L37) | Each slider ValueChanged calls Store.Preview. Gap rounds to an integer, so repeated inputs can also emit the same effective value. |
| [Settings.cs, lines 94–105](https://github.com/hakimi-as/Breakwater/blob/697be5cf44f465b91798f70d94bf60bd53d9ee5a/src/Breakwater/Settings.cs#L94-L105) | Preview raises Changed synchronously. Apply writes the new settings without raising Changed. Cancel, Undo and direct Set have different notification behavior. |
| [Shell.cs, lines 187–200](https://github.com/hakimi-as/Breakwater/blob/697be5cf44f465b91798f70d94bf60bd53d9ee5a/src/Breakwater/Shell.cs#L187-L200) and [221–226](https://github.com/hakimi-as/Breakwater/blob/697be5cf44f465b91798f70d94bf60bd53d9ee5a/src/Breakwater/Shell.cs#L221-L226) | OnStore calls Taskbar.Hide or Restore on every change. With ReserveSpace enabled, Shape includes Size + Gap. Each changed sum calls Screens, which drops the shared device reference, disposes panels, reservations, docks and rails, then recreates them. The sum mixes unrelated units and can also conceal two offsetting changes. |
| [DockBar.cs, lines 41–65](https://github.com/hakimi-as/Breakwater/blob/697be5cf44f465b91798f70d94bf60bd53d9ee5a/src/Breakwater/DockBar.cs#L41-L65) | A new dock starts with slide.Snap(1.25). Recreating it during a drag can repeatedly restart the entrance animation. |
| [DockBar.cs, lines 84–92](https://github.com/hakimi-as/Breakwater/blob/697be5cf44f465b91798f70d94bf60bd53d9ee5a/src/Breakwater/DockBar.cs#L84-L92) and [Glass.cs, lines 149–156](https://github.com/hakimi-as/Breakwater/blob/697be5cf44f465b91798f70d94bf60bd53d9ee5a/src/Breakwater/Glass.cs#L149-L156) | Other controls still take a broad refresh path. It can regenerate CPU shadow pixels and reapply materials even if neither changed. This is a separate source of work to measure. |

The historical review traced this rebuild path. Reproduce on the live branch before assigning a cause. Its exact contribution to the observed flashes still needs a live trace. A static screenshot cannot establish which window blinked. Do not infer that all controls share the same cause.

### Required changes

1. **Separate preview from commit.** Keep a committed settings snapshot and an editable snapshot. Publish an explicit change kind and changed fields or equivalent typed events. Coalesce visual edits to the latest values once per compositor frame. Keep numeric text, keyboard input and pointer capture responsive. Ignore equivalent effective values. Invalidate pending callbacks on Apply, Cancel, Undo, Reset and close, so late work cannot overwrite the final state.
2. **Retain the surfaces.** Remove Size and Gap from the structural rebuild decision. Use the existing fixed-height dock host. Update the bed, hit region, anchors, icons, labels, player and Volt geometry in place. Preserve window handles, spring state, fan ownership, focus, current media position and hover state. Keep the last valid icon brush visible until its replacement is ready. Avoid a global debounce that still destroys the desktop after dragging stops.
3. **Make size changes cheap.** During the drag scale the cached larger icon. On settle refresh the resting and magnified rasters only for effective pixel-size changes. Key both by icon revision, DPI and raster dimensions. Recheck the required large raster when magnification alone changes. Reject stale completions after resizing, unpinning or replacing a tile. Cache shadow output by geometry, scale and style. Avoid new CPU shadow bitmaps on every tick.
4. **Update only relevant fields.** Magnification, contour and indicators should wake the dock. Gap changes layout. Tint and clarity update material parameters. Size and corner can affect shadows. Skip pin reconciliation, media updates, companion process checks and taskbar visibility changes for unrelated edits. Keep Explorer restart recovery, the existing guard and explicit tray peek working.
5. **Keep Windows work area stable throughout preview.** Track the committed bottom reservation per display. Apply must explicitly reconcile the final physical height once even though Store.Apply at that revision emitted no Changed event. Keep Cancel and Escape at the previous reservation. Restore the previous committed height on Undo only if it differs. Direct changes from tray, Rewind and scenes must stay coherent when a settings draft is open.
6. **Reuse registered AppBars.** For a changed reserved height, calculate the final pixel rectangle using the resting bed height, committed gap, existing allowance and monitor scale. Query and set the new position on the existing registration. Reconcile returned bounds, the feet map, input placement and Volt's perch. Skip equal results. Handle the registered callback on the appropriate HWND, coalesce external changes and guard against responding recursively to self-generated position notifications. Keep full teardown for genuine display or device changes where required.
7. **Distinguish structural controls.** Apply taskbar replacement, monitor scope and work-area policy once at commit. Explain in the settings footer that Windows layout changes take effect on Apply. Keep the separate immediate sign-in option explicit. Never remove the guard or suppress Windows recovery messages to hide flicker.

See Microsoft's [AppBar positioning](https://learn.microsoft.com/en-us/windows/win32/shell/abm-setpos) and [position-change notifications](https://learn.microsoft.com/en-us/windows/win32/shell/abn-poschanged).

## 2. Separate the two screen edges

The screenshot with maximized Chrome shows a horizontal band of Pebblewick below the browser. The floating dock only occupies the centre of that band. At 1920 × 1080 and 125% scaling, a 100% size, 7-unit gap and the existing allowance predict roughly 100 physical pixels reserved at the bottom. That matches the screenshot. Windows reserves a rectangle across the edge. Making the glass more transparent cannot remove that reservation.

At that revision the single ReserveSpace option governs both edges in Shell.Build. Disabling it also changes DockBar.ShouldTuck and Rail.Settle. It cannot express “keep the top bar and float the dock over Chrome”. Desktop.Maximized included maximized windows in the background. An unrelated maximized window can therefore change visibility even when working elsewhere.

### Proposed desktop settings

Keep the current saved behavior on upgrade. Add controls for the following choices. I recommend trying Float over windows first. Keep it optional.

| Control | Behavior |
| --- | --- |
| Top bar → Keep visible | Reserve only the top rail's height. Maximized tabs and window controls stay reachable. |
| Dock → Float over windows | Keep the dock visible over maximized content without a permanent lower strip. Use the existing glass against the real window. Keep the area outside the dock click-through. |
| Dock → Hide when maximized | Use the same bottom geometry with zero reservation. Retract the dock on the affected display and reveal it on deliberate edge dwell. Do not collapse the top bar. |
| Dock → Keep space | Keep the existing bottom reservation. This remains useful when an application has controls along its lower edge. |
| Dock → Always auto-hide | Release the bottom reservation and reveal on deliberate arrival. Preserve keyboard access. |

Handle fullscreen separately from maximized state. A game or an F11 browser should take its display without overlays. Verify the existing fullscreen classifier in Apps.cs when the work area is equal to monitor bounds. Use the front eligible app per screen for intelligent hiding and remember it when a Breakwater surface temporarily takes focus. Give menus, drag operations, keyboard focus and dock interactions a visibility hold. Keep Volt's perch and the detached player consistent with actual dock visibility. Prevent a hidden dock leaving behind a hit region or a floating companion tied to a stale perch.

Limit the visual changes to the affected behavior. Preserve the user's original application icons, motion, glass finishes and Pebblewick. Do not reset settings or change the current scene during a preview.

## 3. Verify the fix on Windows

1. Start with the existing profile at 1920 × 1080, 125% scale, taskbar replacement on, ReserveSpace on and AutoHide off. Keep Chrome maximized in the background. Open Settings and drag Size from 100% through 79% and back repeatedly for ten seconds. Repeat for Gap, Magnification, Corner, Tint and Clarity. Include the mouse wheel, keyboard arrows and a rapid direction reversal.
2. Add temporary counters for Screens, Clear, Build, DropDevice, Taskbar.Hide and Restore, AppBar add, remove and set-position calls, shadow generation, icon rasterization and preview dispatch. Record dock and rail HWNDs, foreground window identity, work-area bounds and frame durations before and after. Avoid collecting window titles.
3. During an ordinary slider drag require **zero** shell rebuilds, registration churn, work-area changes, guard restarts or lost pointer capture. Dock and rail handles must be stable. No slide-in, blank icons, disappearing panels, visible taskbar flash, whole-window resize or unexpected focus jump. No replay of stale values after the last input.
4. Apply a genuinely different height. Allow one effective bottom layout change per affected display. Verify no additional top layout change. Apply a different magnification only and expect zero reservation changes. Try Cancel, Escape, title-bar Close, Reset then Cancel, Apply then Undo, and a tray change during a staged edit. Restart and check persistence.
5. Compare the four dock modes with Chrome maximized, restored, minimized and in F11. Verify desktop clicks outside the dock, bottom controls, Volt perches, Now Playing, the main tray and taskbar restoration on exit. Repeat at 100%, 150% and on a secondary display if available.
6. Run the repository's build and self-tests. Add logic tests for preview and commit categorization, equal rounded values, independent edge policy, migration, unchanged reservations and stale callback rejection. Report Windows visual results separately from passing logic tests. If flashing persists with stable handles, isolate the Settings background material and rendering load in a diagnostic build before changing visual design.

**Deliver back** the smallest reviewable change, the before-and-after counter results, captured Windows behavior, and a list of anything that still needs hardware or another monitor. Do not report an unperformed live check as passed.



## Eclipse additions

The top reservation belongs to the rail alone. Keep its collapsed height independent of notch mode, current activity count and expanded height. Opening music, a 500-DIP settings page, Power or a device preview changes no AppBar. Assign each settings draft a revision. Merge external changes for clean fields and preserve dirty fields until explicit resolution. Reset edits the draft. Cancel or window close drops it. Apply atomically persists the final model then reconciles once. Undo after Apply restores the last committed snapshot including edge policy. On an I/O failure keep the last good persisted state and allow Retry. Test writes arriving in reverse order and a monitor disappearing during preview.

Carry forward Dock, Glass, Motion, Pinned apps, Desktop, Companions and About. Add Notch and Devices as discoverable settings sections. Keep the native Reset, Undo, Cancel and Apply footer even where the HTML depicts an abbreviated settings surface. The approved demo is intentionally lighter than this native settings requirement. Keep the existing user's saved modes on upgrade. For a clean install preview, use the visible rail with Float, and ask before hiding the Windows taskbar.

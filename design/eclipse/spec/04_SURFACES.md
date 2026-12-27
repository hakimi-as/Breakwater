# 04  /  Eclipse visual and interaction specification

## Review in this order

Run design/Breakwater_Eclipse.html in a desktop browser. T plays the silent tour. Press Escape to stop. Click Windows in the bottom dock and inspect Account and Power. Review states 01–11 before any visual changes. Play motion/Eclipse_Desktop.mp4 at 1× and slow the transition to inspect its edges. Use the mobile recording to see content at a larger relative size. Desktop is the native target. Capture at the same logical size as the preview before comparing. Ignore the sample clock and illustration details when overlaying images.

| Layer | Production rule |
| --- | --- |
| Desktop | Leave the user's wallpaper and app icons alone. The star field and eclipse are optional art. Their colours must never be baked into glass. |
| Rail | Top aligned and visually quiet. Small white vector glyphs and current-app menus. No persistent product branding. Keep the app name, clock and text baselines steady. |
| Notch | Default anchored to the top centre with concave shoulders and rounded lower corners. It expands symmetrically and down. The rail and desktop keep their positions. |
| Dock | Floating translucent bed, contour, running indicators, original app images, restrained shadows, crisp rim. Windows first, apps and stacks in the middle, separate Recycle Bin last. |
| Overlays | One explicit interaction owner at a time per screen. A passive arrival, tour or timeout cannot steal an active editor, menu, drag, focus target or confirmation. |
| Companion | Volt uses native pixel art, correct integer scaling and the existing project. Companions yield to all actionable UI. |

## Motion and materials

Use reference/tokens.json in DIPs, with spring time measured in seconds. Scale once for each display. Animate transform, clipping path and opacity on the retained surface. Interpolate from the actual in-flight pose. Preserve velocity when interrupted. Use the same timebase for bed, edge, icon centres and input regions. Do not rerender large text as a stretched bitmap. Settle to whole physical pixels. Keep the backdrop behind the sharp icon and text planes. Apply a subtle edge highlight and an underside shadow, with the approved finish retained across all panels. Use the supported native compositor first, then a measured translucent or solid fallback. Avoid continuous capture, scrolling wallpaper snapshots, and stacked live blur passes.

Material order is backing shadow, backdrop, tint, internal glint, fine rim, foreground. Glass finish choices are Silk, Crystal, Obsidian, Frost, Lagoon, Cobalt, Rose and Ember. Read reference/finishes.json tuples as name, bed, surface, accent, shadow hue and blur hint. Eight-digit CSS colours use RRGGBBAA. Convert to the native channel order explicitly. Probe contrast against light, patterned and dark backgrounds. Honor high contrast, reduced transparency and Windows reduced motion. Under reduced motion use instant placement or short fades, no magnification, ripple, turntable autoplay or animated flight. Give keyboard users a static route to every action.

## Dock under the pointer

1. Use the actual ordered, visible tile list. Measure pointer distance in resting pitch units. Weight each tile by (1 + cos(π × clamp(distance / 2.18, 0, 1))) / 2. Scale by 1 + magnification × weight × engagement. At the 69% reference peak the centre icon reaches 1.69×.
2. Recompute the cumulative widths, including separators, and compensate the centre so the target stays under the cursor. The prototype uses four small pivot corrections. Clamp to the available width and preserve the pointer anchor. Provide overflow for too many pins. Keep the Windows tile accessible. No hit target follows a different coordinate space than its visual.
3. Advance engagement toward its target with a critically damped spring. The contour responds to the same field. Contour off leaves a straight bed with icon lift intact. At rest remove the special mesh. The hover label changes in place after initial dwell. Native file association, DPI and theme changes invalidate only the affected imagery.
4. Left click launches, restores or activates. A single focused window minimizes on the next click. Multiple windows open a fan, with direct access to current windows, native jump actions where available and close through ordinary app prompts. Shift-click requests another instance where supported. A dwell or context click opens previews. Keep a safe pointer path across the gap. Use keyboard arrows, Enter and Escape. Real thumbnails only while needed. Handle protected apps with title and icon.
5. Drag to reorder or group. Reject duplicate pins by stable identity. Preview the insertion point and commit once on release. Escape cancels and restores exact order. Long press Explorer opens a folder stack. Hover-during-drag may reveal a target window, but only an explicit drop transfers content. Use an identified session for per-app wheel volume. The remaining dock provides access to Control Center and Settings even when the top bar is hidden.
6. Window fold is a transient visual for supported windows. For external apps use only a permitted representation, remove it when done and respect OS timing. Never hide a real application and leave it invisible to fake an animation. Fall back to standard minimize and restore for privileged, protected, stale or unsupported targets.

## Four appearances

| Mode | At rest | Active | Open |
| --- | --- | --- | --- |
| Notch, default | Small attached black cap | Artwork or live indicator attached to the edge | Black surface with tangent shoulders, straight top, rounded bottom |
| Island | Floating quiet pill | Floating primary plus optional secondary | Fully rounded floating surface |
| Adaptive | Attached | Float temporarily for split, call or transfer | Attach to the top and grow into the page |
| Invisible | Visually absent | No automatic display | Explicit edge reveal, accessible menu or configured keyboard command |

The inactive cap is about 88 DIPs wide. Remove sample music when no live session exists. Hover for 330 ms to peek and leave for 390 ms to retract. Click or touch pins the interaction until dismissal. Avoid hover expansion when crossing between monitors. A quick click while peeking opens the selected destination without a close/reopen cycle. Swipe horizontally to cycle active compact items or chosen open pages. Drag down to open, drag up or use the lower handle to collapse. Wheel steps only when it does not belong to a slider or scrollable page. Captured drags, keyboard focus and text input hold the panel. Avoid conflicts with OS shortcuts. Escape dismisses one level. Hidden areas pass input through, including transparent corners. Never overlay a secure desktop.

## Activity routing

Represent each activity with a stable ID, revision, provider, display affinity, presentation state, expires-at time, user intent and sensitivity. Feed one reducer, not a chain of unrelated windows. Preserve lower-priority activity progress. On an ordinary desktop, explicit interaction wins, followed by calls, device changes, transfer, Focus, music, then ambient events. Prevent a high-frequency volume update starving a headset arrival. Keep at most one primary and one visible secondary. More exposes the remaining live activities.

| Event | Expected behavior |
| --- | --- |
| Start playing | Cover and restrained waveform appear. Opening the notch moves the same cover into the player before it settles. |
| Start Focus with music | Offer Keep music and timer visible. Primary recentres minus 21 DIPs as the timer emerges beside it. A short neck narrows to zero. Selecting either swaps focus without duplicating the clock. On completion merge the bubble back and recenter. |
| Incoming supported call | Keep the call and timer live. Use provider actions. If the user has enabled auto-pause, record session identity, playback state and a resume token. Resume only if this feature paused it and the user, provider and route have not changed. Do not resume media the user paused. |
| Headset during a call | Preserve call controls. Queue and reconcile the most recent relevant route change. A late decoder cannot restore an obsolete card. |
| Volume over transfer | Replace the visible transient, retain the transfer's ID, bytes and progress. Refresh from the provider on return. Do not restart downloads or invent completion when a timer expires. |
| Focus, presentation or fullscreen | Local Focus reduces nonessential prompts. Presentation hides sensitive content including names, previews and clipboard. True fullscreen relinquishes overlays on that monitor. Keep the previous layout and reconcile once on return. |
| Explicit Start / power / typing | Queue or badge changes quietly. A new event cannot select, dismiss or confirm a power action. Preserve the text selection and the active draft. |
| Motion interrupted | Cancel obsolete completions by generation. Rebase from the displayed frame. Expired items do not reappear after wake. |

## Reading the reference implementation

The JS and CSS exports contain earlier prototype code. Follow the active path. setup9 moves the Windows button to the dock, ready9 binds events, setupE installs the final skin. Use size, magnify and renderEdge for dock geometry. Use layout9, island9, activity9, expandedE, commandE, flightE and visitE for Eclipse. Old layout helpers, standalone top-right arrival cards, the old mini-player and the earlier tour are dormant. Only one activity surface may run. Translate the final interaction to the existing Windows stack.

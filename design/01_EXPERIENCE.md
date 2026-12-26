# 01  ·  Interaction and motion

## The first minute

Launch into a thin top rail and a single low, centered shelf. Start with Silk over the user's wallpaper. Only show in-product hints until the first interaction. Settings offers preview, Apply and Undo. Keep taskbar changes and startup opt-in. Check display scaling, Windows animation and transparency preferences, available monitors and companion connections before the first paint. Ask for additional access only with the related action.

On a 1280 × 720 desktop, aim for 40 px icons at rest, about 50 px pitch, a 61 px bed and a 12–16 px lower gap. The rail is approximately 30 px. Put Start and app actions left, live activity center, status, control center and calendar right. Keep the middle empty at rest. Remove lower priority names into overflow before reducing touch targets. Maintain a keyboard path to every collapsed action.

## The lens

1. Measure the cursor against fixed resting centers. In units of one slot, set d = abs(index − cursorIndex). Weight = (1 + cos(π × min(1, d / 2.22))) / 2. Scale = 1 + 0.69 × weight × proximity. Use proximity both for entry and retreat. Ignore the moving icon's transformed bounds when computing weight.
2. Accumulate expanded widths outward and compensate at the cursor so the selected target stays under the pointer. Keep vertical baselines stable. Expand the contour smoothly above the lens. The G comparison keeps straight glass available. Preserve the same hit target during press and release.
3. Separate shadows, backdrop, tint, rim, icons, indicators and captions. Sample the backdrop once. Use the contour distance gradient for an inward roll confined to the rim. One physical pixel catches the light on top. Use a softer bottom reflection and contact shadow. No global chromatic fringe. Never refract icons or type. Match the reference at rest and at maximum magnification.
4. Decode icons larger than their largest physical size. Snap the final resting position to the physical pixel grid. Allow subpixel travel while moving. Use linear light for tint and artwork colour interpolation. Check text contrast over a white window, patterned town and pure black. Strengthen the underlying scrim locally.
5. Allow live tuning of size, magnification, gap, corner radius, tint, clarity, edge, indicators, visibility, clip replay and monitor scope. Offer Silk, Crystal, Obsidian, Frost, Lagoon, Cobalt, Rose and Ember. Cancel restores the last committed values.

## Motion score

Use a compositor clock. Retarget from the current position and velocity. For normalized position x with target a, acceleration = ω²(a − x) − 2ζωv. Start the lens at ω 46 rad/s and ζ 0.93. Use an analytic solution or bounded integration steps of 1/120 second. Preserve velocity on reversal. Settle only when both error and velocity are small. Reset stale clocks after sleep. Measure the timing below on the installed app.

| Gesture | Target | Choreography |
| --- | --- | --- |
| Approach | 70–110 ms to feel engaged | Raise the rim with the closest icon. Neighbours follow one continuous field. |
| Release | 160–220 ms | Width and contour return together. No second bounce. |
| Press | 65–90 ms | Compress to 0.94 around the foot. One lift on launch. A delayed launch gets a quiet status dot. |
| Fan and menus | 280–360 ms | Grow a narrow glass neck from the anchor, widen the body, reveal the title then stagger previews by 26 ms. Retract the neck after the surface takes shape. |
| Activity and panels | 300–400 ms | Interpolate origin, extent, mask and radius on the same surface. Switch content near the midpoint without scaling letters. |
| Window fold | 400–480 ms | Pull the nearest edge toward its icon. Stagger 26 horizontal bands or a smooth mesh with continuous UVs. Reverse the same progress on restore. |
| Reduced motion | 0–100 ms | Fixed icons, opaque high contrast when requested, direct changes or short fades. Suppress idle movement, fold, automatic video and tour. |

The browser demonstrates a test window fold. For external apps, use a permitted transient representation only when it is available in time. Always honor the native minimize/restore outcome and avoid double animation. Fall back to a short dock acknowledgement. Never hold a real window invisible to finish an effect.

## Daily interactions

- Left-click opens a pinned app, restores a minimized window or activates a background one. Clicking the sole foreground window minimizes it. Multiple windows open the fan. Shift-click requests another instance where supported. Drag to reorder with a stable insertion gap. Drag onto a folder only after a deliberate dwell. Unpin never deletes an app or file.
- Right-click or dwell 320 ms to open the fan. Use a forgiving path from icon to thumbnails and 160 ms departure grace. Show real title, monitor and icon. Highlight on arrival, activate on click or Enter. Arrow keys move, Escape returns focus. Middle-click requests normal close and preserves save dialogs. Explicit drag to another monitor moves the selected window when supported. Show app actions and volume mixer below. A configurable switcher shortcut uses the same fan in MRU order. Leave Windows Alt+Tab alone.
- Click Start for pinned apps, folders, recent items if enabled and the shelf. Search runs deterministic local actions or launches an explicitly selected result. Ctrl K is preview-only unless assigned inside Breakwater. Preview ambiguous commands before execution. No shell evaluation of typed text.
- Drag files onto the shelf to stage references. Hovering an app while dragging raises its target. Release into a real target to let it negotiate the drop. Cancel returns everything to the shelf. Removing a reference leaves the original intact. Show unavailable files in place and ask before reopening a remote location.
- Open the calendar for the local date, optional granted notifications and Pebblewick Post. Distinguish clearing a local history entry from dismissing a Windows notification. No sample notices in release.

## One activity at a time

The central capsule belongs to the most relevant activity. An explicit user action wins, then active call, route change, transfer, focus, playback and companion events. Retain lower priority state and return to it on dismissal. Coalesce short reconnects. A swipe cycles active items, a downward drag expands, and pulling the player away detaches it. Flick toward the anchor to reattach. Never duplicate the player. Disable auto-expansion during fullscreen and screen sharing when detected or manually silenced.

During playback, echo one muted album colour inside the rim. Keep cover art sharp. Animate the waveform only when playback is confirmed. Scrub where supported, use the wheel over an app for its own verified session, and display the target by name. A call may show app mute only with an explicit provider. Downloads and transfer progress require actual byte counters.

Three finishing details make the parts feel connected. A short light travels from the volume control to the device card on a verified output change. A file drop prompts one curious Volt reaction. Rewind shows the previous layout as a ghost outline on hover before any window moves. None should delay the action or repeat continuously.


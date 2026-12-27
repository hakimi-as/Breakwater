# 06  /  Pebblewick, Volt and workspace continuity

## Ownership

Pebblewick is the town and weather authority. In the earlier reference, its Electron desktop/main.js and win32.js manage wallpaper behind the icons, including pause and visibility behavior. Its app/app.js contains simulation state. Keep the existing 7 am Post, tray behavior and primary display policy. Read from an adapter inside that app. Never depend on page globals or test hooks as a public interface. Do not start a second live wallpaper behind it.

Volt Studio Pet is the companion authority. Check src/main.js, workArea calculations, companion and brain, winapi and src/lanternwatch in the installed revision. Preserve its behavior and pixel atlas. Avoid starting another copy of Volt, the optional Lanternwatch realm and the legacy Python pet for the same role. Breakwater owns the shelf and offers perch geometry. Volt decides how to reach it. The HTML uses self-contained art for illustration only.

## Bridge contract

Inspect both existing companion adapters and their advertised protocol first. Reuse or extend compatible messages. The following names illustrate semantics. If a transport is missing, use a same-user, local-only named pipe per Windows session with an ACL for the owner, a protocol version and bounded JSON frames. Validate message types and lengths. Do not expose arbitrary file reads, process launches, code execution or network commands. Handshake with capabilities, send a state snapshot and then deltas. Include source, sequence, timestamp, version and correlation ID. Discard stale revisions. On reconnect send the latest snapshot without replaying old effects. Treat a missing app as unavailable and keep the dock usable.

| Sender | Message | Minimum payload and consumer |
| --- | --- | --- |
| Pebblewick | world.changed | Phase, weather, palette, primary display, paused. Breakwater interpolates glass. |
| Pebblewick | post.ready | Edition key and short title. Opening it requests the owner's existing Post window. One notice per local day. |
| Breakwater | dock.geometry | Monitor, revision, DPI, physical bounds, visible edge, exclusions and two safe landing points. Volt acknowledges its chosen point. |
| Breakwater | dock.event | A single semantic event such as file.staged, playback.started, focus.started or output.changed. No filenames, song titles or device identifiers are needed. |
| Volt | pet.state | Busy, sleeping, hidden, available or perched and monitor. Respect activity locks and user preferences. |
| Breakwater | scene.request | Named profile and allowed effects. Each companion replies with accepted, partial or unavailable. No simulation clock writes. |

Convert physical coordinates to Electron display units once per monitor. Keep negative origins. Reserve at most one stable perch on the outer shoulder. Avoid the magnification zone, tray, fullscreen and active window controls. If the pointer approaches, Volt looks first, then steps or hops to the other safe side. If neither side fits, it yields to the desktop. Use nearest-neighbour sampling at integer device-pixel scales. Avoid retargeting a jump every frame. Suppress duplicate events for at least 4 s and extra flourishes for 20 s.

## Living glass

Keep a manual finish authoritative. In Auto, sunrise warms only the rim to champagne, noon thins the tint, sunset adds amber, rain adds silver, a storm adds muted blue and midnight settles into obsidian. Transition over 1.2–2.4 seconds. No strobing. No weather API or location permission is needed if the town already knows its weather. When the feed pauses, retain the last stable colour, then return to the user's saved finish if disconnected. Volt may shelter under the edge in rain, read the morning Post, chase one audio pulse, or sleep during focus. Never wake a busy pet for ambience.

## Scenes and Rewind

| Scene | Presentation | Optional actions after setup |
| --- | --- | --- |
| Studio | Silk, visible dock, quiet perch | Arrange editor, browser and terminal on saved screens. |
| Cinema | Obsidian, auto-hide, no pet interruptions | Bring the selected player forward. Restore on leaving fullscreen if requested. |
| Gaming | Opaque low-cost glass and no polling animations | Suspend overlays and optional companion effects on the game monitor. |
| Focus | Lagoon, 25-minute capsule and sleeping Volt | Hide nonessential local notices, retain calls and explicit controls. |
| After Hours | Ember, lantern light and compact player | Reveal current media. Playback needs a user action or an explicitly configured rule. |
| Morning | Crystal and daylight palette | Open the existing daily Post only when requested. |
| Presentation | Retract the centre and hide private previews and the pet | Keep manual access. Restore the previous privacy state on exit. |

A scene preview lists its changes. On Apply save the previous layout and execute the chosen actions once. A partial transition reports skipped actions. A scene is a profile, independent of Windows virtual desktop management. Changing the displayed palette never advances town time. Avoid altering OS volume, launching applications or changing any radio as a side effect of visual previews.

Keep six distinct session snapshots with monitor identity, normalized working-area rectangles, window placement, show state, matching identity, scene and finish. Store no screenshots, document text or typed content. Before restoring, validate window identity and surviving monitors. Apply geometry with WINDOWPLACEMENT or equivalent using the correct coordinate space. Clamp to the current work area and leave at least a title bar accessible. Skip closed, protected or ambiguous windows and report the count. Do not close new windows or imply recovery of unsaved work. Avoid recursive snapshots during restore. Provide Undo and Clear history.

## Eclipse behavior

Offer Volt one occasional visit to the free outside shoulder of the expanded Today page. Reserve the dock as the fallback. Carry monitor identity, physical bounds, scale, visibility, occupied regions and revision. Let Volt approve a safe position. During a jump retarget only for material layout changes. On collapse, overlay dismissal, fullscreen or device loss, release the spot even if no acknowledgement arrives. Keep the pet out of captions, menus, other displays and all hit targets. Respect quiet hours, sleeping, hidden state, reduced motion and manual placement. Work even if both companion apps are closed.

Keep Pebblewick's own scene and clock authoritative. Eclipse is an optional wallpaper from the preview. Do not silently override the user's current wallpaper, desktop icons, simulation, saved outfits or pins. A new day may surface the existing daily Post once. A missing feed shows no fake Post. The weather widget may consume authorized local weather, but clearly label in-world weather as Pebblewick. Automatic colour response is opt-in and lower priority than a manual finish.

See fixtures/bridge.json for example messages. Treat unsupported capabilities independently. Avoid changing the other projects unless their actual checkouts are available and authorized. If absent, deliver the tested Breakwater endpoint, a documented handshake, adapter requirements and specific remaining end-to-end tests. No second pet, wallpaper host, untrusted command interface or synthetic success.

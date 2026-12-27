# 07  /  Page behavior and connected flows

Every page has a defined empty state, busy state, failure, retry path and dismissal. Keep data services independent of popup lifetime. All figures, names, weather, lyrics, meetings, prayer times, contacts, exchange rates and device percentages in the study are fictional preview inputs. The HTML simulates outcomes. Port the behavior with real data and permission checks.

## Interactive walkthrough

| Time | Reference | Native interaction |
| --- | --- | --- |
| 0.00 | Compact | Desktop idle until a live activity exists. Windows Start and the minimal rail remain available. |
| 0.75 | Music | Click to expand or hover for a peek. The cover flies from its compact position to a sharp larger target. |
| 2.55 | Lyrics | Tap the speech icon. Highlight the active line and advance with playback. The player stays in place. |
| 4.76 | Device | Render identity and confirmed route immediately. Play one matched rotation. Open Audio devices for details. |
| 7.54 | Focus | Start 25 minutes. Pause, resume and end remain independent of playback. |
| 8.95 | Split | Keep music visible with a second timer control. No clock or player restart. |
| 10.33 | Today | Date, two configurable widgets, tasks, optional Volt visit. |
| 12.30 | Shelf | Share staged file references with Start. Keep clipboard snippets and notes distinct. |
| 13.80 | Message | A consented notification can offer an explicit Save to note. Protect sensitive content. |
| 15.12 | Power | The movie cuts directly to Power. The complete user path is Windows tile → Start → Power → select → confirm where applicable. See 01_START.md. |
| 16.90 | Pebblewick | Apply a chosen companion scene, retain user control and respect the current simulation. |
| 17.60 | Call | Only a supported provider can operate a call. Respect media ownership. |
| 19.50 | Return | Resume eligible prior activity. End the isolated tour at 20.9 s without changing the user's actual state. |

A shipping tour must use isolated fixtures. Restore the exact pre-tour scene, focus deadline, player position, device binding, widget order and window state on finish or interruption. Never issue commands to real power, application, radio or call providers in this mode.

## Pages and preferences

- Default shortcuts in order are Music, Today, Shelf, Headphones and Focus. Keep More available and allow one to five configurable slots. Settings → Pages & widgets supports visibility, reorder and two selectable widgets. Retain access to hidden pages in More. Preserve a stable key per page, avoid array-index navigation after reorder. Save settings per user. Normalize unknown keys on upgrade. Show empty and disconnected states without collapsing the outer shell.
- More contains lyrics, tasks, prayer, quick note, clipboard, tools, call, transfer, message, activities, spaces, settings and tour. In production, call, transfer and message are viewers for actual activities or history. A demo launcher belongs in a clearly labeled tour or developer route. A click must never originate a call or fabricate a download. Include Alt+Down as an optional local shortcut when the surface has focus. Single letters from the HTML are local demo shortcuts only.
- Notch Settings exposes the four modes, shortcuts, hover, album lighting, Volt visits, presentation and fullscreen behavior. Provide manual reveal and a tray fallback before hiding the notch. Use these same controls within the native settings draft and make the commit boundary clear. In production fullscreen is detected on the affected monitor. The five-second preview is isolated.
- Music supports session choice, play, pause, seek, next, previous, volume, audio output, art and synced lyrics. Render plain provider-authorized lines with timecodes and attribution where appropriate. For missing lyrics use a quiet unavailable state. No scraping, guessed words, bundled commercial songs or transmission of media history. Seek by selecting a timed line only if supported. Maintain timeline on minimize and display changes. Support translated track titles, unavailable covers, livestreams and player exit.
- Focus owns one deadline. Default to 25 minutes. Support adjustable durations, pause, resume, finish and explicit end. Reconcile sleep, resume and clock changes, and fire completion once. Show paused state. Allow local silence during Focus without touching system Do Not Disturb. Preserve the previous user choice when Focus ends.
- Today uses real date, locale and time zone. Tasks support add, edit, complete, uncomplete, delete and reminders. Date opens a calendar with month navigation and today. External events require an explicitly connected read-only provider with disconnect and clear. An offline calendar remains functional. Keep notes and tasks in per-user storage with a clear deletion option. A failed save keeps the draft. No sample tasks in production.
- Weather uses an authorized location or user-selected city and clear source, units, last refresh and stale state. The Kuala Lumpur sample is configurable. Prayer times require a verified schedule for the selected locality, zone, date and method. For Malaysia support a reliable local timetable and district or zone selection. Show the source and last update. If expired, show unavailable and suppress reminders. Never infer location, hardcode the sample times or claim a reminder was delivered while suppressed. Sunrise and prayer events are distinct. Make reminders and pausing opt-in.
- File Shelf shares references across Start, notch and target-app drag. Show count, size, missing references, removal, clear and cancel. Support keyboard file picker, OLE file drops and explicit drag out. No move, upload, opening of unknown files or deletion just from staging. Treat virtual, cloud-only and removed files honestly. Never transfer to an app until the user completes a drop. Memory-only by default.
- Quick note supports entry, edit, save, clear and explicit copy. Clipboard supports text, links and user-added images, with pin, remove, clear, copy and drag out. Default to explicit paste or add. Respect OS restrictions and excluded items, avoid secret harvesting and background reads, never sync automatically and clear unpinned session data on exit. Keep pasted text inert. If copying is blocked, provide selection for manual copy and keep the original. No silent outbound requests.
- Tools includes local calculator with a bounded arithmetic grammar, explicit invalid and divide-by-zero states, screen text selection, translation and currency conversion. Never evaluate scripts. Choose a verified offline or authorized translation provider. Show source, destination language, edit, swap, retry and copy. Require consent before sending user text. Rates need timestamp, currency pair, source and explicit stale state. No unavailable integration may silently fall back to demo data.
- Notices use the user-approved source, original sender and action eligibility. Support dismiss and hide previews. A saved note is local. Only change the source notification on explicit supported action. Respect lock, disconnected provider, privacy mode and disabled notifications. Route USB, keyboard, mouse, game controller, low battery, brightness, mute and capture feedback through the same scheduler. Coalesce repeated key presses. The sample activities grid is a test surface.

## Preserve the earlier controls

The latest notch incorporates the compact player and Focus capsule. Retain previous capabilities such as detached playback where supported, direct media controls, per-app volume, profile history and accessible folder stacks. Detaching transfers ownership to the detached view. Reattaching must not create a duplicate session or a second animated overlay. Keep existing dock sizing, press feedback, contour, indicator, finish, ambient waves, glass clarity and motion controls operational. If provider-specific support is missing, describe the upgrade path and fallback, and list it as unfinished work.

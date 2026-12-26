# Changes

## 8.0.0 Tide

First native Windows version: glass dock, top bar, Start, search, Control Center, audio devices, workspaces with Rewind, calendar, focus timer, mini player, file shelf and settings. Links to Pebblewick and Volt when builds with the link are running.

Breakwater replaces the Windows taskbar by default. A guard program brings the taskbar back if Breakwater ends in any way.

Fixed during testing:
- An empty clip shape crashed the Windows compositor. Every shape now has an outline before it is used, and Breakwater closes if the compositor restarts.
- The fold animation never ended, which kept drawing and stopped later folds.
- Control Center settled into one slab instead of separate tiles.
- File Explorer appeared twice.
- Rewind moved snapped windows to where they were before snapping. It now records where they are and leaves unmoved ones alone.
- Rewind brings back the dock's hiding and the scene as well as the finish.
- The Gaming scene uses solid glass, as it says.
- Switches did nothing when flipped by Narrator.
- Keeping space for the dock made Breakwater rebuild itself without end.

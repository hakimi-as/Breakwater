# Slider drags at commit c1cf683, before Eclipse

1920×1080 at 125%, space kept for the dock, taskbar replaced. Measured with `Breakwater --data <folder> --drag`.

| Slider | Seconds | Inputs | Counters | Dock window | Rail window | Focus | Work area | p50 / p95 / worst ms |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Magnification | 3 | 148 | preview 148, shadow 149, taskbar.hide 149 | 0 new | 0 new | 0 changes | 0 changes | 13.9 / 34.7 / 34.7 |
| Corner | 3 | 166 | preview 166, shadow 167, taskbar.hide 167 | 0 new | 0 new | 0 changes | 0 changes | 13.9 / 34.7 / 55.6 |
| Tint | 3 | 162 | preview 162, shadow 163, taskbar.hide 163 | 0 new | 0 new | 0 changes | 0 changes | 13.9 / 34.7 / 41.7 |
| Clarity | 3 | 186 | preview 186, shadow 187, taskbar.hide 187 | 0 new | 0 new | 0 changes | 0 changes | 13.9 / 27.8 / 34.7 |
| Size | 10 | 151 | appbar.add 24, appbar.remove 24, appbar.set 24, build 12, clear 12, dropdevice 12, preview 151, raster 312, screens 12, shadow 108, taskbar.hide 152 | 11 new, missing for 140 frames | 11 new | 0 changes | 11 changes | 34.7 / 60.0 / 60.0 |

After the Size drag the shell did not come back: the program had to be ended, so Gap could not be measured. The log held 48 errors from surfaces used after they were closed.

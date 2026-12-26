# Breakwater Tide

A glass dock, top bar and Control Center for Windows 11. It runs beside Explorer and does not replace it.

| To | Run |
| --- | --- |
| Build | `sh tools/build.sh` |
| Check the logic | `Breakwater.exe --selftest` |
| Measure this PC | `Breakwater.exe --probe` (add `--stress` for 160 panel openings and 120 window lists) |
| Make the portable zip | `sh tools/package.sh`, result in `dist/` |
| Install for you only | unzip, then `powershell -ExecutionPolicy Bypass -File install.ps1` |
| Remove | `powershell -ExecutionPolicy Bypass -File uninstall.ps1` in the same folder |

If something goes wrong: `docs/RECOVERY.md`. What was measured on the development PC: `docs/CAPABILITIES.md`.

The build uses the .NET 10 SDK at `D:\Caches\dotnet`; set `DOTNET` to use another. The live checks in `tools/` move the real pointer and press real controls, and put them back.

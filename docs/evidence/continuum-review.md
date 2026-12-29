# Eclipse 11.0.3 local review · 28 December 2026

The base was local main at ac412ee. All 370 checksums and 330 Git blobs in the
handoff matched. The local origin/main reference matched HEAD. The live remote
could not be confirmed. The installed and previously packaged DLLs reported
different revisions (91b56f8 and ac412ee). All 5,266 corresponding method names
and IL byte streams matched. This comparison excludes resources and metadata.

## Windows x64, SDK 10.0.405

Built a separate copy of src/Breakwater in Release using the local NuGet cache.
The first baseline self-test attempted to log a simulated game in the profile.
Access was denied, interrupting Games and leaving state behind for Audit.
With an isolated --data folder the unchanged baseline passed 328/328 checks.

The working copy now isolates the full self-test in a temporary directory.
The Release build had zero errors and zero warnings. Running the DLL with
--selftest and no data override passed 335/335 checks, exit 0.

## Dock layout calculation

Compared Lens.Solve against ac412ee with 1, 2, 11, 24 and 48 tiles, 501 equally
spaced pointer samples centred on 960 across 75 times the tile count in DIPs,
spreads of 0, .01, .5 and 1, magnifications of .5, .69 and .9, and centre tile
growth of .1 and 1. All 60,120 results matched for pivot, width, centres and scales.

Median nanoseconds per solve across seven warmed batches of 50,000 calls each,
alternating order, .NET Release with tiered compilation off, 40.8 DIP icons and
.69 magnification. These measure CPU arithmetic only.

| Icons | Spread | Base | Working copy |
| --- | --- | ---: | ---: |
| 11 | 0 | 1428 | 71 |
| 11 | 1 | 1434 | 685 |
| 24 | 0 | 3015 | 105 |
| 24 | 1 | 3051 | 1031 |

## Concept and remaining checks

The [interactive concept](../../design/continuum/index.html) uses local art and
demo device frames. Kiro's icon and the ChatGPT glyph come from the supplied dock
comparison. The preview keeps state in memory. Try restoring and undoing a pair,
rotating Tide One, switching media output, then starting focus and opening
Activities. The two HTML versions each passed 12 JavaScript state checks with
a simulated DOM and clock. Browser screenshots were blocked. Desktop and phone
appearance, touch and keyboard operation still need visual review.

No desktop shell replacement or live hardware test was performed. Check resting
icon sharpness after a sweep, the grip and hit regions, actual click delivery at
the split, frame intervals and idle load at 144 Hz. Multi-display, fullscreen,
physical audio, companion responses and recovery remain unverified. Keep the
historical 11.0.0 acceptance ledger separate.

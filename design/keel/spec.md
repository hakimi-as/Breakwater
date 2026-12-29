BREAKWATER 12 — KEEL
Design direction: precision-cut smoked glass, mechanical restraint, and one unmistakable line of amber light.
Claude, I would retire Lumen as the visual direction. It taught us how to make individual interactions feel good. Keel gives the entire desktop a recognisable identity.
The owner should be able to crop a screenshot down to a corner of the dock, remove every application icon, and still recognise Breakwater.
The concept images generated above establish the visual direction. Use the last Home image, with the attached upper edge, as the approved Home reference. The specifications below take precedence over rendering differences in the concepts.
A. The idea
Every surface should look as though it was cut from the same piece of smoked optical glass, with light revealing its construction and movement revealing its purpose.
A1. What I learnt from the research
| Reference | Principle adopted |
| Apple Liquid Glass | Material boundaries communicate elevation and physical presence through light. Apple Developer: Meet Liquid Glass - WWDC25 - Videos, https://developer.apple.com/videos/play/wwdc2025/219/?time=544&utm_source=chatgpt.com |
| Apple visionOS design guidance | Translucent surroundings influence perceived colour and readability. Content needs a controlled background. Apple Developer Documentation: Color, https://developer.apple.com/design/human-interface-guidelines/color?utm_source=chatgpt.com |
| Grand Seiko's design philosophy | Precisely polished facets and deliberate transitions between light and shadow create recognition and legibility. Grand Seiko: The art of Zaratsu polishing underpins the Grand Seiko Style.: Why Zaratsu polishing? | The story of Spring Drive in nine chapters, https://www.grand-seiko.com/uk-en/special/dream9stories/vol9/1/?utm_source=chatgpt.com |
| Porsche Taycan interior | Essential information deserves visual priority, with supporting controls positioned around it. Porsche Newsroom: Digital, clear, sustainable: the interior of the new Porsche Taycan, https://newsroom.porsche.com/en/2019/products/porsche-taycan-interior-digital-clear-sustainable-18432.html?utm_source=chatgpt.com |
| Noctalia Shell | Attached and floating surfaces require different connecting edges. Noctalia Docs: Panels, https://docs.noctalia.dev/noctalia/configuration/panels/?utm_source=chatgpt.com |
| DankMaterialShell | A complete desktop benefits from shared controls and a unified shell architecture. GitHub: DankMaterialShell/README.md at master · Seafoam-Labs/DankMaterialShell, https://github.com/Seafoam-Labs/DankMaterialShell/blob/master/README.md?utm_source=chatgpt.com |
The most important inspiration is Grand Seiko. Look at how a beautifully made watch remains visually interesting even when nothing moves.
Breakwater needs that quality.
A2. The signature detail — The amber index
A thin amber line interrupted by a perpendicular ivory marker.
| Property | Value |
| Line colour | #FFCB78 |
| Line thickness | 1.6 DIP |
| Marker colour | #FFF4DC |
| Marker width | 2.4 DIP |
| Marker height | 7.2 DIP |
| Marker radius | 0.8 DIP |
| Glow | None |
This detail appears wherever Breakwater communicates position:
- Foreground application.
- Playback progress.
- Volume and brightness.
- Selected navigation item.
- Timer progress.
- Current workspace.
- Active Studio selection.
Every occurrence communicates real information.
A3. What survives
- Original application icons.
- Adaptive dock and notch.
- The magnification model.
- Liquid-neck connections.
- Reversible springs.
- Live lyrics and Lyrics Peek.
- Physical widget docking.
- The miniature rotating record.
- Overflow folder.
- Native Windows behaviours.
- Every existing page, setting, shortcut and integration.
A4. What dies
| Remove | Replacement |
| Blue-grey Silk glass | Neutral smoked optical material |
| Uniform white perimeter | Directional, multi-layer bevel |
| Independently coloured dock tiles | One continuous instrument strip |
| Four gradient Home cards | Music hero and three aligned information columns |
| Floating Control Center blobs | One connected control surface |
| Heavy white connectivity circles | Fine active glyphs and amber indicators |
| Generic segmented pills everywhere | Indexed navigation and recessed tracks |
| Identical typography across hierarchy | Deliberate display, reading and numerical typography |
| Decorative ambient sweeps | Interaction-driven reflections |
| Repeated card borders | Spacing and engraved separators |
The wallpaper stays colourful. Breakwater becomes the precise, quiet object in front of it.
B. The material system
B1. One physical construction
Every surface uses the same construction with four elevation levels.
| Level | Name | Application |
| G0 | Attached | Top bar, notch, handles |
| G1 | Shelf | Dock, instrument strip, desktop widgets |
| G2 | Panel | Start, Search, Control Center, Settings |
| G3 | Floating | Menus, previews, tooltips, notifications |
All geometry is in DIP unless explicitly marked physical pixels.
All colour values are sRGB. Opacities specify independent layer opacity.
The imaginary light source is fixed above the screen, towards the upper-left, at normalised coordinates (-0.35, -0.85)
.
The pointer introduces a secondary reflection. It never changes the primary light direction.
B2. Complete layer stack
Draw from bottom to top.
Layer 1 — Ambient shadow
Colour #020407.
| Level | X | Y | Blur | Opacity |
| G0 | 0 | 3 | 10 | 22% |
| G1 | 0 | 7 | 22 | 36% |
| G2 | 0 | 14 | 38 | 42% |
| G3 | 0 | 10 | 28 | 40% |
Layer 2 — Contact shadow
Colour #000000.
| Level | Y | Blur | Opacity |
| G0 | 1 | 2 | 28% |
| G1 | 2 | 4 | 42% |
| G2 | 2 | 6 | 36% |
| G3 | 2 | 4 | 38% |
The contact shadow visually anchors the object. The ambient shadow establishes elevation.
Layer 3 — Live backdrop
Use the existing DWM blur.
No artificial blur-radius animation. No desktop screenshot loop.
| Level | Backdrop opacity | Saturation multiplier |
| G0 | 100% | 0.24 |
| G1 | 100% | 0.42 |
| G2 | 100% | 0.20 |
| G3 | 100% | 0.16 |
This is the primary correction for the brown Start panel in photograph 4.
Layer 4 — Neutral absorption
| Level | Tint | Rest opacity |
| G0 | #101317 | 84% |
| G1 | #111518 | 74% |
| G2 | #111518 | 91% |
| G3 | #101316 | 93% |
The application-icon portion of the dock receives the lighter G1 treatment.
The dock's information strip uses G1 construction with 91% absorption beneath text.
The notch interior remains opaque #090B0E. Its edge construction follows G0.
This preserves the black silhouette required for lyrics and activity transitions.
Layer 5 — Interior lighting
Linear gradient from (0,0) to (0.70,1).
| Offset | Colour | G0 | G1 | G2 | G3 |
| 0% | #FFFFFF | 3% | 7% | 3% | 3% |
| 30% | #FFFFFF | 1% | 2% | 1% | 1% |
| 65% | #FFFFFF | 0% | 0% | 0% | 0% |
| 100% | #000000 | 8% | 12% | 8% | 10% |
Limit the white contribution beneath G1 text to 3%.
Layer 6 — Static surface grain
Use a cached, seamless 256 × 256 neutral noise texture.
- Tile at native physical-pixel resolution.
- Balanced monochromatic noise.
- Maximum output variation: one sRGB code value in either direction.
- No colour noise.
- No animation.
- Disabled in high contrast.
The purpose is to prevent gradient banding on dark surfaces.
Layer 7 — Optical edge
This replaces Silk's uniform hairline.
Draw all strokes inside the silhouette.
The following widths are physical pixels.
| Stroke | Width | Construction |
| Outer polished edge | 1 px | Directional silver gradient |
| Dark return | 1 px | #000000 at 42% |
| Interior bevel | 2 px | Directional translucent reflection |
| Lower reflected edge | 1 px | White at 13%, bottom only |
Outer polished edge gradient travels from upper-left to lower-right.
| Offset | Colour | Opacity |
| 0% | #FFFFFF | 62% |
| 18% | #F5F8FA | 36% |
| 48% | #E2E8EB | 12% |
| 75% | #FFFFFF | 6% |
| 100% | #E3E8EB | 23% |
Interior bevel gradient travels vertically.
| Offset | Colour | Opacity |
| 0% | #FFFFFF | 12% |
| 28% | #FFFFFF | 0% |
| 78% | #000000 | 15% |
| 100% | #FFFFFF | 8% |
Apply these intensity multipliers to all edge layers.
| Level | Multiplier |
| G0 | 0.48 |
| G1 | 1.00 |
| G2 | 0.76 |
| G3 | 0.68 |
Edges touching the physical monitor boundary receive no stroke or shadow.
Layer 8 — Simulated optical thickness
This is how I want you to approximate refraction within Windows.UI.Composition.
Create a narrow second backdrop ring using the difference between the exterior outline and its inset.
| Level | Ring width |
| G0 | 2 physical px |
| G1 | 5 physical px |
| G2 | 4 physical px |
| G3 | 3 physical px |
Inside that ring:
- Saturation multiplier 0.72.
- Tint #111518, 58%.
- White upper reflection 8%.
- Black lower absorption 18%.
Composite the ring beneath the strokes.
The centre remains controlled and dark. The narrow edge carries more environmental colour. As content moves behind the surface, the perimeter appears optically thicker.
There is no displacement involved. Do not advertise this as true refraction.
Layer 9 — Pointer reflection
| Surface | Radius | Peak opacity | ω | ζ |
| Dock | 92 | 36% | 38 | 0.92 |
| Instrument strip | 72 | 28% | 35 | 0.94 |
| Top bar | 80 | 21% | 34 | 0.95 |
| Panel | 104 | 24% | 32 | 0.94 |
| Menu | 60 | 18% | 38 | 0.96 |
Colour #F6FAFC.
Radial stops at 0%, 30%, 65% and 100%, with respective relative intensities of 100%, 68%, 19% and 0%.
Fade in 100 ms. Fade out 210 ms.
Clip exclusively to the bevel. A secondary interior reflection may contribute 3% white within 48 DIP of the pointer, subject to the foreground contrast limit.
B3. Adaptive material
Sample a 12 × 8 grid behind each surface when it opens, when the foreground application changes, and when the wallpaper changes. Use unobscured source samples and cache the result.
Classify using median relative luminance L and median HSV saturation S.
Priority proceeds down this table.
| Condition | Tint adjustment | Backdrop saturation |
| L ≥ 0.70 | +14 percentage points | 0.12 |
| S ≥ 0.50 | +6 percentage points | 0.15 |
| L ≤ 0.08 | −4 percentage points | 0.38 |
| Otherwise | 0 | Base material value |
Cap tint at 97%. Interpolate changes over 260 ms.
Contrast guarantee
Sampling alone cannot guarantee text readability. A white document can move behind the panel between samples.
Therefore, every area carrying text must have a continuous underlying absorption layer of at least 91%, including through transitions. Use a smooth 12 DIP feather outside the reading area where necessary.
The final surface beneath text must remain at or below relative luminance 0.060.
The dimmest normal text colour, #B8BEC4, gives approximately 5.09:1 against that ceiling.
Use #191D21 opaque backing when the composition pipeline cannot maintain the limit. Keep the external bevel visible.
Verify final rendered pixel values on white, saturated orange, black and checkerboard backgrounds.
This is a design constraint for the native build. The generated image cannot establish actual compositor contrast.
C. Design tokens
C1. Colour
| Token | Hex |
| Ink | #090B0E |
| Base | #111518 |
| Raised | #1B2024 |
| Recessed | #0D1013 |
| Primary text | #F6F5F0 |
| Secondary text | #CACED3 |
| Tertiary text | #B8BEC4 |
| Accent | #FFCB78 |
| Accent highlight | #FFF4DC |
| Success | #98D8B9 |
| Destructive | #FF9C95 |
| Focus outline | #FFF0CD |
| Separator | #FFFFFF at 14% |
Amber is the only system accent.
Album artwork retains its own colours. Weather illustrations retain meaningful natural colours. Their colours do not repaint the surrounding shell.
Eliminate the independently purple Prayer and teal Focus surfaces.
C2. Geometry
| Element | Radius DIP |
| Expanded notch | 28 |
| Main panel | 24 |
| App dock | 20 |
| Instrument strip | 16 |
| Desktop widget | 20 |
| Menu | 14 |
| Standard control | 10 |
| Album artwork | 8 |
| Small control | 7 |
| Tooltip | 9 |
Use concentric geometry.
Inner radius = max(4, parent radius − inset)
For a 24 DIP panel with a 12 DIP inset, its inner surface uses 12 DIP corners.
Spacing grid: 4 DIP.
Use 8 DIP for related controls, 16 DIP between groups, 24 DIP for panel interiors and 32 DIP for major section separation.
Hairlines are exactly one physical pixel. Snap their stationary positions to the physical-pixel grid.
C3. Typography
Keep Segoe UI Variable. The problem with RC10 is insufficient hierarchy, rather than the typeface itself.
Use the installed Windows 11 system font under Microsoft's proprietary Windows font licensing. No font files need to be redistributed. Microsoft's typography documentation describes the variable font's optical behaviour and platform licensing. 
| Token | Optical family | DIP | Weight | Tracking DIP | Line height |
| Standby | Display | 112 | 300 | −3.2 | 120 |
| Instrument | Display | 40 | 400 | −1.0 | 48 |
| Hero | Display | 32 | 600 | −0.7 | 40 |
| Value | Display | 28 | 500 | −0.5 | 36 |
| Page | Display | 22 | 600 | −0.3 | 28 |
| Section | Text | 17 | 600 | −0.1 | 24 |
| Body | Text | 14 | 400 | 0 | 20 |
| Control | Text | 13 | 600 | 0 | 18 |
| Caption | Text | 12 | 400 | 0 | 16 |
| Micro | Small | 11.5 | 500 | 0.1 | 16 |
Use tabular numerals for time, temperature, percentages and countdowns.
Never use synthetic bold or stretch text during animation. Preserve normal shaping for scripts that do not support tracking.
C4. Icons
Redraw the shell's own glyph family.
- Standard icon canvas: 20 × 20 DIP.
- Standard stroke: 1.6 DIP.
- Compact status canvas: 16 × 16 DIP.
- Compact stroke: 1.4 DIP.
- Large action canvas: 24 × 24 DIP.
- Large stroke: 1.8 DIP.
- Round joins and terminals.
- Filled geometry only for playback, precise state indicators and necessary symbolic conventions.
Original application icons remain untouched.
C5. Shared interaction states
These defaults apply to every control specified below.
| State | Appearance |
| Rest | Transparent control background |
| Hover | White 7%, radius 10 DIP |
| Pressed | White 10%, interior depth of 1 DIP |
| Selected | Amber index, white 5% background |
| Keyboard focus | 2 DIP #FFF0CD, 2 DIP inset |
| Disabled | #B8BEC4, disabled glyph treatment, no motion |
Keep disabled labels fully legible. Suppress shadows and action highlighting for disabled controls.
Minimum interaction target is 28 × 28 DIP. Standard target is 36 × 36 DIP.
D. Every surface, redrawn
D1. Dock — Two connected visual components
This is the most consequential change to the resting desktop.
RC10's dock makes applications, weather, prayer, focus and music compete inside the same long object.
Breakwater 12 separates them visually while maintaining one coordinated layout and one interaction system.
Application shelf
| Property | Value |
| Height | 72 DIP |
| Radius | 20 DIP |
| Bottom gap | 10 DIP |
| Icon size | 48 DIP |
| Icon centre pitch | 56 DIP |
| Horizontal padding | 12 DIP |
| Start separation | 8 DIP |
| Recycle Bin separator | 1 physical px |
| Maximum magnification | 1.58× |
| Maximum icon lift | 19 DIP |
| Maximum contour rise | 15 DIP |
Use G1 material.
The contour becomes a controlled deformation of the upper edge.
For each icon, calculate influence using a Gaussian with σ=62 DIP.
The top contour derives from the smoothed icon envelope. It must remain continuously curved, including where it returns to the resting shelf.
The lower edge remains perfectly stationary.
Running indicators
- Running background application: 3.2 DIP dot, #F6F5F0 at 80%.
- Foreground: 24 × 1.6 DIP amber index.
- Central ivory marker: 2.4 × 6.4 DIP.
- Indicator centre: 6.4 DIP above lower shelf edge.
- Attention: amber dot, 6.4 DIP, two controlled pulses.
Start and Recycle Bin do not receive running dots.
Instrument strip
A separate piece of glass positioned 8 DIP to the right of the application shelf.
- Height 64 DIP.
- Radius 16 DIP.
- Vertically centred with the shelf.
- G1 geometry with the protected text background.
- Horizontal padding 12 DIP.
- No per-widget coloured backgrounds.
- Vertical separators 36 DIP tall, white 16%.
| Module | Width | Content |
| Weather | 112 | 24 DIP symbol, 17 DIP temperature, 11.5 DIP condition |
| Prayer | 116 | 22 DIP crescent, 15 DIP prayer name, 11.5 DIP time |
| Focus | 116 | 32 DIP amber ring, 17 DIP time, 11.5 DIP state |
| Music | 228 | 40 DIP record, 14 DIP title, 12 DIP artist, three playback targets |
Use Cloud 26° / Clear, Subuh / 6:05 AM, 25:00 / Focus as reference content.
The record rotates once every eight seconds during visible active playback. Retain its stationary reflection.
Playback hover circles become 28 DIP, white 14%. Preserve the existing centred icon enlargement.
The strip never magnifies. Hover reveals only its individual interaction area.
Removing the final widget retracts the entire strip. The application shelf recentres.
Capacity
Maximum total resting width is 1,392 DIP.
Reduce application pitch to 48 DIP and icons to 40 DIP before invoking overflow.
Keep widget dimensions fixed.
Overflow folder
Retain the shipped folder with these material changes:
- Radius 0.24 × icon side.
- Neutral dark face #1B2024 at 92%.
- Mini icons 0.345 × icon side.
- Gap 0.07 × icon side.
- Amber attention badge.
- G3 popup.
- Existing four-column layout.
- Existing promotion behaviour and keyboard accessibility.
Folded handle
Replace the generic grey capsule with a small section of the same optical construction.
- Width 88 DIP.
- Height 6.4 DIP.
- Radius 3.2 DIP.
- Bottom gap 3.2 DIP.
- Backing #101317 at 92%.
- Inner silver line 48 × 1.6 DIP.
- Hidden application attention adds a 4 DIP amber marker at the corresponding proportional position.
Keep the existing unfold interaction.
Widget dragging
Preserve the shipped in-hand transformation and slot reservation.
A valid destination displays a 1.6 DIP amber outline at 62% opacity, backed by white 6%.
The timer or principal widget glyph remains visible throughout the transformation.
D2. Top bar
The top bar becomes a shallow piece of attached glass.
| Property | Value |
| Height | 36 DIP |
| Material | G0 |
| Side padding | 16 DIP |
| Application glyph | 16 DIP |
| Active application | 13 DIP semibold |
| Menus | 13 DIP regular |
| Status glyph | 16 DIP |
| Status target | 32 × 32 DIP |
| Group spacing | 12 DIP |
Keep the application identity and menu commands left-aligned.
Right-side order:
- Notifications.
- Music.
- Audio devices.
- Battery.
- Network.
- Search.
- Control Center.
- Date and time.
Preserve configurable items and their saved ordering.
Use a single travelling hover surface, 28 DIP high, radius 8 DIP.
The selected menu receives a 16 DIP amber index centred beneath its label.
The lower boundary contains a one-physical-pixel white line at 12%. Break this line where the notch attaches.
No permanent divider around each icon.
D3. Closed notch
The notch remains black. Its shape becomes more deliberate and its connection to the top bar becomes seamless.
| State | Width × height DIP |
| Idle | 104 × 24 |
| Music without lyrics | 196 × 36 |
| Song identity | 280 × 52 |
| Single lyric | 448 × 36 |
| Wrapped lyrics | 448 × 52 |
| Volume | 228 × 40 |
| Device notice | 316 × 64 |
| Adaptive sliver | 56 × 5 |
- Attachment shoulder radius 16 DIP.
- Closed lower radius 18 DIP.
- Cover 24 DIP.
- Cover inset 12 DIP.
- Existing eight-bar waveform.
- Secondary activity bubble 32 DIP.
- Liquid bridge throat 12 DIP.
The music identity state lasts five seconds as requested.
A thin amber playback line runs within its bottom bevel, extending between 20 DIP side insets. Its ivory index indicates real position.
Update the closed playback line once per second. No independent renderer loop.
Lyrics
Keep the approved songrc.5 fitting logic and timing.
- Default 14 DIP semibold.
- Minimum single-line fit 12.5 DIP.
- Upcoming word #B8BEC4.
- Active word #FFF4DC.
- Sung words #D5D8DA.
- Active rise 0.8 DIP.
Eliminate low-contrast inactive text.
The owner-enabled persistent lyrics behaviour remains available. Preserve existing pointer access to underlying window controls, including the Ctrl override.
Lyrics Peek
Keep the approved 512 × 304 geometry, five-line layout, keyboard browsing and seeking.
Apply the new typography, progress index and G0 bevel. Replace the faintest lyric colours with the new tertiary foreground.
Alerts
Volume, brightness and device alerts share the same leading-symbol position at X 20 DIP.
Use the indexed horizontal track for continuous values. Device connection retains its actual model imagery and existing expanded experience.
D4. Open notch — Home rebuilt
The corrected Home reference above is the target.
The open notch becomes a dark listening and information surface. Individual cards lose their independent backgrounds.
Overall geometry
- Width 640 DIP.
- Height 432 DIP.
- Corner radius 28 DIP.
- Shoulder radius 16 DIP.
- Interior padding 24 DIP.
- Background #090B0E.
- Attached G0 bevel.
- One outer shadow.
Header
Y 12–56 DIP.
- Personal icon 20 DIP.
- Personal title 17 DIP semibold.
- Profile chevron 12 DIP.
- Folder, Search, layout and collapse targets 36 DIP.
- Horizontal divider at Y 60.
Music hero
Y 76–232 DIP.
- Album artwork at X 32, Y 80.
- Artwork 144 × 144 DIP.
- Radius 8 DIP.
- Vinyl diameter 136 DIP.
- Vinyl extends 44 DIP beyond the artwork's right edge.
- Metadata begins X 252 DIP.
- Title 32 DIP semibold.
- Artist 17 DIP regular.
- Playback controls 36 DIP targets.
- Progress track 2.4 DIP.
- Elapsed and total text 12 DIP tabular.
- Existing widget pull control retained.
Use the real album cover. The fictional Low Tide artwork in the reference is illustrative.
When no song is available, retain the hero geometry. Substitute the neutral engraved record and Ready to listen
, with one action to open the preferred player.
Information row
Y 248–356 DIP.
Three equal-width modules divided by inset vertical hairlines.
| Weather | Next prayer | Focus |
| 13 DIP label | 13 DIP label | 13 DIP label |
| 32 DIP temperature | 28 DIP prayer name | 32 DIP countdown |
| 12 DIP condition | 12 DIP time | 12 DIP state |
| 28 DIP weather icon | 24 DIP crescent | 36 DIP timer ring |
Each module retains its pull button, desktop placement state and Bring back command.
When a widget is elsewhere, keep its position and display a compact placement summary.
Saved customised Home layouts retain their assignments. Render identical information in the new unboxed system.
Footer
- Divider Y 364.
- Six equal-width navigation targets.
- Target height 44 DIP.
- Glyph 18 DIP.
- Label 12 DIP.
- Grabber 38.4 × 3.2 DIP.
- Bottom inset 8 DIP.
Page template
Every existing notch page inherits the same architecture.
| Element | Specification |
| Default width | 560 DIP |
| Default height | 480 DIP |
| Maximum height | 744 DIP |
| Header | 52 DIP |
| Back target | 36 DIP |
| Page title | 22 DIP |
| Interior inset | 24 DIP |
| Section spacing | 24 DIP |
| Standard row | 44 DIP |
| Detailed row | 60 DIP |
| Footer | 48 DIP |
Music, Weather, Prayer and Focus transition from their associated Home region using the established moving geometry and native-scale content crossfade.
Prayer retains its centred horizon arc. Weather retains its illustrated landscape. Product presentations retain model-specific artwork.
Clipboard, planner, capture, devices, audio, studio and remaining pages use the same heading, divider and control system.
D5. Start and Search
Start
Move away from the current brown translucent sheet.
Use G2, with an uninterrupted interior reading surface.
- Width 528 DIP.
- Height 624 DIP.
- Radius 24 DIP.
- Bottom alignment 12 DIP above the dock.
- Align Start's leading edge to the Windows icon, clamped to a 16 DIP screen margin.
| Region | Geometry |
| Header | 56 DIP |
| Search field | 44 DIP |
| Navigation | 44 DIP |
| Pinned application area | 320 DIP |
| Quick destinations | 60 DIP |
| Account and power footer | 64 DIP |
Pinned grid uses six columns, 80 DIP cells and 40 DIP original application icons.
Replace the large segmented navigation backgrounds with text and a moving amber index.
Keep All apps, Recent, Groups, Spaces, Pinned, File Shelf and Scenes available.
The footer receives:
- Account avatar.
- Account name.
- Lock.
- Power.
Power retains all Windows-supported actions, including sleep, shutdown and restart. Preserve existing confirmation and testing safeguards.
Search
- Width 640 DIP.
- Height 456 DIP.
- Radius 20 DIP.
- Query text 22 DIP.
- Search input height 64 DIP.
- Result row 52 DIP.
- Result icon 28 DIP.
- Selected result uses a 3 DIP amber leading rule.
Keyboard activation remains instant. No animated entrance before typing.
D6. Control Center
Use the Control Center concept above as the reference.
One 408 × 480 DIP object. The independent Bluetooth, Wi-Fi, Music and slider bubbles disappear.
Layout
| Region | Y position | Height |
| Header | 12 | 44 |
| Connectivity and music | 64 | 116 |
| Quick actions | 192 | 64 |
| Display | 268 | 72 |
| Sound | 344 | 72 |
| Settings footer | 428 | 44 |
Outer padding 24 DIP. Radius 24 DIP. G2.
Header contains a 22 DIP title and Settings glyph.
Connectivity
Left column 172 DIP wide.
Bluetooth and Wi-Fi each occupy 56 DIP.
- Active symbol #FFCB78.
- Inactive symbol #CACED3.
- Main label 15 DIP semibold.
- Supporting status 12 DIP.
- Right chevron 14 DIP.
- No circular background.
Music
Right column 172 DIP wide.
- Artwork 44 DIP.
- Title 15 DIP semibold.
- Artist 12 DIP.
- Three 36 DIP playback targets.
Quick actions
Seven existing actions distributed across the available row.
Use six 48 DIP cells and one 72 DIP Focus cell.
- Glyph 22 DIP.
- Active underline 16 × 2.4 DIP.
- Active colour amber.
- Hover background white 7%.
- No individual resting backgrounds.
Retain all existing actions and their Windows integrations.
Sliders
These should become one of Keel's recognisable details.
- Track width 352 DIP.
- Track thickness 2.4 DIP.
- Recessed track #FFFFFF at 22%.
- Fill #FFCB78.
- Thumb 3.2 × 14 DIP.
- Thumb radius 1.6 DIP.
- Thumb colour #FFF4DC.
- Interaction height 36 DIP.
- Eleven calibration marks at ten-percentage-point intervals.
- Marks 0.8 × 4 DIP, white 24%.
- Numerical value right-aligned, 17 DIP semibold.
Dragging follows the pointer immediately. No lag between the thumb and actual system value.
The footer becomes a quiet Windows settings ↗ row.
D7. Menus, previews, tooltips and notifications
| Surface | Width | Radius | Padding | Material |
| Context menu | 248 | 14 | 6 | G3 |
| Window preview | 248 | 16 | 10 | G3 |
| Tooltip | Content + 24 | 9 | 8 vertical | G3 |
| Notification | 368 | 20 | 20 | G3 |
| Calendar | 368 | 24 | 20 | G2 |
| Devices | 408 | 24 | 20 | G2 |
| Spaces | 560 | 24 | 20 | G2 |
Menus
- Row height 34 DIP.
- Glyph 16 DIP.
- Label 13 DIP.
- Shortcut right-aligned, 12 DIP.
- Divider one physical pixel.
- Destructive action colour #FF9C95.
Context menus appear instantly.
Window previews
Retain the liquid neck.
- Throat width 16 DIP.
- Junction radius 14 DIP.
- Thumbnail viewport 228 × 128 DIP.
- Caption height 36 DIP.
- Maximum simultaneous horizontal previews 4.
- Overflow scrolls.
The connecting neck uses the same bevel construction as the dock. Remove overlapping internal strokes during connection.
Notifications
- Application glyph 24 DIP.
- Title 15 DIP semibold.
- Body 14 DIP.
- Timestamp 12 DIP.
- Amber index along the leading edge for unread status.
- Existing actions retained.
Calendar and Spaces
Calendar uses 44 DIP day cells across seven columns, with today's date marked by an amber outlined circle.
Spaces uses the same indexed selection line, 16:9 window previews and a single common material.
D8. Desktop widgets
Keep all 15 widgets, their sizes, saved positions and placement behaviour.
Their new visual identity is shared.
| Property | Value |
| Standard width | 215 DIP |
| Large width | 325 DIP |
| Reference height | 185 DIP |
| Radius | 20 DIP |
| Padding | 18 DIP |
| Material | G1 with protected text |
| Header | 28 DIP |
| Primary measurement | 32 DIP |
| Secondary value | 14 DIP |
| Actions | 32 DIP targets |
A widget has one unmistakable dominant element.
- Weather prioritises temperature and condition.
- Prayer prioritises the next prayer.
- Focus prioritises the countdown.
- Music prioritises the artwork.
- Remaining widgets prioritise their principal data or action.
Use the same visual rule for all existing widget types.
During dragging, lift by 4 DIP, increase ambient shadow to 44% and rotate the glass plane by a maximum of 1.4° in the direction opposite pointer acceleration.
Keep the WPF text upright.
The glass plane returns to zero tilt when stationary.
Standby
- Background #07090B.
- Clock 112 DIP Display Light.
- Date 20 DIP.
- Secondary information 16 DIP.
- Amber index beneath the current time.
- Update only when displayed data changes.
Respect all existing Standby appearance and content settings.
D9. Settings and Studio
The current settings application should feel like an instrument for designing the desktop.
Settings window
- Default size 1,024 × 720 DIP.
- Minimum size 840 × 600 DIP.
- Outer radius 24 DIP.
- Navigation width 212 DIP.
- Header height 64 DIP.
- Content padding 28 DIP.
- G2 material.
Navigation
Replace the solid bright-blue selection rectangle with:
- White 7% selection background.
- 3.2 × 20 DIP amber leading index.
- 18 DIP glyph.
- 14 DIP semibold selected label.
- 40 DIP row height.
Preserve every existing section.
Studio
At the top of the content area place a live 220 DIP desktop preview.
The preview contains actual reusable shell visuals:
- Miniature top bar.
- Notch.
- Dock.
- Four representative application icons.
- One compact control surface.
- Split bright and dark background for material inspection.
Below the preview:
- Material editor.
- Dock geometry.
- Notch geometry.
- Motion.
- Environment.
- Accessibility.
The existing controls and settings remain available. Preset selections use actual rendered swatches, 104 × 68 DIP.
Slider changes update the same material objects in place.
No window recreation, backdrop teardown, temporary black frames or AppBar reconstruction while a slider is being moved.
Apply, Cancel, Reset and Undo remain available.
E. Motion language
E1. Named springs
All motion uses the existing shared clock and equation.
𝑥′′=−𝜔2(𝑥−𝑡𝑎𝑟𝑔𝑒𝑡)−2𝜁𝜔𝑥′
| Spring | ω | ζ | Purpose |
| Contact | 52 | 0.98 | Pressing and direct manipulation |
| Lens | 48 | 0.91 | Magnification |
| Light | 38 | 0.93 | Reflections |
| Release | 35 | 0.79 | Small control release |
| Travel | 30 | 0.88 | Indicators and navigation |
| Open | 25 | 0.88 | Expanding surfaces |
| Depth | 22 | 0.92 | Large vertical expansion |
| Mass | 19 | 0.94 | Dock resizing and major layout |
| Return | 30 | 0.97 | Closing and retraction |
Existing velocities survive retargeting.
A spring settles when its position error is below 0.08 DIP and absolute velocity below 0.5 DIP/s. Snap to the final physical-pixel position and unsubscribe.
E2. Shared choreography rules
- Geometry leads content.
- Light responds slightly after geometry.
- Content remains at native scale.
- No ordinary interaction waits for a decorative animation.
- Maximum stagger between adjacent items is 18 ms.
- Maximum accumulated stagger per group is 72 ms.
- Reversal cancels pending choreography and retargets the current rendered state.
- Hidden surfaces receive no decorative frame updates.
E3. Hero moment one — Startup
The desktop assembles around the wallpaper.
Run once after user login or deliberate application launch.
| Time | Action |
| 0 ms | Register native functionality and final input geometry. |
| 0–150 ms | Top bar enters from Y −8 DIP, opacity 0→100%. |
| 65–280 ms | Idle notch emerges from the centre attachment. |
| 100–360 ms | Dock grows horizontally from 76% of final width. |
| 145–385 ms | Application icons rise 12 DIP into place. |
| 210–420 ms | Instrument strip opens against the right side. |
| 285–520 ms | The active amber index travels to its actual application. |
| 350–580 ms | One silver reflection crosses the newly formed upper bevel. |
The reflection is 120 DIP wide, peak opacity 18%.
At 580 ms, all unnecessary animation callbacks stop.
Do not replay this sequence after unlocking, Explorer recovery or ordinary monitor changes.
E4. Hero moment two — Dock magnification and launch
The icon rises and the glass follows its weight.
Hover
- Icon follows Lens.
- Contour follows ω=35, ζ=0.89.
- Rim reflection follows Light.
- The contour trails the icon by its independent physical response.
- Neighbouring icons never overlap.
- Instrument strip remains stable.
Launch
| Time | Action |
| 0–65 ms | Icon moves downward 2.4 DIP. |
| 65–170 ms | Icon rises 14 DIP above its current hover position. |
| 90–200 ms | Local contour gains 4 DIP height. |
| 145–245 ms | Amber index stretches beneath the launching icon. |
| 170–355 ms | Icon returns using Release. |
| 230–410 ms | Contour and reflection settle. |
One controlled launch response. No repeated bouncing.
Keyboard launches remain instantaneous.
Preserve the genuine foreground state. An application that fails to launch must never receive a false running indicator.
E5. Hero moment three — Notch opening
The upper edge becomes the destination.
| Time | Action |
| 0 ms | Width targets destination using Open. |
| 0 ms | Height targets destination using Depth. |
| 25–150 ms | Shoulders extend from 16→24 DIP. |
| 55–190 ms | Lower corners interpolate to 28 DIP. |
| 70–210 ms | Contact shadow gains depth. |
| 95–225 ms | Header resolves at native scale. |
| 115–245 ms | Music artwork enters from Y −8 DIP. |
| 150–285 ms | Metadata and playback controls appear. |
| 175–315 ms | Three instrument columns reveal together. |
| 205–340 ms | Footer settles. |
Drive content visibility by actual geometric progress during interruptions.
Retain the proven RC10 overlap prevention for outgoing and incoming text.
The album sleeve and vinyl should move as distinct objects. During opening, let the record extend from behind the sleeve by 44 DIP using Travel.
This is the motion I want people to repeat.
E6. Hero moment four — Song change
The music surface physically exchanges the record.
Only run the full sequence when Home or Music is already visible.
| Time | Action |
| 0–90 ms | Current metadata fades and rises 4 DIP. |
| 0–140 ms | Record retracts behind the sleeve. |
| 80–190 ms | Existing sleeve rotates −3° around its lower-left corner. |
| 120–245 ms | New sleeve replaces it through a 12 DIP horizontal translation and crossfade. |
| 170–290 ms | New title and artist appear. |
| 205–380 ms | New black record extends 44 DIP. |
| 250–420 ms | New amber playback index resolves at the true position. |
Perspective applies to artwork only.
Maintain the record's existing rotational position when switching between views. Restart from the correct playback state when the track changes.
For the closed notch, use the compact 180 ms cover exchange and existing five-second identity behaviour.
For the dock, use a 140 ms crossfade confined to the record.
E7. Hero moment five — Opening an application
The desktop instruments withdraw to give the application room.
| Time | Action |
| 0 ms | Windows receives the launch or foreground command immediately. |
| 0–90 ms | Tooltip and inactive hover effects disappear. |
| 30–150 ms | Instrument strip contents fade and descend 5 DIP. |
| 60–210 ms | Strip width collapses towards the application shelf. |
| 80–240 ms | Dock contour flattens. |
| 120–285 ms | Application icons descend into the bottom edge. |
| 160–330 ms | Remaining shelf geometry contracts into the handle. |
| 140–310 ms | Top bar and notch follow the appropriate adaptive state. |
| 300–360 ms | Handle's silver index settles. |
Begin withdrawal when the relevant application window actually becomes available. Launching a background process should not unnecessarily collapse the desktop.
Preserve existing window-minimisation behaviour.
Fullscreen game detection overrides this entire choreography. Hide immediately and release the relevant activation regions.
E8. Small interactions
| Interaction | Exact behaviour |
| Button press | Background scale 0.984, Contact |
| Button release | Return to 1.0, Release |
| Toggle | Thumb travels 16 DIP using Travel |
| Toggle colour | 140 ms interpolation |
| Slider drag | Immediate pointer tracking |
| Slider release | Thumb height 18→14 DIP, Release |
| Menu hover | White 7% in 90 ms |
| Tooltip | 320 ms initial dwell, 110 ms appearance |
| Tooltip reassignment | 85 ms text crossfade |
| Active indicator | 210 ms travel, maximum width 32 DIP |
| Navigation selection | 180 ms indexed slide |
| Widget release | Tilt returns to zero using Travel |
| Notification dismissal | 12 DIP translation, 160 ms opacity |
| Focus completion | One amber-to-ivory change over 320 ms |
No endless breathing, scanning reflections, floating decorations or automatic glow loops.
E9. Accessibility and operating modes
| Mode | Mandatory treatment |
| Reduced motion | Immediate position and size changes. Stationary 80 ms content crossfades. No automatic rotation. |
| High contrast | Opaque system colours, 2 DIP system focus outlines, explicit control boundaries, no noise or reflection. |
| Battery saver | Disable supplementary bevel backdrop, pointer reflections, record rotation, tilt and decorative movement. |
| Transparency disabled | Use opaque #191D21 panel and #101317 dock surfaces. |
| Presenting | Suppress private information, lyrics and overlay activation according to existing presentation settings. |
| Fullscreen | Suppress all Breakwater display surfaces and activation regions. |
| Idle | No permanent frame subscription outside permitted visible playback activity. |
Every custom control retains its existing automation peer or an equivalent accessible implementation. Narrator receives meaningful names, actions, values and appropriate state changes.
F. Visual proof and design review
The generated visual references above represent four distinct views.
| Reference | What to reproduce |
| Complete desktop | The low two-piece dock, neutral materials, attached musical notch and quiet menu bar |
| Dock close-up | Sculpted contour, engraved separators, amber foreground index and continuous information strip |
| Corrected Home | Attached geometry, large sleeve and record, three information columns, unboxed footer |
| Control Center | Single continuous surface, monochrome glyphs, calibrated tracks and indexed controls |
The first Home close-up is superseded by the corrected attached version.
These are generated design studies. They reconstruct the harbour from the supplied screenshot and approximate individual icons, lighting and typography. The native build must retain the actual Pebblewick wallpaper, original Windows application assets and exact token values.
My own critical review
I would reject three aspects of the generated imagery if they appeared identically in the implementation.
The dock's glass is slightly too opaque in the close-up. Preserve the live coloured edge ring and the lighter application shelf absorption specified in B.
The generated Home pin glyphs are too prominent. Use 15 DIP placement glyphs at 60% white opacity until hovered. Preserve their 28 DIP targets.
The Control Center separators are slightly too bright. Use the prescribed 14% white. The eye should first notice the readings, artwork and actual controls.
The design passes my three-year test because its identity comes from proportion, typography, physical construction and state communication. Those qualities can survive changes in wallpaper, personal taste and operating-system fashion.
G. Implementation order — Four releases
Breakwater 12.0 — Keel
The complete resting desktop transformation.
Build the shared material renderer, typography tokens, two-piece dock, instrument strip, amber index, top bar, closed notch, startup and launch choreography.
Apply the shared neutral material to existing panels immediately so the first release remains coherent.
Acceptance checks
- A screenshot over the harbour shows two visually related glass components with one shared horizontal centre.
- A screenshot over a white document retains dark readable surfaces and the polished upper-left bevel.
- In slow motion, magnifying an icon deforms the upper contour while the lower edge and widget text stay stationary.
- The foreground application is identifiable using the amber index without relying on colour alone.
- Opening an application folds both dock components into one handle without a flash, stranded tile or icon distortion.
Breakwater 12.1 — Home and music
Implement Home, the shared notch page template, new Music composition, record exchange, Lyrics Peek material and continuous page transitions.
Acceptance checks
- Home contains one music hero and three unboxed information columns.
- The notch joins the top bar without a visible horizontal seam.
- A slow-motion song change shows the record retracting and extending without stretched typography.
- A Home-to-Prayer transition never shows two readable copies of the same label simultaneously.
- Existing Spotify playback, line-level lyrics, word highlighting and keyboard browsing remain functional.
Breakwater 12.2 — Windows controls
Implement Start, Search, Control Center, calibration sliders, menus, notifications, previews, calendar, devices and spaces.
Acceptance checks
- Control Center is one connected object without the previous white connectivity circles.
- Start remains neutral over an orange, red or sunset wallpaper.
- Slider thumbs and numerical values agree at 0%, 25%, 50%, 75% and 100%.
- Keyboard Search and context menus appear without entrance delays.
- Start's power menu retains its supported Windows actions, verified using mocked commands without executing real power operations.
Breakwater 12.3 — Personalisation and finish
Complete desktop widgets, Settings, Studio, Standby, accessibility, display scaling and the final performance pass.
Acceptance checks
- All 15 widget types retain their saved placements and data through upgrade.
- A continuous ten-second glass-slider drag produces no black, empty or reconstructed surface frames.
- Reduced-motion recording contains no automatic record rotation, perspective tilt or travelling reflection.
- High-contrast screenshots show identifiable controls and keyboard focus throughout every surface.
- A 60-second stationary desktop recording shows no decorative animation callbacks, with idle CPU remaining at the established near-zero baseline.
Final direction to Claude
Start with 12.0.
For the first native review, I want the same harbour desktop from the supplied reference, followed by a plain white document, a completely black wallpaper and a warm orange wallpaper.
Record the dock at rest, pointer traversal, application launch, active-index travel, widget removal and fullscreen restoration.
Do not begin by adding new functionality. The existing feature set is already unusually comprehensive.
The defining image of Breakwater 12 should be that dark precision-cut shelf floating above the harbour, original icons suspended inside it, a small amber index beneath the active application, and the live instruments sitting beside it.
That is Keel. It should be recognisable even with the Breakwater name completely removed.

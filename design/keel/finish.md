# BREAKWATER 12 — KEEL 
## Final design specification · Widgets, Settings and floating surfaces

**Design status:** Ready for implementation  
**Reference display:** 1920 × 1080, 125% scaling  
**Rendering:** WPF and Windows.UI.Composition  
**Scope:** Visual redesign and interaction refinement. Preserve all existing functionality, data, preferences and saved placements.

---

# 1. Design direction

Claude, I agree with most of your assessment. Looking at the actual build, the difference between the beautifully composed dock and the desktop widgets is now quite apparent.

My strongest criticism is that **the widgets describe information more often than they visualise it.**

System tells me CPU usage when it could show the last minute of activity. Audio tells me the volume when it could be an interactive instrument. World gives me London when I have three cities configured.

There are three places where I disagree with your diagnosis.

- **The widgets don't need more colour.** Fifteen independently coloured widgets would overwhelm Pebblewick. Give them different compositions, illustrations and silhouettes within Keel's restrained palette.
- **The Settings window's size is not its biggest problem.** The lack of immediate visual feedback and excessive nested grey containers are.
- **The application preview is already close.** Its biggest weakness is the disproportionate empty thumbnail when a minimised application has no usable preview.

My direction for this final phase is **a collection of precision instruments**. Each widget should have its own immediately recognisable purpose, even with its title hidden.

---

# A. Universal widget frame

## A1. Remove the permanent title bar

Every desktop widget becomes one continuous glass object.

Remove:

- The permanent outer title.
- The duplicate category glyph.
- The permanently visible resize and return controls.
- The inset rectangle surrounding the inner content.
- Repeated category names inside the widget.

Preserve the ability to identify, move, resize and return every widget.

## A2. Geometry

| Property | Standard | Wide |
|---|---:|---:|
| Width | 215 DIP | 325 DIP |
| Height | 185 DIP | 185 DIP |
| Radius | 20 DIP | 20 DIP |
| Horizontal padding | 16 DIP | 16 DIP |
| Vertical padding | 16 DIP | 16 DIP |
| Content width | 183 DIP | 293 DIP |
| Content height | 153 DIP | 153 DIP |

Use the existing Keel G1 material with protected text.

| Layer | Value |
|---|---|
| Base | `#111518` |
| Text-area absorption | 91% |
| Ambient shadow | Black 32%, Y 6 DIP, blur 20 DIP |
| Contact shadow | Black 36%, Y 2 DIP, blur 4 DIP |
| Edge | Existing Keel optical bevel |
| Internal divider | White 14%, 1 physical px |
| Primary text | `#F6F5F0` |
| Secondary text | `#CACED3` |
| Tertiary text | `#B8BEC4` |
| Accent | `#FFCB78` |

Retain a minimum text contrast of 4.5:1.

## A3. Hover controls

Widgets should look finished when untouched.

After the pointer remains inside a widget for **120 ms**, reveal a small control surface in the upper-right corner.

| Property | Value |
|---|---:|
| Width | 72 DIP |
| Height | 36 DIP |
| Right/top inset | 8 DIP |
| Radius | 12 DIP |
| Background | `#111518` at 96% |
| Border | White 14% |
| Glyph size | 16 DIP |
| Individual target | 32 × 32 DIP |

Two actions:

1. **Resize** — expand or contract glyph.
2. **Return to Home** — arrow entering a notch-shaped outline.

Do not use the external-link glyph.

Reveal a separate horizontal drag grip at the upper centre.

- Width 32 DIP.
- Height 3.2 DIP.
- Y 9 DIP.
- White 48%.
- Drag target 64 × 28 DIP.

The control surface overlays decorative content. Reserve its footprint from important text while visible through local content clipping or a short crossfade. Never reflow the widget on hover.

### Motion

| Property | Value |
|---|---|
| Controls entrance | Y −4→0 DIP, 140 ms |
| Opacity | 0→100%, 110 ms |
| Departure delay | 180 ms |
| Departure | 120 ms |
| Grip expansion | 22→32 DIP, ω 34, ζ 0.90 |
| Widget lift on drag | 4 DIP |
| Release | ω 28, ζ 0.87 |

No whole-widget lift on ordinary hover. Fifteen stationary widgets should remain visually calm.

### Keyboard and accessibility

- Tab focuses the widget's principal action.
- Focus within reveals its controls immediately.
- Shift+F10 opens the placement menu.
- Enter invokes the selected action.
- Escape dismisses controls or cancels dragging.
- Add **Move widget** to the placement menu. Arrow keys move 8 DIP, Shift+Arrow moves 32 DIP, Enter commits, Escape cancels.
- Narrator announces widget type, principal value and available actions.

Preserve Home, Desktop and Dock placement commands.

---

# B. Fifteen individually designed widgets

## Coordinate convention

All positions below are absolute DIP coordinates measured from the widget's top-left corner.

Typography uses Segoe UI Variable with tabular numerals for changing measurements.

Each widget has one principal visual feature. Wide mode uses additional information or improved composition, rather than stretching the compact layout.

Motion occurs only on actual changes. Frequently sampled numerical data follows the redraw budget in section B16.

---

## 01. Music — Record and sleeve

**Dominant element:** A physical relationship between album artwork and a partially revealed record.

### Standard

- Artwork at `(16,16)`, 84 × 84 DIP, radius 8.
- Grooved black record, diameter 78 DIP, centre `(104,58)`, behind artwork.
- Record label derived from the actual cover.
- Playback controls at X 166, vertically centred at Y 28, 58 and 88.
- Title at `(16,108)`, 16 DIP semibold.
- Artist at `(16,131)`, 12 DIP.
- Indexed track at Y 161, width 183 DIP.

The record has a stationary white reflection at 9% opacity.

### Wide

Artwork becomes 132 × 132 DIP at `(16,16)`. Record diameter 124 DIP, extending 34 DIP beyond the sleeve.

Metadata begins X 196. Playback controls sit beneath it.

Progress spans the full lower width.

### Empty

Use a physically drawn record with an unprinted centre label.

**Ready to listen**  
Open music app

### Motion

On track change, retract the record 24 DIP behind the sleeve, exchange artwork, then extend the record.

Total duration 360 ms. No continuous record rotation on desktop widgets.

---

## 02. Weather — The forecast horizon

**Dominant element:** A large temperature suspended above a miniature forecast landscape.

### Standard

- Temperature at `(14,14)`, 48 DIP Display Light.
- Condition at `(17,72)`, 14 DIP semibold.
- High/low at `(17,94)`, 12 DIP.
- Weather illustration occupies `(125,18,74,76)`.
- Forecast occupies `(16,120,183,49)`.

Use four hourly samples. Draw their actual relative temperatures as a smooth continuous line.

- Stroke 1.6 DIP.
- Colour `#CACED3`.
- Current point amber, diameter 5 DIP.
- Time labels 11.5 DIP.

Use the measured minimum and maximum temperatures to position the curve. A constant forecast produces a level line.

Retain the existing moon and landscape illustration, converted to monochromatic Keel shades. Amber is reserved for actual sunshine or the current forecast point.

### Wide

Six hourly samples, each with time, symbol and temperature. Main temperature grows to 52 DIP.

### Empty

Large `—°` and a fine cloud outline.

**Weather unavailable**  
Refresh

### Motion

When forecast data changes, crossfade the old and new forecast paths over 280 ms.

---

## 03. Prayer — The daily arc

**Dominant element:** A precise celestial arc carrying the day's actual prayer times.

### Standard

- `Next prayer` at `(16,16)`, 12 DIP.
- Crescent at `(166,17)`, 28 DIP.
- Prayer name at `(16,48)`, 29 DIP semibold.
- Time at `(17,86)`, 18 DIP medium.
- Arc within `(16,112,183,45)`.

Draw a shallow upper elliptical arc with six markers corresponding to the day's reported entries.

- Arc stroke 1.2 DIP, white 24%.
- Ordinary markers 3.2 DIP.
- Upcoming marker 6.4 DIP amber.
- Marker position based on actual time within the displayed day's schedule.

After the final prayer, use tomorrow's next prayer when that information exists. Leave today's markers neutral.

### Wide

Show all six names and times beneath a wider arc, using 11.5 DIP labels and 13 DIP values.

### Empty

Fine crescent and a quiet horizon.

**Prayer times unavailable**  
Check location

### Motion

At prayer transition, the amber marker moves to its new position over 320 ms using `ω=24, ζ=0.92`. Crossfade the name over 140 ms.

---

## 04. Agenda — The timeline

**Dominant element:** A vertical schedule with genuine time relationships.

### Standard

- Date at `(16,16)`, 17 DIP semibold.
- Vertical rule from `(23,53)` to `(23,160)`.
- Three upcoming planner entries.
- Time column begins X 35.
- Event title begins X 88.
- Row height 38 DIP.
- Time 12 DIP tabular.
- Title 13 DIP semibold.

The next entry receives an amber line marker.

### Wide

Move the time column to X 38 and the title to X 104. Show longer titles and the next event's full available time information.

### Empty

This is an important state because the owner often has no entries.

Draw a miniature seven-day calendar strip.

- Seven evenly spaced weekday initials.
- Seven dates beneath.
- Today's date has a 24 DIP amber outline.
- Main message at Y 102.

**Today is clear**  
+ Add an event

Do not display invented appointments or suggest that other calendars have been checked.

### Motion

When the next entry changes, advance the list upward 8 DIP over 190 ms.

---

## 05. Timer — The elapsed instrument

**Dominant element:** A circular countdown with precision graduation marks.

### Standard

- Centre `(107.5,86)`.
- Outer diameter 130 DIP.
- Progress stroke 3.2 DIP.
- Sixty graduation marks.
- Every fifth mark is 5 DIP long, remaining marks 2 DIP.
- Mark colour white 22%.
- Remaining arc amber.
- Time centred at Y 73, 31 DIP medium.
- Focus or Break label 12 DIP.
- Play/pause target centred at `(107.5,153)`, 32 DIP.

Running state shows the remaining arc. Paused state retains its value with a pause symbol.

### Wide

Keep the dial at X 90. Use the right side for:

- Focus duration.
- Break duration.
- Start/pause.
- Reset.
- Add five minutes.

### Empty

Show the configured focus duration and Start. Never imply that an unstarted timer is counting.

### Motion

On start, the active arc resolves from its current value over 240 ms. During countdown, update discretely once per second.

Completion performs one 360 ms amber-to-ivory confirmation.

---

## 06. System — The performance monitor

**Dominant element:** Three aligned live traces of the machine's actual behaviour.

This should become one of Keel's strongest widgets.

### Standard

Three rows beginning at Y 17, 69 and 121.

Each contains:

- CPU, Memory or GPU label at X 16, 12 DIP.
- Percentage at X 199, right-aligned, 17 DIP semibold.
- Trace below the label, width 183 DIP, height 22 DIP.

Retain the last 60 genuine samples per metric.

Use a fixed vertical scale of 0–100%.

| Trace | Appearance |
|---|---|
| CPU | `#F6F5F0`, 1.6 DIP |
| Memory | `#CACED3`, 1.6 DIP |
| GPU | `#B8BEC4`, 1.6 DIP |
| Latest sample | 3.2 DIP amber point |

No decorative peaks. Missing samples produce gaps. Do not fill the initial history with zeros.

### Wide

Each metric receives a 56 DIP numerical column at left and a 208 DIP trace to its right.

Show the peak value observed within the retained sample history in 11.5 DIP text.

### Empty

Display `—` for each missing measurement. If GPU reporting is unavailable, preserve the row with `Unavailable`.

### Motion

Advance the data trace exactly one sample per second. No interpolation loop and no independent animation clock.

---

## 07. Tasks — The completion sheet

**Dominant element:** The relationship between completed work and remaining work.

### Standard

- Open-task count at `(16,10)`, 42 DIP Display Medium.
- `Open tasks` alongside at 13 DIP.
- Segmented completion rail at `(16,67)`, 183 × 4 DIP.
- First three open tasks underneath, 28 DIP per row.
- Checkbox visual 16 DIP inside a 28 DIP target.
- Task title 13 DIP.

For up to twelve tasks, give each task its own completion segment. Above twelve, use a proportional continuous track.

Completed amount is amber.

### Wide

Show complete task titles where available, a completed count and an Add task button at the lower-right.

### Empty

Large fine checkmark within a 50 DIP outlined circle.

**All done**  
+ Add a task

If the owner has never created a task, use **No tasks yet**.

### Motion

On completion, draw the checkmark in 120 ms. Hold the completed line for 300 ms, then close its space over 200 ms.

---

## 08. Notes — The writing surface

**Dominant element:** The owner's actual writing.

### Standard

- Left margin rule at X 18, extending from Y 20 to 161.
- Rule width 1 physical pixel, white 18%.
- Text begins X 30.
- First line 17 DIP semibold.
- Following lines 14 DIP regular.
- Line height 22 DIP.
- Maximum six visible lines.

Use the first non-empty line as the visual heading. Preserve the actual note without creating a separate duplicate title.

### Wide

Text area grows to 262 DIP. Display additional words and preserve intentional line breaks.

### Empty

Draw three 1 px ruled lines at Y 75, 103 and 131, white 12%.

**Write something…**

Clicking begins writing directly inside the widget.

### Motion

Entering edit mode extends the margin rule vertically over 160 ms and changes it to amber. No persistent decorative cursor beyond normal text editing.

---

## 09. Devices — The product silhouette

**Dominant element:** The connected output device's shape.

### Standard

- Device illustration centred at `(107.5,64)`.
- Illustration box 112 × 82 DIP.
- Device name centred at Y 113, 15 DIP semibold.
- Secondary state at Y 138, 12 DIP.
- Battery indicator at Y 160 when available.

Build distinct original monoline vector silhouettes for headphones, earbuds, speakers, display audio and unknown output.

- Primary stroke 2.4 DIP.
- Secondary structural stroke 1.2 DIP.
- Subtle edge lighting through white opacity.
- No invented product details.

If an existing legitimate model-specific asset is available, use its static hero frame.

### Wide

Illustration occupies the left 132 DIP. Device name, output state, battery and **Switch output** action occupy the right.

### Empty

Neutral speaker silhouette.

**No output selected**  
Choose output

When battery data is absent, omit the entire battery element.

### Motion

On output change, the old illustration leaves by 6 DIP while the new silhouette rises 6 DIP. Crossfade over 220 ms.

---

## 10. Clock — The analogue dial

**Dominant element:** A quiet, high-precision clock face.

### Standard

- Dial centre `(107.5,76)`.
- Diameter 116 DIP.
- Twelve principal index marks, 7 DIP long.
- Forty-eight minor marks, 2 DIP long.
- Hour hand 29 DIP, width 3.2 DIP.
- Minute hand 43 DIP, width 2 DIP.
- Second hand 48 DIP, width 0.8 DIP, amber.
- Central pivot diameter 5 DIP.

Below the dial, centre the digital time at Y 138 and date at Y 160.

### Wide

Dial centre moves to `(87,91)`, diameter 136 DIP.

Right side displays:

- Digital time 29 DIP.
- Meridiem when applicable, 13 DIP.
- Day and full date 14 DIP.

### Empty

No fabricated time. If time formatting fails, show the system's available short-time representation.

### Motion

The seconds hand advances exactly 6° per second. No sweeping hand. No per-frame interpolation.

Battery saver hides the seconds hand and updates once per minute.

---

## 11. Photos — The framed photograph

**Dominant element:** The owner's photograph itself.

### Standard and wide

Use the entire widget as a photograph, clipped to the 20 DIP outer radius.

- No inset card.
- No permanent Photos label.
- No automatic colour treatment.
- Preserve aspect ratio using a centred cover crop.
- Preserve the original photo file.

Apply only the existing Keel perimeter and a 4 DIP inner lower-edge darkening at 12%.

On hover, reveal the common controls and a bottom-left **Change photo** action.

### Empty

Create a centred 84 × 63 DIP viewfinder using four corner marks, each 12 DIP long.

Inside, draw a simple mountain and sun glyph.

**Choose a photo**

No stock images or generated content.

### Motion

Crossfade the old and new photographs over 320 ms when the owner chooses a different picture. No idle zooming or slideshow.

---

## 12. Audio — The volume instrument

**Dominant element:** A large, directly manipulable calibrated fader.

### Standard

- Volume at `(16,14)`, 46 DIP Display Light.
- Mute target at `(155,18)`, 40 × 40 DIP.
- Output name at `(16,76)`, 13 DIP.
- Horizontal slider from X 16 to 199 at Y 118.
- Track thickness 3.2 DIP.
- Thumb 3.2 × 20 DIP.
- Eleven calibration marks below the track.
- Lower action **Open mixer**, 12 DIP.

Mute retains the actual volume position with a neutral track and muted symbol.

The widget responds to wheel adjustment in 2% steps.

### Wide

Add the actual output-device glyph and move the calibrated slider into the right two-thirds of the widget.

### Empty

**No audio output**  
Choose output

### Motion

External volume changes move the thumb using `ω=36, ζ=0.94`. Direct dragging remains immediate. Stop the spring on interaction.

Do not simulate a waveform from volume percentage.

---

## 13. Countdown — The calendar leaf

**Dominant element:** Oversized typography and a date marker.

### Standard

- Event name at `(16,16)`, 15 DIP semibold.
- Day number at `(12,34)`, 82 DIP Display Light.
- `days` aligned beside the number at its baseline, 15 DIP.
- Bottom divider at Y 135.
- Name of the target weekday and date below it, 12 DIP, when available.
- Small calendar binding marks at the upper edge.

Reduce the day number to 60 DIP for four or more digits.

### Wide

Position the number on the left. Use the right 150 DIP for the target date and wrapped event name.

### Special states

| Condition | Text |
|---|---|
| One day left | Tomorrow |
| Zero days left | Today |
| Elapsed | Appropriate number of days ago |
| No configured date | Choose a date |

Only use elapsed states if the actual target date remains available.

### Motion

When the number changes, move the outgoing numeral upward by 8 DIP while the incoming numeral rises from 8 DIP below.

Duration 240 ms. Clip both layers inside the number's bounds.

---

## 14. World — Three local horizons

**Dominant element:** Three clearly different positions within a day.

### Standard

Show all three configured cities.

Each row is 49 DIP tall, beginning at Y 17.

- City name 13 DIP semibold, left-aligned.
- Local time 16 DIP tabular, right-aligned.
- A 24-hour line beneath each row.
- Four subtle reference ticks at midnight, 06:00, noon and 18:00.
- A 5 DIP ivory position marker derived from the actual local time.

Use the owner's local city marker in amber only when that correspondence is known.

### Wide

Add UTC offsets when the configured time-zone information supplies them. Show yesterday or tomorrow beside cities whose date differs from the owner's local date.

### Empty

**Add a city**

Retain three structurally distinct available city positions. No invented city names or times.

### Motion

Update each marker when the minute changes. A manually changed city crossfades its row over 180 ms.

No illustrations implying exact sunrise or sunset unless those measurements exist.

---

## 15. Shortcuts — The command pad

**Dominant element:** Four functional keys arranged in a precise matrix.

### Standard

Use two columns and two rows.

- Key width 87.5 DIP.
- Key height 56 DIP.
- Horizontal and vertical gaps 8 DIP.
- Upper-left origin `(16,16)`.
- Key radius 12 DIP.
- Rest fill white 5%.
- Glyph 20 DIP.
- Label 12 DIP semibold.
- Command-line action at `(16,141)`, 183 × 28 DIP.

Each key has one configured action from Focus, Private mode, Pebblewick town, Volt pet, Capture or Call check.

Show an amber lower index only when the action represents a currently active state.

### Wide

Use four horizontal 67.25 DIP keys with a height of 96 DIP. Place the full-width command-line field below them.

### Empty

Empty positions have a thin plus glyph and **Assign**.

### Motion

A key depresses 1.6 DIP using `ω=48, ζ=0.96` and returns using `ω=34, ζ=0.82`.

A confirmed action draws a 16 DIP amber index over 140 ms.

---

## B16. How the visual language survives in Home and the dock

The same widget should remain recognisable at three scales.

Do not scale the entire desktop visual into a miniature bitmap.

Use a dedicated layout for each presentation while sharing underlying data and drawing primitives.

| Widget | Home · 213 × 138 DIP | Dock · dominant compact representation |
|---|---|---|
| Music | 76 DIP sleeve, record, controls | Existing 228 DIP record player |
| Weather | 36 DIP temperature, three-point horizon | 112 DIP · symbol and temperature |
| Prayer | Prayer name, time, shallow arc | 116 DIP · crescent and next time |
| Agenda | Next two entries and date | 132 DIP · next time and event |
| Timer | 90 DIP dial, time, action | 116 DIP · existing timer ring |
| System | Three 28 DIP trace rows | 128 DIP · CPU percentage and miniature trace |
| Tasks | Count and two open items | 104 DIP · checkmark and open count |
| Notes | Four-line writing surface | 116 DIP · note glyph and first line |
| Devices | 70 DIP silhouette and name | 116 DIP · device glyph and battery |
| Clock | 88 DIP dial and digital time | 104 DIP · time and date |
| Photos | Edge-to-edge photograph | 72 DIP · cropped photograph |
| Audio | Volume and indexed track | 112 DIP · mute and percentage |
| Countdown | 54 DIP number and event | 116 DIP · days and event |
| World | Three compact city rows | 148 DIP · three aligned local times |
| Shortcuts | Four keys and command action | 144 DIP · four direct glyphs |

Home uses 12 DIP internal padding.

Dock layouts use the existing instrument-strip height of 64 DIP. Preserve 28 DIP minimum interaction targets.

Respect existing placement eligibility and dock capacity rules. There must be no automatic migration of a widget, no replacement of user configuration and no additional data fetching merely to populate a compact representation.

### Update budget

| Widget | Refresh policy |
|---|---|
| System | Once per second |
| Clock | Once per second |
| Timer | Once per second while running |
| Music | Existing playback notifications and discrete progress updates, maximum once per second |
| World | Once per minute |
| Prayer | Next actual prayer boundary or data change |
| Countdown | Date boundary or configuration change |
| Remaining widgets | Data or user interaction events |

Cache static geometry. Redraw only the affected content.

User-triggered transitions may use the shared animation clock for their finite duration. Routine second-by-second data changes must never start perpetual springs.

---

# C. Settings — A desktop design workspace

## C1. Window architecture

**Yes, remove the visually separate Windows title bar. Keep the native window behaviour.**

Use an extended WPF window frame through `WindowChrome`, retaining native system handling.

Microsoft documents that WindowChrome separates frame functionality from visual presentation, preserving resize regions and normal title-bar behaviours. Windows 11 Snap Layouts also require appropriate maximise-button hit testing. [Microsoft Learn](https://learn.microsoft.com/dotnet/api/system.windows.shell.windowchrome?utm_source=chatgpt.com)

Preserve:

- Dragging and double-clicking the caption.
- Resizing from every edge and corner.
- Native system menu.
- Maximise and restore.
- Snap Layouts on maximise hover.
- Win+Z and Windows snapping shortcuts.
- Alt+Space and Alt+F4.
- Normal Alt+Tab behaviour.
- DPI changes and keyboard focus.

### Window dimensions

| Property | Value |
|---|---:|
| Default width | 1,024 DIP |
| Default height | 720 DIP |
| Minimum width | 480 DIP |
| Minimum height | 420 DIP |
| Restored radius | 20 DIP |
| Maximised radius | 0 DIP |
| Main header | 56 DIP |
| Navigation width | 216 DIP |
| Footer height | 64 DIP |
| Content inset | 28 DIP |

Use the system-managed window shadow and Keel G2 reading surface.

The previous proposed minimum width of 840 DIP would prevent common half-screen arrangements on the owner's display. The lower minimum and responsive navigation address that problem.

## C2. Header

One continuous header across the window.

- Breakwater's original boat icon at X 20, 24 DIP.
- **Breakwater** at X 56, 17 DIP semibold.
- Vertical separator and **Settings** in secondary text.
- Native minimise, maximise and close buttons at the right.
- Remaining blank header area acts as the drag surface.

Do not duplicate the application identity in another title strip.

## C3. Navigation

Use the current ten sections in their existing order.

Group them visually.

### Appearance

- Dock
- Glass
- Motion
- Pinned apps

### Workspace

- Notch
- Home and widgets
- Devices
- Desktop
- Companions

### Information

- About

| Navigation property | Value |
|---|---|
| Rail base | `#0D1013` |
| Divider | White 12%, 1 physical px |
| Outer inset | 12 DIP |
| Row height | 40 DIP |
| Row radius | 10 DIP |
| Glyph | 18 DIP |
| Text | 14 DIP medium |
| Selected fill | White 7% |
| Selected leading index | 3.2 × 20 DIP amber |
| Group gap | 16 DIP |

The selected index moves between rows using `ω=30, ζ=0.88`.

### Settings search

Place a permanent search field at the top of the rail.

- Height 36 DIP.
- Radius 10 DIP.
- Placeholder **Search settings**.
- Shortcut Ctrl+F.
- Native text editing.
- Match setting names, section names and meaningful aliases.

Selecting a result scrolls to the setting and highlights the row for 800 ms using amber at 8% over its background.

When no results exist:

**No matching settings**  
Try another word.

## C4. Responsive behaviour

| Window width | Layout |
|---|---|
| 900 DIP and above | Full navigation, large preview |
| 720–899 DIP | 56 DIP icon rail, compact preview |
| Below 720 DIP | Navigation accessed through header menu; controls stack underneath labels |

At narrow widths the search command remains available through the header.

At a height below 560 DIP, collapse the preview into a 40 DIP expandable row.

Do not introduce horizontal scrolling for ordinary settings content.

---

## C5. Live preview

This is the biggest investment I would make in Settings.

The current desktop already reacts to setting changes. Preserve that. Add an internal preview so the owner can inspect the result even when the Settings window covers the affected surface.

### Standard preview

- Height 204 DIP.
- Radius 18 DIP.
- Width fills the content column.
- Background is a cached miniature of the selected desktop wallpaper when available.
- Never capture other application windows, private content or the Settings window itself.
- Reuse actual Breakwater rendering primitives.

At the upper-right, place three preview-background controls:

- Desktop.
- Light.
- Dark.

Each uses a 28 DIP target.

The light reference is `#F3F4F5`. The dark reference is `#171A1C`.

This lets the owner immediately see whether the glass remains attractive and readable against a white document.

### Preview by section

| Section | Preview content |
|---|---|
| Dock | Actual dock geometry, six real pinned icons, running indicators, one instrument module, handle |
| Glass | Enlarged corner sample, text sample, one dock section and a material panel |
| Motion | A short interactive demonstration of magnification, launch and notch opening |
| Pinned apps | Actual pinned application order and overflow behaviour |
| Notch | Closed music state, idle sliver and expanded silhouette |
| Home and widgets | Actual Home arrangement and selected desktop widget |
| Devices | Current device glyph, supported state and relevant notice |
| Desktop | Miniature application-window geometry, dock reservation and adaptive state |
| Companions | Actual connection states and existing integration indicators |
| About | No live preview |

Motion demonstrations run once on **Replay** or when the relevant motion control changes. Never loop.

Device and companion previews must not invent connection state, battery data or interaction results.

### The Glass page

The current swatches are functional but look like small unrelated material samples. I would turn this into the most impressive Settings page.

Use a split composition inside the preview.

- Left 58% shows the selected dock material over wallpaper.
- Right 42% shows the same material over a white document.
- A draggable 2 DIP vertical divider controls the comparison.
- Divider handle 28 × 36 DIP.
- Double-click returns the divider to 58%.

The comparison uses one material definition on both sides.

Keep **Keel, Silk, Crystal, Obsidian, Frost, Lagoon, Cobalt, Rose and Ember**. Existing owners retain their chosen finishes.

Display them as material specimens.

| Property | Value |
|---|---:|
| Swatch | 76 × 52 DIP |
| Radius | 12 DIP |
| Label | 12 DIP |
| Gap | 12 DIP |
| Selected indicator | 24 × 1.6 DIP amber index |
| Keyboard focus | 2 DIP ivory outline |

Render each using its real material recipe.

No hardcoded decorative gradient standing in for a finish.

---

## C6. Settings rows

Remove the heavy nested blocks visible in the current screenshots.

Use typography and separators to establish groups.

| Element | Specification |
|---|---|
| Page title | 28 DIP semibold |
| Page description | 14 DIP secondary |
| Section heading | 17 DIP semibold |
| Group gap | 24 DIP |
| Simple row | 48 DIP |
| Row with description | 68 DIP minimum |
| Setting name | 14 DIP medium |
| Description | 12 DIP secondary |
| Slider width | 220 DIP |
| Toggle | 40 × 24 DIP inside 44 DIP target |
| Dropdown | 196 × 36 DIP |
| Divider | White 14%, 1 physical px |

For sliders, display the actual measurement with units.

Examples:

- Dock size — `48 DIP`
- Magnification — `1.58×`
- Screen gap — `10 DIP`
- Tint — `74%`
- Motion response — the setting's actual configured unit

Avoid percentages where the owner is actually selecting a physical dimension.

### Inline reset

Hovering or keyboard-focusing a modified setting reveals a 28 DIP reset action alongside that row.

Resetting one property should not change unrelated customisation.

---

## C7. Unsaved changes

Use a persistent footer separated by one fine hairline.

### Clean state

Left:

**All changes saved**

Right:

Reset defaults · Undo · Cancel · Apply

Apply and Undo reflect their actual availability.

### Modified state

Left:

**Previewing 3 changes**  
Apply to keep them.

A short amber index appears beside the message.

Right:

- Reset defaults.
- Undo.
- Cancel.
- Apply.

| Primary button | Value |
|---|---|
| Width | 96 DIP |
| Height | 36 DIP |
| Radius | 10 DIP |
| Fill | `#FFCB78` |
| Foreground | `#111518` |
| Weight | 600 |

### Behaviour

- Every change previews on the live desktop.
- Ctrl+Z undoes the latest change.
- A complete slider drag equals one undo step.
- Ctrl+Enter applies.
- Cancel restores the last applied state.
- Closing with unapplied changes presents **Apply changes?** with Apply, Discard and Keep editing.
- Reset defaults is undoable.
- After Apply, show one 180 ms confirmation transition.

Preserve the same backdrop and window instances when modifying settings. No surface teardown or transient flash.

---

# D. Floating surfaces

## D1. Window previews

The current Spotify example has a small logo surrounded by a large rectangle of empty darkness. This is my biggest criticism of the existing preview.

Design for the actual state of the window.

### Normal live window

| Property | Value |
|---|---:|
| Width | 288 DIP |
| Material | G3 |
| Radius | 18 DIP |
| Padding | 14 DIP |
| Header | 36 DIP |
| Thumbnail | 260 × 146 DIP |
| Thumbnail radius | 10 DIP |
| Window caption | 14 DIP semibold |
| Supporting state | 12 DIP |
| Action row | 40 DIP |
| Dock clearance | 10 DIP |

Preserve the original application's aspect ratio inside the thumbnail.

### Header

- Original icon 20 DIP.
- Application name 15 DIP semibold.
- Window count 12 DIP tertiary, aligned right.
- Close action appears on thumbnail hover and keyboard focus.

### Multiple windows

Show up to four thumbnail columns.

- Column width 236 DIP.
- Gap 12 DIP.
- Thumbnail 216 × 122 DIP.
- One shared exterior glass surface.
- One shared application header.
- Individual captions and close actions.
- Additional windows scroll horizontally.

Retain keyboard traversal and the liquid-neck connection to the invoking application.

### Minimised window without a usable thumbnail

Replace the empty screenshot area with a purposeful 88 DIP identity region.

- Original application icon 44 DIP at X 16.
- Window title at X 76.
- `Minimised` beneath the title.
- Restore button at the right.

For a media application with a confirmed matching media session, show its actual cover, track and playback controls in this region.

Never display unrelated media information in another application's preview.

### Volume control

Retain the existing per-application mixer integration.

- Region height 44 DIP.
- Mute target 32 DIP.
- Track 2.4 DIP high.
- Thumb 3.2 × 14 DIP.
- Percentage 13 DIP tabular.
- Amber track and ivory marker.

Omit the audio region entirely when no relevant audio session exists.

### Bottom actions

Convert the four separate grey buttons into one integrated command row:

**New · Unpin · Mixer · Close**

- Target height 36 DIP.
- Text 12 DIP medium.
- Hover fill white 7%.
- Close becomes `#FF9C95` on hover.
- No permanent button backgrounds.

Hide individual actions when unavailable.

### Motion

| Event | Behaviour |
|---|---|
| Initial application dwell | 350 ms |
| Moving between previews | 85 ms |
| Entrance | ω 27, ζ 0.91 |
| Content reveal | 90–190 ms |
| Exit | 140 ms |
| Pointer departure grace | 250 ms |
| Thumbnail replacement | 120 ms crossfade |

The liquid neck grows from a 12 DIP throat, with 14 DIP junction radii.

The pointer can travel through the entire connecting region without dismissing the preview.

---

## D2. Tooltips

Tooltips should feel like small captions associated with their controls.

| Property | Value |
|---|---:|
| Material | G3 |
| Radius | 9 DIP |
| Minimum height | 30 DIP |
| Horizontal padding | 12 DIP |
| Vertical padding | 7 DIP |
| Maximum width | 280 DIP |
| Primary text | 12 DIP medium |
| Secondary text | 11.5 DIP |
| Edge | White 13%, 1 physical px |
| Shadow | Black 30%, Y 4 DIP, blur 12 DIP |
| Visual separation | 8 DIP |

For dock icons, measure the separation from the top of the magnified icon.

Do not allow the tooltip to enter the icon's visual silhouette.

### Timing

- Ordinary controls: 600 ms dwell.
- Dock application name: 240 ms dwell.
- Subsequent dock icons: 70 ms.
- Entrance: 100 ms opacity, Y +3→0 DIP.
- Exit: 90 ms.
- Width transition: 140 ms.
- Horizontal following: `ω=36, ζ=0.94`.

When the larger window preview appears, remove the tooltip.

Keyboard focus reveals helpful shortcut descriptions after 400 ms.

---

## D3. Pop-up messages

This needs a more deliberate decision than another rounded rectangle floating arbitrarily above the dock.

### Position

Use **one dedicated message position**, horizontally centred above the dock.

With the dock open:

- Bottom of message sits 16 DIP above the resting dock's top edge.
- When magnification or a preview occupies that area, position it 12 DIP above the occupied boundary.

With the dock folded:

- Bottom inset 28 DIP from the physical screen edge.

Messages must not displace the dock or alter the reserved desktop work area.

Use a stable anchor throughout an individual message's lifetime unless a new collision requires movement.

### Informational message

Examples include `Settings applied`, `Connected to headphones` and `Widget returned to Home`.

| Property | Value |
|---|---:|
| Width | Content width, capped at 360 DIP |
| Minimum width | 176 DIP |
| Height | 44 DIP |
| Radius | 14 DIP |
| Material | G3 |
| Horizontal padding | 16 DIP |
| Glyph | 18 DIP |
| Text | 13 DIP medium |
| Display duration | 2,400 ms |

Use a thin amber index beneath the leading glyph for confirmed state changes.

No permanent coloured badges.

### Actionable message

Examples:

**Widget moved to dock**　　 **Undo**

**Headphones disconnected**　　 **Resume**

| Property | Value |
|---|---:|
| Width | 384 DIP |
| Minimum height | 56 DIP |
| Radius | 16 DIP |
| Leading glyph | 20 DIP |
| Main text | 14 DIP medium |
| Supporting text | 12 DIP |
| Action height | 32 DIP |
| Action minimum width | 64 DIP |
| Action colour | `#FFCB78` |
| Action fill | Amber 8% |
| Action radius | 9 DIP |
| Duration | 8,000 ms |

Pause dismissal while hovered or keyboard-focused.

Respect the Windows accessibility message timeout when it requires a longer duration.

The optional Undo availability index is 1.6 DIP high along the lower interior edge. Update it once per second.

Only offer Undo when the underlying action can genuinely be reversed.

### Error message

- Leading warning glyph.
- Error colour `#FF9C95`.
- Neutral explanatory body.
- Retry when meaningful.
- Duration 8,000 ms.

A critical unresolved failure stays available in Breakwater's notification history.

### Motion

| Phase | Behaviour |
|---|---|
| Entrance | Y +8→0 DIP, ω 31, ζ 0.89 |
| Opacity | 0→100%, 125 ms |
| Replacement text | 100 ms crossfade |
| Exit | Y 0→4 DIP, 140 ms |
| Undo confirmation | 180 ms transition |

### Message priority

1. Safety or failure requiring attention.
2. Actionable message.
3. Explicit operation confirmation.
4. Passive information.

Only one message occupies the visible position.

Merge repeated operations from the same source. Do not replace an actionable Undo with an unrelated confirmation.

If the relevant drawer is already open, prefer its inline confirmation.

Avoid duplicate feedback across the notch, toast and Control Center for the same action.

---

# E. Three signature experiences

These are the three moments I would invest the extra engineering effort into.

## 1. The glass comparison

The owner opens Glass inside Settings and drags the divider across a single rendered dock.

On one side, Pebblewick's illuminated harbour appears through the optical edge. On the other, the same glass sits above a completely white working document.

The owner adjusts tint, material and softness and watches both sides respond immediately.

The comparison makes the engineering quality of Keel tangible.

It also gives us an excellent permanent regression-test surface for future material work.

## 2. The same object at three sizes

A user pulls System out of Home.

The three small traces expand into three full sixty-second histories. The typography repositions while the same samples remain visible.

The user drags it into the dock. The traces condense into a compact CPU measurement and miniature history.

There should be no reset, blank state, duplicate sample history or artificial restart.

Apply the same continuity to:

- Prayer's arc and crescent.
- The timer's remaining ring.
- Weather's forecast.
- Music's artwork.
- Audio's indexed volume track.
- Tasks' completion rail.

Reuse the shipped physical docking behaviour. The improvement is **data continuity across the transformation**.

## 3. The application preview that knows what matters

Hover Spotify and see the current track, record artwork, transport and actual application volume.

Hover a minimised editor and see the document identity with a clear Restore action.

Hover a browser with several windows and see useful live thumbnails.

The same surface changes its composition according to the data it legitimately has. Every version retains the same header, material, typography and controls.

That is the difference between implementing window previews and designing something the owner reaches for repeatedly.

---

# F. Three things I would refuse to do

## 1. Fifteen independently animated widgets

No permanent clock sweeps, fake audio waves, decorative weather particles, continuous photographic movement or idle breathing effects.

The harbour and Volt already provide environmental life.

Breakwater should remain perfectly composed at rest.

## 2. Inventing information to improve the composition

No fabricated CPU history, guessed battery levels, simulated device models, assumed calendar appointments, imaginary weather samples or unrelated album art.

A beautiful empty state is a design responsibility.

## 3. Sacrificing native behaviour for visual consistency

No custom window treatment that breaks snapping.

No controls smaller than the minimum interaction target.

No transparent reading surfaces that fail against a white document.

No motion that delays keyboard interaction.

No decorative component that keeps the renderer awake after the user leaves.

---

# G. Implementation order and acceptance

## Build 1 — The widget framework

Implement the single-layer frame, hover controls, placement accessibility, shared typography and redraw scheduling.

Build these six widgets first:

1. System.
2. Clock.
3. Timer.
4. Weather.
5. Prayer.
6. Music.

These cover graphs, precision instruments, informative illustrations, timing and artwork. They establish the reusable drawing library.

## Build 2 — Remaining widgets

Implement Agenda, Tasks, Notes, Devices, Photos, Audio, Countdown, World and Shortcuts.

Complete all Home and compact dock representations.

## Build 3 — Settings

Implement native-compatible extended chrome, responsive navigation, Settings search, comparison preview, controls and transactional footer.

Preserve settings migration and every existing preference.

## Build 4 — Floating surfaces

Implement contextual window previews, minimised fallback, unified tooltips, message positioning and actionable confirmations.

### Final acceptance checklist

- [ ] All 15 widgets appear without repeated category titles.
- [ ] No permanent widget management buttons remain visible at rest.
- [ ] Every widget retains its saved position, size and placement.
- [ ] All widgets have purposeful, truthful empty states.
- [ ] The fifteen widgets remain distinguishable when viewed at half size.
- [ ] System collects genuine history without synthetic samples.
- [ ] Routine widget updates respect their redraw budgets.
- [ ] The dock and Home representations preserve live data across placement changes.
- [ ] Settings works in a half-screen snapped layout.
- [ ] Native maximise hover, snap, resize and system shortcuts remain functional.
- [ ] Glass comparison and live desktop changes use the same material definitions.
- [ ] Undo and Cancel restore the genuine previous state.
- [ ] Minimised applications never produce an oversized empty preview.
- [ ] Actionable messages remain usable with keyboard and pointer.
- [ ] High contrast and reduced motion work across every new presentation.
- [ ] Text remains readable against black, white and saturated wallpaper.
- [ ] No continuous decorative rendering occurs at rest.
- [ ] Existing automated checks remain passing, with new checks covering the redesigned states.
- [ ] Target stationary CPU cost remains within 0.05 percentage points of the current measured baseline on the owner's machine.

---

## Final direction to Claude

For the next review, reproduce the exact fifteen-widget arrangement from the supplied photograph. Keep the same wallpaper, same screen resolution, same scaling and similar sample data.

Include the Settings Glass comparison, a snapped Settings window and the three application-preview states.

I want to judge the before and after without the distraction of a new wallpaper or conveniently chosen data.

**The objective is for the desktop to look expensive even when all fifteen widgets are present, and extraordinary when the owner chooses just three.**
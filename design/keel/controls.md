# BREAKWATER KEEL — Direct Controls

Claude, I want to establish one rule for this release.

**If Breakwater shows a system status, clicking that status should let the owner change it.**

The current Control Center looks substantially better than RC10. The problem is what happens after clicking. A beautiful interface that redirects people into another application halfway through an interaction immediately loses its sense of completeness.

I would completely retire the current twelve-link **Windows settings** panel.

---

# 1. Research and interaction model

## What the other operating systems get right

| Reference | What works | What I would avoid |
|---|---|---|
| [macOS Control Center](https://support.apple.com/guide/mac-help/quickly-change-settings-with-control-center-mchlc9d0e1f2/mac) | Direct access through menu-bar controls, with deeper options behind arrows. | Requiring precision between adjacent small actions. [Apple Support](https://support.apple.com/guide/mac-help/quickly-change-settings-with-control-center-mchlc9d0e1f2/mac?utm_source=chatgpt.com) |
| [iOS Control Center](https://support.apple.com/en-euro/guide/iphone/-iph59095ec58/ios) | Expanding a control reveals contextual detail. | Essential functionality hidden behind long presses and ambiguous radio states. [Apple Support](https://support.apple.com/en-euro/guide/iphone/-iph59095ec58/ios?utm_source=chatgpt.com) |
| [GNOME Quick Settings](https://help.gnome.org/gnome-help/quick-settings.html) | Connected devices, networks and their associated controls live together. | Sending people elsewhere for the complete network list. [help.gnome.org](https://help.gnome.org/gnome-help/quick-settings.html.pt?utm_source=chatgpt.com) |
| [ChromeOS Quick Settings](https://support.google.com/chromebook/answer/10045949?hl=en-en) | Audio output and microphone selection sit beside volume controls. | Burying device selection behind another general-purpose panel. [Chromebook Help](https://support.google.com/chromebook/answer/10045949?hl=en-en\&utm_source=chatgpt.com) |
| [Windows 11 Quick Settings](https://support.microsoft.com/en-us/windows/hardware/bluetooth/pair-a-bluetooth-device-in-windows) | Familiar network and Bluetooth selection without opening the full Settings application. | Extra navigation between status, device management and actual connection. [Microsoft Support](https://support.microsoft.com/en-us/windows/hardware/bluetooth/pair-a-bluetooth-device-in-windows?utm_source=chatgpt.com) |

## My decision — One shared drawer

Use **one panel host, one navigation stack and four specialised drawers**.

Click Wi-Fi in the bar and Wi-Fi opens directly. Click Wi-Fi inside Control Center and the same drawer replaces its interior.

The exterior glass remains stationary during internal navigation.

| Entry point | Behaviour |
|---|---|
| Top-bar icon | Open its drawer directly |
| Same icon again | Close |
| Different top-bar icon | Transition directly to that drawer |
| Control Center row | Navigate into drawer |
| Back | Restore preceding panel and scroll position |
| Escape | Back one level, then close |
| Outside click | Close without cancelling an already submitted operation |

Do not stack a second floating panel beside Control Center.

### New top-bar order

Left to right within the right-hand group:

**Tray · Music · Sound · Bluetooth · Wi-Fi · Battery · Search · Control Center · Date and time**

| Element | Specification |
|---|---|
| Standard target | 32 × 36 DIP |
| Glyph | 16 DIP |
| Gap | 2 DIP |
| Group gap | 10 DIP |
| Battery width | 68 DIP |
| Selected background | White 7%, radius 8 DIP |
| Selected index | 16 × 1.6 DIP amber |

Merge the existing headphones button into **Sound**.

Its glyph changes according to the active output — speaker, headphones, earbuds or display audio.

Bluetooth receives its own permanent button. Preserve the existing status-item customisation.

The Control Center rows and their chevrons open the same drawer. A radio's actual on/off switch lives inside its drawer, preventing accidental disconnection.

---

# 2. Shared drawer specification

## Geometry

Retain the current 408 × 480 DIP exterior.

| Region | Position | Height |
|---|---|---:|
| Top padding | Y 0 | 20 |
| Header | Y 20 | 48 |
| Current state | Y 68 | 56 |
| Scrollable content | Y 124 | 288 |
| Footer | Y 412 | 48 |
| Bottom padding | Y 460 | 20 |

- Horizontal padding 24 DIP.
- Usable width 360 DIP.
- Radius 24 DIP.
- Existing Keel G2 material.
- Panel base `#111518`.
- Hairline `#FFFFFF24`, interpreted as RGBA.
- Primary `#F6F5F0`.
- Secondary `#CACED3`.
- Tertiary `#B8BEC4`.
- Selected/on `#FFCB78`.
- Destructive `#FF9C95`.

### Typography

| Element | Size | Weight |
|---|---:|---:|
| Drawer title | 22 DIP | 600 |
| Primary measurement | 28 DIP | 500 |
| Row title | 14 DIP | 600 |
| Secondary information | 12 DIP | 400 |
| Section heading | 12 DIP | 600 |
| Action | 13 DIP | 600 |
| Pairing code | 32 DIP | 500 |

### Standard row

- Height 48 DIP.
- Glyph area 32 DIP.
- Text begins 40 DIP from row start.
- Trailing action minimum 32 DIP.
- Hover fill white 7%.
- Press fill white 10%.
- Radius 10 DIP.
- Selected row receives a 2.4 × 20 DIP amber leading index.
- Keyboard focus receives the existing 2 DIP focus outline.

Exactly six standard rows fit before scrolling.

No independent glass tiles inside the drawer.

---

# 3. Wi-Fi drawer

This should become the benchmark interaction for the entire feature.

## Header

**Wi-Fi** on the left.

Refresh button and radio switch on the right.

Switch size 40 × 24 DIP inside a 44 DIP interaction target.

## Current connection

The 56 DIP current-state region displays:

- 22 DIP amber signal glyph.
- Network name.
- `Connected · Secured`.
- A 32 DIP more-actions button.

Clicking the current connection expands its details inline.

Available actions:

- Disconnect.
- Copy IP address.
- Connection details.
- Forget network.

Forget requires confirmation and uses destructive styling.

## Network order

1. Current connection, pinned above the list.
2. Available saved networks.
3. Available secured networks.
4. Available open networks.
5. Hidden network entry.

Within each group, order by signal strength.

Each network row shows:

- Four-level signal symbol.
- Network name.
- Secondary information such as `Saved · Secured`.
- Lock where applicable.
- Trailing action on hover or keyboard focus.

Do not show signal percentages by default.

### Interaction

| Network | Click behaviour |
|---|---|
| Saved | Connect immediately |
| New secured | Expand password entry |
| Open | Expand confirmation |
| Current | Expand connection details |
| Enterprise | Explain additional authentication |

Footer: **Saved networks** and a refresh-age indicator.

### Scanning

Display the previous available list immediately and start a refresh when the drawer opens.

- Manual refresh cooldown 5 seconds.
- Automatic refresh every 20 seconds while visible.
- Stop refresh immediately when closed.
- Never reorder rows underneath the pointer while someone is interacting.

Windows documents asynchronous scan completion and a four-second scan requirement for certified drivers. Keep the current list usable while waiting. [Microsoft Learn](https://learn.microsoft.com/en-in/windows/win32/api/wlanapi/nf-wlanapi-wlanscan?utm_source=chatgpt.com)

---

# 4. Bluetooth drawer

## Header

**Bluetooth**, radio switch, refresh action.

## Current-state region

Display the active audio device first, otherwise the connected-device count.

Example:

**Headphones**  
Connected for audio · 82%

Use the actual device information and available battery estimate.

## Device list

Order:

1. Connected audio devices.
2. Connected input devices.
3. Other connected devices.
4. Previously paired devices.
5. Nearby devices after discovery is requested.

Rows remain 48 DIP high.

| Device type | Leading symbol | Primary action |
|---|---|---|
| Headphones | Headphones | Connect or use for sound |
| Earbuds | Earbuds | Connect or use for sound |
| Speaker | Speaker | Connect or use for sound |
| Keyboard | Keyboard | Details |
| Mouse | Mouse | Details |
| Phone | Phone | Details |
| Other | Generic device | Details |

Battery appears on the right only when supplied by the device.

Never invent a battery percentage.

### Footer

**+ Add a device**

Clicking replaces the list with nearby devices while preserving paired-device state.

Discovery runs for 30 seconds. Provide `Search again` after it finishes.

### Pairing

Selecting an unpaired device expands a confirmation area.

- Product glyph 40 DIP.
- Device name 17 DIP semibold.
- Pairing code 32 DIP, tabular.
- Code character spacing 2 DIP.
- Pair and Cancel controls 36 DIP high.

**Windows limitation:** Microsoft documents that desktop Bluetooth pairing always involves a system consent dialog. Let Windows own the required consent. Keep Breakwater open behind that dialog and resume when it returns. Do not display a second duplicate consent prompt. [Microsoft Learn](https://learn.microsoft.com/en-us/windows/apps/develop/devices-sensors/pair-devices?utm_source=chatgpt.com)

### Important engineering distinction

Bluetooth has three separate states:

- **Paired** — Windows remembers the device.
- **Connected** — the device has an active connection.
- **In use** — Windows is actually routing audio through it.

Show all three accurately.

I would not yet promise forced Bluetooth audio reconnection. Microsoft's documented `AudioPlaybackConnection` supports streaming audio **into the PC** from remote devices. It does not establish that Breakwater can force outgoing headphone reconnection. [Microsoft Learn](https://learn.microsoft.com/en-us/windows/uwp/audio-video-camera/enable-remote-audio-playback?utm_source=chatgpt.com)

Prove that operation against the owner's actual hardware before exposing it.

For mice and keyboards, preserve automatic connection behaviour. Never pretend a manual connect operation succeeded.

---

# 5. Sound drawer

**This would be my first engineering prototype.** It solves one of the most frequent laptop frustrations.

## Current-state region

- Active output glyph.
- Active endpoint name.
- Mute control.
- Current output volume percentage.
- Full-width indexed volume track.

## Navigation

Three equal-width tabs at the top of the scrollable region.

| Tab | Width |
|---|---:|
| Output | 120 DIP |
| Input | 120 DIP |
| Apps | 120 DIP |

Height 36 DIP. Selected tab has the Keel amber index.

### Output

Five 48 DIP rows fit beneath the tabs.

Display:

- Current output.
- Connected headphones and earbuds.
- Speakers.
- HDMI and display audio.
- Other available endpoints.

Clicking an available device should switch sound directly.

The device illustration currently shown by Breakwater moves behind the trailing Details action. It should never intercept the primary selection.

On confirmed output switching, display `In use` and move the amber index.

### Input

Same structure.

- Microphone name.
- Input mute.
- Input volume.
- Real input-level meter when available.

The meter uses 16 segments, each 3 DIP wide, with 2 DIP gaps. Update at 20 Hz only while the Input tab is visible.

Do not start a microphone recording merely to populate a decorative meter. Use available endpoint metering and respect microphone privacy.

### Apps

Rows are 80 DIP tall. Three fit beneath the tabs.

Each contains:

- Original application icon, 28 DIP.
- Application name.
- Mute button.
- Volume percentage.
- Individual 2.4 DIP amber volume track.

Group sessions belonging to the same application where reliable identification exists.

Core Audio officially supports session volume and mute controls for shared-mode audio. [Microsoft Learn](https://learn.microsoft.com/en-us/windows/desktop/CoreAudio/volume-controls?utm_source=chatgpt.com)

### Engineering gate

I could verify endpoint enumeration, volume control and default-device change notifications. I could not verify a supported public desktop API for changing the system-wide default playback and recording devices. Common implementations use an undocumented interface. [Microsoft Learn](https://learn.microsoft.com/windows/win32/coreaudio/relevant-device-notifications-for-stream-routing?utm_source=chatgpt.com)

Treat switching as a compatibility experiment until proven.

If unsupported, provide **Choose output in Windows ↗** using the native sound-output flyout, available through Win+Ctrl+V, instead of opening the full Settings application. [Microsoft Support](https://support.microsoft.com/en-us/accessibility/windows/keyboard-shortcuts-in-windows?utm_source=chatgpt.com)

Never display an amber selection until Windows confirms the actual endpoint.

---

# 6. Battery and power drawer

## Header

**Battery**

## Current-state region

Use a genuine measurement as the hero.

**82%**  
2 hr 18 min remaining

- Percentage 28 DIP Display Medium.
- Battery outline 48 × 24 DIP.
- Charge fill proportional to reported capacity.
- Plugged-in indicator when appropriate.

When Windows provides no reliable estimate, display `On battery` or `Plugged in`.

## Scrollable content

| Control | Height |
|---|---:|
| Energy saver status | 48 DIP |
| Power mode heading | 32 DIP |
| Best power efficiency | 44 DIP |
| Balanced | 44 DIP |
| Best performance | 44 DIP |
| Display brightness | 76 DIP |

Exactly 288 DIP.

The selected power mode receives an amber index and checkmark.

Maintain separate plugged-in and battery choices. Windows provides documented desktop power-mode APIs for AC and battery operation. The effective mode may still be overridden by system policy or other power conditions. [Microsoft Learn](https://learn.microsoft.com/en-us/windows/win32/api/powrprof/nf-powrprof-powersetuserconfiguredacpowermode?utm_source=chatgpt.com)

When overridden, show:

> Balanced selected · Windows is managing performance.

Windows also exposes charging and energy-saver information. [Microsoft Learn](https://learn.microsoft.com/en-us/windows/desktop/api/Winbase/nf-winbase-getsystempowerstatus?utm_source=chatgpt.com)

**Unverified:** Changing system Energy Saver directly through a supported interface in this unpackaged build. Ship its honest current status until verified.

Footer: **Battery details** opens a local summary containing available battery health, charging information and supported capacity readings.

Forty fabricated readings are worse than three accurate ones.

---

# 7. Exact state language

Use inline states. Avoid modal errors unless Windows itself requires one.

| State | Exact wording | Action |
|---|---|---|
| Wi-Fi scanning | Looking for networks… | Cancel |
| Bluetooth scanning | Looking for nearby devices… | Stop |
| No networks | No networks nearby. | Scan again |
| No Bluetooth devices | No devices found. Make sure your device is ready to pair. | Search again |
| Radio off | Wi-Fi is off. | Turn on |
| Bluetooth off | Bluetooth is off. | Turn on |
| Hardware unavailable | No Bluetooth adapter detected. | Check again |
| Connecting | Connecting… | Cancel |
| Connected | Connected | Details |
| Saved | Saved | Connect |
| Wrong password | That password didn’t work. Try again. | Join |
| Out of range | This network is no longer in range. | Scan again |
| Lost connection | Connection lost. | Reconnect |
| No internet | Connected, no internet. | Check again |
| Possible captive portal | This network may need a sign-in. | Open sign-in page ↗ |
| Location permission | Windows needs location permission to show nearby networks. | Allow access |
| Permission previously denied | Network access is blocked by Windows. | Review permission ↗ |
| Managed policy | Your organisation manages this setting. | None |
| Already busy | Another connection is in progress. | Wait |
| Device unavailable | Device unavailable. Wake it and try again. | Retry |
| Pairing code | Does this code match the one on your device? | Pair / Cancel |
| System pairing | Complete pairing in the Windows prompt. | Cancel |
| Pairing rejected | Pairing was cancelled. | Try again |
| Pairing timeout | The device didn’t respond. | Try again |
| Audio unavailable | This device isn’t available for sound yet. | Check again |
| Enterprise network | This network needs a work or school sign-in. | Continue in Windows ↗ |
| Unknown battery | Battery level unavailable. | None |
| Unsupported action | Windows doesn’t allow this control here. | Relevant native route |
| General failure | Couldn’t connect. Try again. | Retry |

State treatments:

- Neutral guidance uses `#CACED3`.
- Active, connected or selected uses amber.
- Failure uses `#FF9C95` with an explanatory glyph.
- Supplementary information uses `#B8BEC4`.
- Every state has a readable text equivalent.

Only show specific failure wording when the underlying result establishes that cause.

Newer Windows Wi-Fi privacy rules can deny network-list and scan requests without location consent. Handle this separately from radio-off and missing-hardware states. [Microsoft Learn](https://learn.microsoft.com/windows/win32/nativewifi/wi-fi-access-location-changes?utm_source=chatgpt.com)

Windows' constrained-connectivity state can indicate a captive portal. It does not establish that every limited connection needs a hotel login. [Microsoft Learn](https://learn.microsoft.com/en-us/uwp/api/windows.networking.connectivity.networkconnectivitylevel?view=winrt-28000\&utm_source=chatgpt.com)

---

# 8. Joining a new Wi-Fi network

This interaction should be exceptionally easy.

### Step 1 — Select

Click the secured network.

The selected row remains anchored while rows beneath it move down. Expand its total height from 48 to 184 DIP.

### Step 2 — Enter password

- Field width 336 DIP.
- Height 40 DIP.
- Radius 10 DIP.
- Background `#0D1013`.
- Label `Password`.
- Text 14 DIP.
- Reveal icon target 36 DIP.
- Focus outline 1.6 DIP amber.

Automatically focus the password field.

Support Ctrl+V, right-click paste, Enter to join and Escape to cancel.

The eye button toggles visibility. Restore masking when the field loses focus.

Below the field:

- `Connect automatically` checkbox, unchecked for a new network.
- Cancel and Join buttons, 88 × 36 DIP.
- Join fill `#FFCB78`, dark text `#111518`.

### Step 3 — Join

Disable duplicate submission.

Replace Join with `Connecting…` and animate the selected row's index.

Allow the owner to dismiss the drawer without losing the submitted operation.

### Step 4 — Wrong password

Keep the network expanded.

- Display the error below the field.
- Restore focus.
- Select the existing password so it can be replaced immediately.
- Do not shake the field.
- Do not require the owner to select the network again.

### Step 5 — Success

Collapse the password area. Promote the connection into the current-state region after confirmation.

Windows owns the saved network profile. The Native Wi-Fi API supports saving temporary connection profiles. [Microsoft Learn](https://learn.microsoft.com/en-us/windows/win32/api/wlanapi/nf-wlanapi-wlansavetemporaryprofile?utm_source=chatgpt.com)

Breakwater must never persist or log the password, diagnostic profile XML containing it, or clipboard contents. Clear password state on cancellation, success and destruction of the form.

For open networks, replace the password form with:

> This network is open. Other people nearby may be able to see unprotected traffic.

Buttons: **Cancel** and **Connect**.

---

# 9. Motion — The connection should feel satisfying

## Drawer entrance

| Element | Motion |
|---|---|
| Glass origin | Centre of invoking bar icon |
| Starting Y | −8 DIP |
| Position spring | ω 28, ζ 0.91 |
| Opacity | 0→100%, 120 ms |
| Content reveal | 55–180 ms |
| Closing | 145 ms |

Keep WPF text at native size.

## Internal drawer navigation

The outer panel remains completely stationary.

- Old page travels 14 DIP left, opacity 100→0%, 110 ms.
- New page enters from 18 DIP right, opacity 0→100%, 190 ms.
- Easing `(0.20,0.80,0.20,1)`.
- Back navigation reverses direction.

## Expanding a network

- Height spring `ω=27, ζ=0.91`.
- Password field fades in between 35% and 85% expansion.
- Neighbouring rows follow the same geometry.
- Keep the selected network visible by adjusting scroll position.

## Connecting — The moving index

Replace the spinner with Breakwater's signature amber line.

A 32 DIP horizontal track appears underneath the selected device name.

- Track thickness 1.6 DIP.
- Track colour white 16%.
- Moving amber segment 10 DIP.
- Segment travels 22 DIP.
- Duration 840 ms.
- Easing `(0.45,0,0.55,1)`.
- Reverse direction on every cycle.

Run only while the operating-system operation remains pending.

## Connected — The satisfying moment

| Time | Action |
|---|---|
| 0–120 ms | Moving segment fills the track |
| 90–220 ms | Amber index settles into the selected row's leading edge |
| 120–280 ms | Checkmark draws at the right |
| 180–320 ms | Supporting text changes to Connected |
| 320–700 ms | Brief white 5% surface highlight fades away |

The connected symbol on the top bar updates simultaneously.

No toast if the drawer is already visible.

If dismissed during connection, show a single compact notch confirmation for 1,600 ms.

### Accessibility

- Reduced motion uses immediate geometry changes and an 80 ms text crossfade.
- Pending state uses a stationary amber index and `Connecting…`.
- High contrast uses system selection, focus and text colours.
- Battery saver suppresses the moving segment.
- Narrator announces the operation result once.
- Never run connection animations after the operation has ended.

---

# 10. Shortcuts worth keeping

Do not overload every icon with different secret behaviours.

| Gesture | Result |
|---|---|
| Wheel over Sound | Volume ±2% per notch |
| Middle-click Sound | Mute or restore output |
| Wheel over Battery | Brightness ±5% per notch |
| Right-click Sound | Open Apps mixer directly |
| Right-click Bluetooth | Open Add a device |
| Right-click Wi-Fi | Open Saved networks |
| Hold a device row for 450 ms | Reveal its details and management actions |

Every shortcut also exists as a visible control.

After 650 ms hovering, show a two-line tooltip.

**Sound · 38%**  
Scroll to adjust · Middle-click to mute

Suppress the tooltip when a drawer is open.

### Keyboard

- Arrow keys navigate.
- Enter activates.
- Space operates switches.
- Shift+F10 opens row actions.
- Escape closes the current level.
- Printable characters filter the visible network or device list, except while editing a field.

### Breakwater Search

Support these commands through the existing Search surface.

| Query | Result |
|---|---|
| `wifi home` | Matching networks |
| `connect airpods` | Matching paired devices |
| `sound speakers` | Matching playback endpoints |
| `mic` | Input selection |
| `mute spotify` | Spotify's active audio session |
| `volume 30` | Set master volume to 30% |
| `brightness 50` | Set brightness to 50% |
| `power balanced` | Select Balanced |
| `battery` | Battery drawer |

Show the resolved action before execution. Execute on Enter.

Never connect, disconnect, forget or change settings simply because the owner typed a query.

---

# 11. What replaces the twelve-link panel?

Rename it **System controls**.

I would preserve its accessibility through the Control Center footer while turning it into a directory of working Breakwater controls.

| Existing link | New destination |
|---|---|
| Sound | Sound → Output |
| Volume mixer | Sound → Apps |
| Bluetooth | Bluetooth drawer |
| Wi-Fi | Wi-Fi drawer |
| Display | Local display controls |
| Microphone | Sound → Input |
| Notifications | Local notification centre |
| Focus | Existing Focus page |
| Taskbar | Breakwater Studio → Desktop & Dock |
| Power | Battery drawer |
| Clipboard | Existing Clipboard page |
| Colours | Breakwater Studio → Appearance |

Preserve access to the original Windows-specific settings through a secondary **Advanced in Windows ↗** section. Never change the meaning of a Windows setting silently.

### Display controls

Bring these into Breakwater:

- Brightness.
- Active monitor selection.
- Resolution.
- Refresh rate.
- Supported display modes.

Windows provides documented brightness and display-mode interfaces, although availability varies by monitor and driver. [Microsoft Learn](https://learn.microsoft.com/en-us/windows/win32/wmicoreprov/wmisetbrightness-method-in-class-wmimonitorbrightnessmethods?utm_source=chatgpt.com)

Resolution and refresh-rate changes require a **15-second automatic rollback** unless explicitly confirmed. Test supported modes before applying.

Keep Night light as an explicitly labelled Windows exception until direct control is proven.

### Calendar

Remove the permanent implementation explanation currently underneath Today.

The owner does not need to read about application packaging every time they check the date.

Replace it with:

**Notifications**

> Breakwater alerts appear here.

**View all Windows notifications ↗**

Use the native notification centre.

Microsoft's notification listener requires an application manifest capability and user consent. Treat complete third-party notification integration as a future packaging decision. [Microsoft Learn](https://learn.microsoft.com/en-us/windows/uwp/controls-and-patterns/tiles-and-notifications/notification-listener?utm_source=chatgpt.com)

### Tray

Preserve the native tray overflow. Reproducing every other application's custom tray interactions is outside the scope of this release.

---

# 12. Ten other moments worth fixing

These are ranked by expected everyday benefit relative to engineering effort.

| Rank | Daily frustration | Breakwater solution | Impact | Effort |
|---:|---|---|---|---|
| 1 | Joining a meeting with the wrong microphone | **Call check** — one compact view showing current output, microphone, mute and live input level | 10/10 | Low |
| 2 | Removing headphones and unexpectedly blasting music through speakers | **Safe handoff** — optional pause when a personal listening device disconnects, with Resume | 10/10 | Medium |
| 3 | One application is much louder than everything else | **App volume on hover** — reveal a volume track in the existing dock window preview | 9/10 | Low |
| 4 | Switching between headphones and speakers repeatedly | **Previous output** — one action to restore the last available output | 9/10 | Low once routing works |
| 5 | Forgetting a mouse, keyboard or headset is nearly empty | **Accessory battery warning** — one notification at 15%, another at 5%, only when genuine battery data exists | 9/10 | Low |
| 6 | Walking into a café and wondering why the internet is broken | **Sign-in detection** — a compact notch action when Windows reports a likely captive portal | 9/10 | Medium |
| 7 | Plugging in a monitor and changing the same settings every morning | **Display memory** — offer to restore the last confirmed monitor configuration | 9/10 | Medium |
| 8 | Power adapter is connected but the laptop is losing charge | **Charging insight** — identify sustained discharge while plugged in, without guessing the cause | 8/10 | Medium |
| 9 | Connecting a projector and accidentally exposing private information | **Presentation detection** — offer one-click concealment of lyrics, notifications, clipboard and personal widgets | 9/10 | Medium |
| 10 | Leaving the desk with music playing and private surfaces visible | **Lock and pause** — one action that pauses supported media, conceals private surfaces and locks Windows | 8/10 | Low |

### The one I would build immediately after these drawers

**Call check.**

Imagine the owner is about to join Teams.

One click on Sound shows:

- Output — Headphones.
- Microphone — Laptop array.
- Input-level movement.
- Microphone mute.
- Test sound.
- Previous output.

No navigating four different applications to establish why someone cannot hear them.

It should also indicate that an application may have its own device override. Breakwater must distinguish the Windows default from the device actually selected inside Teams.

That small distinction would prevent a remarkable amount of frustration.

---

# 13. Engineering reality check

I would put these capabilities through a targeted prototype before building the complete drawer behaviour.

| Capability | Confidence | Release decision |
|---|---|---|
| Wi-Fi discovery and saved profiles | High, subject to permission | Build |
| New WPA2/WPA3-Personal connections | High, verify security profiles and hardware | Build |
| Wi-Fi radio switching | Conditional on policy and hardware | Verify |
| Bluetooth enumeration and pairing | High, requires Windows consent | Build |
| Forced Bluetooth audio reconnection | Unverified | Prototype |
| System default output and input switching | Compatibility-sensitive | Prototype |
| Per-application volume and mute | High for shared-mode sessions | Build |
| Battery reporting | High | Build |
| AC/DC power mode selection | Documented, verify target build | Build |
| Energy Saver switching | Unverified | Read-only initially |
| External monitor brightness | Hardware-dependent | Capability detection |
| Resolution and refresh rate | Supported with validation | Later release |
| Night light | Direct control unverified | Explicit external exception |
| All applications' notifications | Packaging and permission dependency | Defer |

Windows radio changes can be denied or overridden by hardware or system policy even when an application has requested access. Verify actual state after every request. [Microsoft Learn](https://learn.microsoft.com/en-us/uwp/api/windows.devices.radios.radio.setstateasync?view=winrt-26100\&utm_source=chatgpt.com)

The key rule throughout this release is **requested state and confirmed state must remain separate.**

---

# 14. Order of work

## Keel 12.4 — Direct Controls

This is the next version I would commit to building.

### Stage 0 — Capability experiments

Before substantial UI work, prove on the owner's PC:

1. Wi-Fi permission, scanning and connection.
2. Bluetooth pairing consent.
3. Reconnecting the owner's headset.
4. Switching actual Windows output and microphone.
5. Application volume changes.
6. Power-mode readback.
7. Brightness readback.

Document supported, blocked and unavailable capabilities.

### Stage 1 — Shared drawer

Build once:

- Panel navigation.
- Header and back behaviour.
- Six-row viewport.
- Live state subscriptions.
- Inline confirmation.
- Error treatments.
- Connection index animation.
- Keyboard and Narrator support.

### Stage 2 — Daily controls

Ship:

- Wi-Fi discovery, join, disconnect and forget.
- Bluetooth discovery, pairing and device management.
- Proven Bluetooth connection operations.
- Sound selection where proven.
- Microphone controls.
- Application mixer.
- Battery status and supported power modes.
- Brightness.
- New top-bar order.
- Redesigned System controls directory.
- Cleaner Calendar notification treatment.
- Discoverable shortcuts and Search integration.

### Stage 3 — Release gates

The next version passes only when:

- [ ] A saved network connects without opening Windows Settings.
- [ ] A new secured network can be joined and a rejected password corrected in place.
- [ ] Denied location permission produces an actionable explanation.
- [ ] Bluetooth pairing returns correctly from Windows consent.
- [ ] Connecting and routing audio are represented independently.
- [ ] Playback through the selected output is verified physically.
- [ ] An application's volume changes without changing another application's volume.
- [ ] Battery and power information updates after plugging and unplugging.
- [ ] No unsupported operation displays success.
- [ ] Keyboard-only navigation completes every supported primary flow.
- [ ] Closing drawers stops unnecessary scanning and rendering.
- [ ] Existing dock, lyrics, widgets, notch and fullscreen behaviours remain intact.

## Keel 12.5 — Everyday conveniences

Build Call check, previous output, per-app dock volume, accessory warnings, safe headphone handoff and captive-portal assistance.

## Keel 12.6 — Display and environment

Build display-mode management, rollback protection, display memory, presentation detection and charging insights.

Defer complete Windows notification ingestion until the packaging implications have been evaluated.

---

**My final design instruction:** measure this feature in clicks.

Connecting to a saved Wi-Fi network should take two clicks. Switching to available headphones should take two. Muting Spotify should take two through the mixer shortcut. Checking remaining battery should take one.

When the owner reaches for the top bar, Breakwater should already be the destination.
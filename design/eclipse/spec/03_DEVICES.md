# 03  /  Real device detection and product previews

**Release blocker.** The reported symptom is a missing connected-headset preview. It must work while the audio list is closed. An ordinary text-and-glyph first paint is required even when artwork, battery and now-playing metadata are all absent.

Press D in the design reference, select Try a connection → Tide One → Try connection, then rotate or replay it. Try a named model without a clip. The 72 frames at fixtures/TideOne are a fictional development fixture. AirPods and other products require their own verified assets. Only ship sample devices in an isolated demo. Never use the browser device list as the native source of truth.

## Two different questions

1. Which device just became available? Display its own name even when Windows keeps speakers as the default.
2. Where will sound go? Display the confirmed Windows default output and call role separately. App-specific routes can differ. Only say “Playing” when a live audio session identifies that endpoint.

Example sequence with the audio panel closed

| Windows observation | Card and detail |
| --- | --- |
| Breakwater starts with a headset already active | Populate the list and rail immediately. Show one compact “Current output” for the actual headset default, once per app launch. Keep other active outputs available on click. No parade of saved or paired devices. |
| soundcore A20i becomes active and Speakers stays default | Show “soundcore A20i · Connected” when the connection is confirmed. Say “Available” if only endpoint availability is known. Secondary text reads “Output remains Speakers”. |
| A20i becomes the multimedia default moments later | Update the same card in place to “Default output”. Avoid another introduction. |
| A call activates the hands-free profile | Update the role to Calls on the same physical device. Keep the model and rotation phase stable. |
| User switches default to a second already-active headset | A new route event updates the card even without an endpoint-added event. |
| The current headset disappears | Cancel old media work. Re-read the default before saying where audio went. “No active output” is valid if there is none. |
| Headset connected with no media | Render the real device label and category glyph in the first paint. No blank stage or endless loading state. |

## Trace the installed application first

The previously reviewed Windows checkout was at 697be5c. Check the current revision before making changes. The following are investigation points from that earlier revision, not a confirmed native root cause.

- In src/Breakwater/Audio.cs inspect render endpoint enumeration, state callbacks and default-device changes. Check startup order and retain notification registration for the service lifetime. No panel should have to be opened for detection to start.
- In Devices.cs around line 90 check the Audio.Changed subscription and its ReferenceEquals guard against Audio.Endpoints. An unchanged container reference cannot establish unchanged state. Confirm that a route-only change and a state change on the same ID both reach reconciliation. The settle timer must not starve under regular volume or media updates.
- In Shell.cs around lines 184 and 238 follow Devices.Arrived → OnArrived → arrival.Card. At the reviewed revision, the dock glint and bridge event could run even if the arrival card was suppressed by Desktop.Fullscreen.Count or Scenes.Quiet. Record the exact suppression reason. Check if an ordinary maximized window is misclassified, if another monitor is fullscreen or if the last scene left Quiet enabled. Verify the screen chosen by Shell.Build instead of unconditionally anchoring the new surface to use[0].
- In DevicePanels.cs inspect DevicesPanel.Refresh, Arrival.Card, Gone, dismissal timer, artwork stage and ownership across Shell.Screens. Ensure a stale audio update cannot dismiss a new card. Verify overlay bounds, alpha, z-order, DPI, hit-testing and focus. A failed decoder must only replace the artwork, never the entire surface.
- If the panel has the correct name and no pop-up appears, prioritize event delivery, policy and presentation. If the name is absent or wrong, prioritize enumeration and identity. If text is correct and the image is missing, prioritize asset mapping, decoding and the first frame.

Add a local diagnostic view with “Refresh devices”, “Replay current output” and “Test connection card”. Test mode must use an injected snapshot with a clear Demo tag and must never change the selected route. Replay uses the real snapshot and skips only deduplication. The log should include elapsed time, anonymous per-run device key, event kind, old and new state, role changes, reconciliation generation, card shown or suppression reason, media result and dismissal reason. Exclude raw IDs, MACs, serials, titles and device owner names.

## Native data path

1. Register a long-lived IMMNotificationClient on IMMDeviceEnumerator before the first inventory. Observe OnDeviceAdded, OnDeviceRemoved, OnDeviceStateChanged, OnPropertyValueChanged and OnDefaultDeviceChanged. Keep callbacks nonblocking. Queue reconciliation on the appropriate COM worker. Publish immutable snapshots with monotonic revision to the WPF dispatcher.
2. Re-enumerate eRender devices and resolve eMultimedia, eConsole and eCommunications independently. The default may be null. Distinguish ACTIVE, UNPLUGGED, DISABLED and NOTPRESENT. A remembered Bluetooth pairing or capture endpoint alone cannot prove audio is connected. Use DeviceInformation / device watcher data for association and connection evidence when available. Interpret USB receiver and analog jack presence conservatively.
3. Coalesce correlated events for about 250–350 ms with a bounded deadline. If labels arrive late, show the known class immediately, then re-read at bounded intervals. After initialization, wake, audio service recovery, Bluetooth restart or display reconfiguration, resubscribe if necessary and reconcile. Make identical snapshots cheap and suppress repeated arrivals. Recheck identity after each await. Reject stale completions even when the UI closes and reopens.
4. Prefer verified physical association and a trustworthy nonempty ContainerId. Handle stereo, hands-free and microphone profiles. Never merge by display name alone or a shared PC container. Allow a short 1.2 s disappearance grace during profile changes. Preserve separate physical headsets of the same model. Detect reactivation of an existing endpoint ID. A per-device generation invalidates old timers, media and volume writes.
5. Diff the last confirmed snapshot against the new state. Route changes and fresh availability are separate events. A new non-default headset must not be replaced in the card by the old default. Default-only changes, reconnection of a saved device, and initial discovery all require coverage. Do not wait for a Bluetooth advertisement or a battery report. Keep the actual output and available devices accessible during Focus and fullscreen.
6. Avoid the Settings rebuild path entirely. Use one reusable non-activating surface per eligible screen. In ordinary desktop use, default to showing connection cards. Honor intentional quiet mode. Scope fullscreen suppression to the affected screen. On suppression, update the rail and keep the latest event in Audio devices for manual replay. Never steal focus from games or calls. Do not replay a backlog.
7. Preserve a working, keyboard-accessible “Windows Sound” path for routing. No automatic route change, unsolicited playback, recording, or volume changes on connect.

## Appearance and movement

- Present arrival INSIDE the central Eclipse activity surface. A single edge-attached notch expands from its current geometry to the device page. Use the normal 422 DIP desktop width, 21 DIP horizontal inset, up to 166 DIP media stage, 21 DIP title and route text. The upper-right headphones button stays a shortcut to the device list. Never show a second arrival toast on top of this. Match design/states/20-device.jpg and 15-device-list.jpg.
- Retarget the in-flight mask with the same timing as music. Auto-collapse after 4.8 seconds unless hovered, focused, dragged or pinned. Pause timeout during interaction. A newer generation owns dismissal. An active call retains priority. Nonessential arrivals wait while the user is typing or confirming a power command. Use a quiet badge during suppression, then reconcile current state without replaying a backlog.
- Render the fallback synchronously. Crossfade a verified clip only once its first frame is ready. Play once on entry and provide Replay. For a turntable, one revolution takes about 2.2 s, then rests. Drag or use arrow keys in the expanded view only. Cancel decoding offscreen. Follow Windows reduced-motion and power preferences. No audio from product media.
- Pair model-specific assets only to reliable product and variant matches or a user-confirmed binding. Store approved bindings locally across launches. For Apple use only the correct original Apple setup footage supplied for that model. Never generate an imitation. For other brands use matched product clips, licensed 3D or real multi-angle frames. A static class glyph is the fallback. No invented battery values. Allow replacing, replaying and forgetting an asset. Never display Tide One as a real device.

## Required evidence before calling this fixed

- Build and run native tests using injected snapshots for cold start, closed panel, duplicate callbacks, same endpoint reactivation, stereo to calls, simultaneous devices, unplug during animation, audio service recovery, stale decoder, no default, screen change, Focus, fullscreen and ordinary maximization.
- Demonstrate the installed Windows build with a real headset. Record the Windows Sound name, whether the headset became default, the resulting card, the detail view and reconnect. Repeat without a clip. Confirm that the first paint appears without waiting for artwork and one physical attach produces one introduction. Run at least five reconnect cycles. Report event-to-first-paint timing and any suppressions. Do not call browser fixtures a Windows test.
- Verify the card after editing Size and Gap, after Cancel and Apply, and after waking from Sleep in a supervised session. The shell must not restart merely to show a device.
- Report separately whether Windows detected it, whether the card rendered and whether matching artwork was available. Provide the actual failing stage, files changed, build commands and remaining untested devices. Preserve the existing Start and settings requirements.

## References

[Windows endpoint notifications](https://learn.microsoft.com/en-us/windows/win32/api/mmdeviceapi/nn-mmdeviceapi-immnotificationclient) · [Endpoint states](https://learn.microsoft.com/en-us/windows/win32/coreaudio/device-state-xxx-constants) · [Default output changes](https://learn.microsoft.com/en-us/windows/win32/api/mmdeviceapi/nf-mmdeviceapi-immnotificationclient-ondefaultdevicechanged) · [Physical device containers](https://learn.microsoft.com/en-us/windows-hardware/drivers/install/container-ids) · [Browser enumeration limits](https://developer.mozilla.org/en-US/docs/Web/API/MediaDevices/enumerateDevices)


## Other devices and durable bindings

For USB receivers, keyboards, mice, controllers, docks and external drives, use the relevant PnP or supported device provider and the same visual contract. Do not treat receiver presence as proof that a wireless accessory is connected. Analog jacks often identify only the port. Say Wired headphones or the actual Windows port label when the product is unknown. One physical Bluetooth attachment with multiple services gets one introduction. Redact names and content when locked or presenting.

Keep a versioned, per-user catalog. A verified match specifies maker, model, generation, variant or colour when material, supported identifiers, media source, local path, poster, dimensions, asset version, approval and provenance. An explicit device-specific binding wins over an automatic match. Unknown variants get a glyph. Do not infer identity from a renamed endpoint, substring, appearance or approximate brand. The catalog in fixtures contains empty identifiers by design. Separate imported originals from derived caches. Let the user inspect, replace, forget and replay a binding. Recheck on reconnect. Unbinding never unpairs hardware.

No original Apple setup footage or real manufacturer pack is included. Show the correct Apple original only for its corresponding product and generation, using a user-provided or authorized local source. Preserve timing. Never synthesize an Apple pairing animation or map another device's render to it. For other products support exact authorized clips, turntables or licensed 3D. Accurate battery values require a verified data provider. Support partial left, right and case readings independently, show unknown rather than 0%, and discard stale data. A sample 84% is never a production value.

AirPods require the genuine Apple pairing sequence for the correct model. Preserve the source. Use an authorized original export or a clear recording of the actual iPhone setup sequence. A marketing turntable, an artist redraw, a 3D imitation and another generation's clip all fail the Apple requirement. The examples in the study begin empty. A user-selected local clip is a preview, with no claim of provenance. No iOS footage was available for this delivery.

For an opaque SDR screen recording, crop away account details, names, battery text, buttons and surrounding phone chrome. Keep enough room for all angles and case movement. Check first, middle and last frames. Use an inset surface with the source background colour. Never chroma-key white earbuds. If the source uses HEVC with alpha, preserve the master. Use a decoder that supports the alpha layer and export a composited SDR video or a verified separate alpha plane before using the opaque converter. An unrecognized alpha layer may otherwise appear black. Do not assume that a file extension proves transparency support.

For other brands use a model-matched manufacturer clip, a licensed GLB or a real 36–72 photo turntable. For GLB keep the camera at fixed radius looking at the actual product pivot, with a 32° field of view and soft studio illumination. Frame to 76% width, ease through a 28° reveal and settle at a readable three-quarter angle. In detail view, horizontal drag rotates the real model or scrubs the frame sequence around the vertical axis. Respect the photographer's actual degrees per frame. Do not stretch a single picture to invent a back view. Offer a poster under reduced motion and when battery saver is active. Missing media must never block controls.

## Optional local clip preparation

The helper in tools/Prepare-Clip.ps1 is an optional developer utility for already supplied opaque SDR clips. Review it before use on a Windows test machine with trusted FFmpeg and FFprobe. Keep original masters apart. The utility creates a new muted video and unverified sidecar. It never assigns a device. Check framing, privacy, variant and playback before binding. Never run automatically. Example from the extracted package root with local paths supplied by the operator.

```powershell
.\tools\Prepare-Clip.ps1 -Source .\LocalSource.mov -Output .\NewPreview.mp4 -Model "Exact confirmed model"
```

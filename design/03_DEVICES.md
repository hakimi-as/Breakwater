# 03  ·  Device recognition and original media

## The experience

A new active output sends one glint along the rail. The audio glyph becomes the leading edge of the activity. Show the actual endpoint name immediately. As the card opens, reveal the matched product on a clean stage with a single line of confirmed status, a volume strip and a small Sound settings action. Only include battery values that the device actually reports. Respect the original motion and aspect ratio of every clip.

On reconnect, show a compact acknowledgement for 2.4 seconds. Hover or keyboard focus holds the card. Explicitly opening the device list gives the full view and replay. An ongoing call retains priority. Escape returns to the prior activity. A transient disconnect during a profile change must not replay the introduction.

## Recognition pipeline

1. Subscribe to Core Audio endpoint, default and property changes and a DeviceInformation watcher before taking the initial snapshot. On startup show a quiet inventory. Do not replay every paired device. Refresh after suspend, adapter changes and Explorer restart.
2. Record render and capture endpoints separately. Include transport, form factor, active state, multimedia default, communication default, local container identity, manufacturer, model, hardware IDs and trusted provider fields where available. Do not store serial numbers in logs. Only enumerate Bluetooth discovery on explicit request.
3. Join by nonempty reliable physical ContainerId or verified device association. Accommodate separate stereo, hands-free and microphone endpoints. Ignore shared computer containers. Keep conflicting identities separate. Never merge by a friendly name alone. Keep USB receivers distinct from the headset they may represent.
4. Coalesce a burst for 350 ms, then re-read the active state. Wait up to 1.2 s for profile churn before announcing disconnect. Tag every asynchronous artwork request with the current device and generation. Cancel on replacement. Suppress duplicate notices for the same event, including on resume.
5. Priority for art is explicit local binding to a verified model and variant, trusted vendor model identifier, exact catalog match, then user confirmation of a suggested alias. A friendly name can suggest a family only. Generic analog jacks, virtual outputs and renamed devices may never reveal a product type. Use the Windows label and a static category glyph. Offer “Choose model” and “Forget match”.
6. Keep “Paired”, “Available”, “Connected”, “Default output”, “Calls” and “Playing” separate. A saved endpoint, case opening, proximity or artwork finishing is insufficient proof of routing. Playback requires a matching active audio session. Hide stale readings. Do not infer battery, noise cancellation, ear detection or charging from animation.
7. Keep the registry local and versioned. Identity links can be changed without deleting a pairing. Model overrides should survive app relaunch, be scoped to this user and be invalidated if strong hardware evidence changes.

## Media policy

AirPods require the genuine Apple pairing sequence for the correct model. Preserve the source. Use an authorized original export or a clear recording of the actual iPhone setup sequence. A marketing turntable, an artist redraw, a 3D imitation and another generation's clip all fail the Apple requirement. The examples in the study begin empty. A user-selected local clip is a preview, with no claim of provenance. No iOS footage was available for this delivery.

For an opaque SDR screen recording, crop away account details, names, battery text, buttons and surrounding phone chrome. Keep enough room for all angles and case movement. Check first, middle and last frames. Use an inset surface with the source background colour. Never chroma-key white earbuds. If the source uses HEVC with alpha, preserve the master. Use a decoder that supports the alpha layer and export a composited SDR video or a verified separate alpha plane before using the opaque converter. An unrecognized alpha layer may otherwise appear black. Do not assume that a file extension proves transparency support.

For other brands use a model-matched manufacturer clip, a licensed GLB or a real 36–72 photo turntable. For GLB keep the camera at fixed radius looking at the actual product pivot, with a 32° field of view and soft studio illumination. Frame to 76% width, ease through a 28° reveal and settle at a readable three-quarter angle. In detail view, horizontal drag rotates the real model or scrubs the frame sequence around the vertical axis. Respect the photographer's actual degrees per frame. Do not stretch a single picture to invent a back view. Offer a poster under reduced motion and when battery saver is active. Missing media must never block controls.

## Convert a local clip on Windows

The included PowerShell helper needs FFmpeg and FFprobe with libx264. If the commands on PATH are broken, pass -FFmpegFolder pointing at a working bin directory containing both executables. Use a new output name and a folder that exists. This example uses illustrative trim and crop values. Choose coordinates for the actual recording. Crop order is width, height, left, top in displayed pixels.

```powershell
.\Prepare-Clip.ps1 -Source .\Setup.mov -Output .\Pairing.mp4 -Model "Confirmed model and generation" -StartSeconds 1.2 -DurationSeconds 3.8 -Crop "800:520:140:920"
```

Omit trimming and cropping if already prepared. The helper removes sound, chapters and source metadata, encodes H.264 into MP4 and writes a small unverified JSON record. Check that the loop closes and no private information remains. In Tide press D, select the matching example or named browser output and choose the MP4. Bindings in the HTML disappear on reload. For the native build, preview locally, confirm the product and variant, then persist the association in private local app storage. Play once when connected, use replay on demand and stop decoding offscreen. Keep original sources out of public builds unless separately cleared for distribution.

## Test cases

| Input | Result |
| --- | --- |
| AirPods Pro, model unknown, two endpoints for the same physical pair | One card, stereo and call roles. No guessed generation or clip. |
| Confirmed AirPods with matching original | Play once at source cadence. Route is confirmed by Windows regardless of the frame. |
| soundcore A20i, Zone True Wireless | Independent candidates. Only show matching assets if available, even when the names change. |
| Unknown USB dongle or analog jack | Accurate Windows endpoint label, no counterfeit product, manual match available. |
| Two identical headsets | Two identities, independent output and override state. |
| Delayed media, rapid swap or headset removed during volume drag | Cancel old requests. Never send stale writes to the replacement device. |

[Apple setup reference](https://support.apple.com/en-my/104989) · [DeviceInformation](https://learn.microsoft.com/en-us/uwp/api/windows.devices.enumeration.deviceinformation) · [Container IDs](https://learn.microsoft.com/en-us/windows-hardware/drivers/install/container-ids) · [Windows pairing](https://learn.microsoft.com/en-us/uwp/api/windows.devices.enumeration.deviceinformationpairing.pairasync)


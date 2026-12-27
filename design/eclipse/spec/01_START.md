# 01  /  Windows Start, account and power

**Required first use case** • The dock’s Windows button opens Breakwater Start. The Windows key still opens Windows Start. Preserve native Win+X, Win+A, Win+N and secure system surfaces. Keep a visible route back to Explorer and an accessible tray recovery command. Do not swallow system keys.

At the earlier 697be5c snapshot the upper-left Rail in Shell.cs called StartPanel.For(s).Toggle(). Find today's equivalent and reuse its panel, search and lifetime. Move the command to the new anchor and pass the current screen explicitly. Remove stale hit regions and old anchor math. The new first item must never become app index zero in placement, fan, scrolling, pin persistence or accessibility. Identify tiles by stable key.

## Complete path from first click

1. Reveal the dock if hidden. The Windows glyph has accessible name Start, hover label and expanded state. A click, tap or deliberate Enter/Space opens above that screen's dock. Hold dock visibility and freeze its resting anchor through the last child flyout. One Start instance is active. Reinvocation closes it or transfers it to the requested display.
2. Show Search or type a command, All apps, Recent and Spaces, then Pinned, File Shelf and Scenes. Default to Pinned on a fresh open. Restore the exact prior state when returning from a child view. Stills 01–11 in design/states are the review sequence. Prototype names and lists are examples.
3. **Pinned** uses four columns at normal width, large original shell icons and one-line names with full accessible text. Activate an existing instance or launch its registered target. Support context pin/unpin, reorder, folder stacks, repair missing targets, Settings, Devices and companion entry points. Keep Start and the Recycle Bin outside editable app indices. Resolve and cache shell icons independently of the screen.
4. **All apps** lists installed launchable apps, sorted by localized display name. Merge registered app IDs and shortcuts using stable identity. Support type-to-filter and Back. **Recent** respects Windows and user history settings. Offer clear, empty and disabled states. Do not retain sensitive paths on a shared screen. **Spaces** opens the same profile picker as the rail.
5. **File Shelf** shares one collection with the notch. Open, choose files, stage by drop, remove reference, clear or drag out to an eligible target. Missing source gets Locate and Remove. **Scenes** previews Eclipse, Pebblewick Day and Night and the Volt visibility switch. Show unavailable companions honestly. Preserve personal wallpaper unless the user applies a change.
6. **Search** ranks apps, settings, allowed actions and saved spaces. Provide distinct headings, keyboard selection, no results and Back. Typing or pasting arbitrary text must never run a command line. Leave power commands accessible even if app discovery fails. Lock as a search result highlights the footer Lock button only. The user must invoke it separately.
7. Keep the footer fixed through long pages. For modal pickers return to Start with tab, selection and scroll intact. On a successful app launch release the visibility hold and let the target receive focus. On failure keep the panel with a short explanation, Retry and a repair path. On final Escape focus the opener. On an outside click respect the new foreground target.

## Geometry in the approved reference

Measure work area and screen separately to avoid subtracting the dock twice. At 1440 × 900, 100% reference scale, the Start card begins around x302 and y317. Use the measured anchor, never those coordinates as constants. Prototype x = clamp(tile centre − 48, 9, screen width − 421), y ends 22 DIPs plus resting bed height above the physical bottom. On reserved layouts keep the card above both work area bottom and visible dock top with a small air gap. At narrow widths clamp into the invoking work area, move the account flyout to the leading edge and Power to the trailing edge. Mirror on RTL systems.

## Dock entry and fixed footer

Start should be the obvious place to end the day. Use a blue four-pane Windows glyph as the first dock tile, separated from apps by one divider. It stays first through drag reorder, overflow and monitor changes. Never duplicate it on the top bar. Opening Start shows search, Pinned, File Shelf and Scenes. Leave the original app icons and existing app actions in place. Give the bottom row to account and system controls. Control Center, finishes and the tour already have rail entry points. Keep those actions reachable in overflow at narrow widths.

| Location | Interaction |
| --- | --- |
| Bottom left | Current Windows display name, small account picture or initials and chevron. Click for Switch user where available and Sign out. Never hardcode the sample name or expose an email address. |
| Bottom right | Lock icon with accessible name and tooltip. Lock the interactive session only after an explicit click or keyboard invocation. |
| Far right | Always show the power glyph and the word Power. Never hide this control behind overflow, settings or right-click. Opening Power has no system side effects. |
| Power flyout | Sleep, Hibernate when available, a divider, Shut down, Restart. Use text and distinct Fluent glyphs. Keep the user's familiar action order stable. |
| Search | Power opens the flyout. Sleep, Hibernate, Shut down, shutdown, Restart, Switch user and Sign out take the user to the matching item. A search submission never issues the command. Suppress repeat and key carry-through. |

## Layout and motion

- Anchor Start above the dock button on the invoking monitor. Measure from its resting position before magnification. Target 410 DIPs wide, a 25 DIP radius, 17–18 DIP horizontal padding and a 66 DIP fixed footer. Only the content above the footer scrolls. Keep Power reachable with a long shelf, enlarged fonts, 200% scaling and translated labels. Stack or shorten the account name before dropping Power.
- Open the flyout about 8 DIPs above the footer, aligned with the trailing edge of Power. Target 243 DIPs wide, 20 DIP corners, 42 DIP rows and 18 DIP icons. Keep both surfaces within the available work area. Scroll the list internally on short displays. Preserve Start's selected tab and scroll position.
- Use the active glass finish, one crisp rim, a restrained shadow and subtle dimming over the Start content only. Move upward by 8 DIPs while scaling from 94.5% to 100% over 230 ms with cubic-bezier(.21,.86,.3,1). Fade over 130 ms. Retarget cleanly if interrupted. No bounce, shell rebuild, global dimmer or work-area change. Honor Windows high contrast and reduced motion.
- Make the flyout a child of Start in the interaction model. If a separate HWND is necessary, treat its bounds as owned during pointer and focus dismissal. Do not allow dismissal clicks to fall through to an app under the flyout.
- Focus the first enabled command when Power opens. Up and Down navigate, Home and End jump, Enter or Space invokes, Escape closes one layer and restores focus to the opener. Expose name, role, availability, expanded state and focus to UI Automation. Restore keyboard focus after every close.

## Power flow

Selecting Sleep or Hibernate issues a single user-initiated request if currently allowed. Selecting Shut down, Restart or Sign out first shows a compact confirmation in the same surface. Use an action-specific title such as “Restart?” and a reminder to save work. Cancel gets initial focus. A second deliberate input is required. Escape or Cancel returns to the highlighted menu item. Outside clicks and focus loss must never confirm. Preserve Windows save prompts and app vetoes.

Check eligibility when opening the menu and again on invocation. Read actual power capability and effective system policy. Respect Modern Standby, hibernation availability, managed restrictions and remote sessions. Hide unavailable Hibernate. Show an understandable reason when a normally available action is blocked. Do not turn on hibernation, change power policy or request blanket administrator access. Never substitute one action for another. Offer the appropriate Windows settings or system interface when necessary.

| Command | Native Windows contract |
| --- | --- |
| Capability check | [GetPwrCapabilities](https://learn.microsoft.com/en-us/windows/win32/api/powerbase/nf-powerbase-getpwrcapabilities) plus the current policy and hibernation configuration. Hardware support alone does not prove permission. |
| Sleep / Hibernate | [SetSuspendState](https://learn.microsoft.com/en-us/windows/win32/api/powrprof/nf-powrprof-setsuspendstate) with the appropriate hibernate flag. Keep force and disable-wake-events false. Marshal native BOOLEAN correctly. |
| Shut down / Restart | [ExitWindowsEx](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-exitwindowsex) with EWX_POWEROFF or EWX_REBOOT and an appropriate planned reason. No force flags, process killing or bypass of pending work. |
| Sign out | ExitWindowsEx with EWX_LOGOFF in the interactive user's session. Do not sign out other sessions. |
| Lock | [LockWorkStation](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-lockworkstation). Handle immediate failure and observe session changes. |
| Switch user | Offer a supported Windows switch-user route when available. Otherwise direct the user to Ctrl+Alt+Delete → Switch user if permitted. Never simulate the secure attention sequence or silently sign out. |
| Windows updates | Keep Windows responsible for update-specific shutdown and restart choices. Do not label an ordinary restart “Update and restart”. Preserve access through the native Windows menu. |

Keep power requests behind a narrow typed native service. Do not expose the commands via the bridge, a URL, an arbitrary shell string, a scene, the tour or a timer. Use only privileges already assigned to the current token, enable the required privilege briefly if needed, check for failure and restore prior state. On denial, return a clear message and leave the session intact. Suppress double submission. A successful request can still be canceled by Windows. Never close Breakwater or mark the action completed simply because the API accepted it. Preserve Explorer recovery and BreakwaterGuard through normal session-end handling. On resume or canceled logoff reconcile the existing surfaces, device state and reservations once.

## Acceptance checks

1. Use a fake power dispatcher for the automated suite, self-test, stress run, screenshots and review. Assert zero real power calls. No actual sleep, logoff, shutdown or restart during unattended tests.
2. Verify all three Start tabs, empty and long shelves, repeated open/close, outside click, keyboard, Narrator, Escape, reduced motion and multi-monitor clipping. Verify Start still launches apps and Windows key still opens the Windows menu.
3. Test all capabilities, Modern Standby, Hibernate disabled, policy denied, fast switching unavailable, privilege failure, duplicate presses and canceled shutdown. Confirm zero calls on opening Power, searching, holding Enter, canceling or dismissing. Require exactly one mocked call on deliberate invocation.
4. Test that the user can always get back to the taskbar after exit, crash, resume and Explorer restart. Run live disruptive tests only in an explicitly approved test session with saved work. Report untested cases honestly.
5. Include build instructions, a short recording of the finished native interaction, results for the regressions in 02_SETTINGS.md and the smallest reviewable code changes.


## State and input safeguards

Model Closed → Start → Account or Power → Confirmation → Pending → OS event, rejection or cancellation. Sleep, Hibernate, Switch user and Lock skip confirmation only on deliberate invocation. System changes invalidate stale selections. If focus moved or capability changed while a key was down, swallow its repeat and release before allowing a second independent invocation. Ignore auto-repeat while a dispatcher is pending. A route via a search suggestion always stops before dispatch. A blocked item must never redirect Enter to the next eligible action.

Use a fake in every automated run. Production can show a native fallback with clear instructions when current policy cannot be established safely. Never assume an accepted OS request has completed. Only Windows owns the secure desktop and final session transition.

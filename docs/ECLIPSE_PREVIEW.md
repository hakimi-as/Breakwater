# Breakwater Eclipse 11.1.0 RC 2

This is a native Windows 11 x64 preview. The HTML concept has sample data. The Windows build uses installed apps, active audio endpoints, and your chosen services.

## Update an existing installation

Run **Update Breakwater.exe** from outside the installation folder. Keep the existing app running or exit it normally. Save pending changes first. The updater stages the included x64 build, runs its self-tests and waits for Breakwater and its guard to exit before switching directories. The existing settings folder stays in place. The previous program files are kept alongside the installation in a separate directory. Run the updater again to restore the previous version. Rollback leaves your current settings intact.

The existing notch and widget settings still apply. In the modern notch, use **Window → Saved pair** even if the prayer tile occupies that position. **View → Studio** and **View → Device Studio** open on the current display. Under **Devices → Headphone demo** you can rotate the sample. In **Now playing**, click the large record or cover to switch views.

## Try a separate profile

1. Extract the whole ZIP to a writable folder. Keep BreakwaterGuard.exe beside Breakwater.exe.
2. Exit the installed copy from its tray menu. Windows should show its taskbar again. Only one copy of Breakwater can run at a time.
3. In the extracted Breakwater folder, open PowerShell and run the following command.

```powershell
.\Breakwater.exe --data ".\PreviewData"
```

This keeps preview settings in PreviewData and disables real power commands. The dock, taskbar replacement, app launches, window moves, and audio controls are live. Running Breakwater.exe without the flag uses your regular profile. Skip install.ps1 when trying the preview.

To finish, choose Exit from the tray menu, then reopen your installed copy. If needed, run `.\Breakwater.exe --restore` to recover the taskbar. See [Recovery](RECOVERY.md).

## What to try

- **Personal** uses the second widget position for a saved pair when the original layout is intact and Prayer is unconfigured and attached. Your original slots remain available. Choose **More → Saved pair → Show on Personal** to switch the tile on or off.
- **Saved pair** places Kiro on the left and the ChatGPT desktop app on the right. Choose a display and the width split, then select **Restore pair**. The split is saved. The display initially follows the notch. When several windows match, choose one explicitly. Launch missing apps with Open where available, then return to the picker and refresh. The picker uses app identity. It does not connect to your ChatGPT account or read conversations.
- **Undo restore** works within this session. It skips windows that have moved or changed state since the operation. Apps may impose minimum sizes. Presentation hides the pair picker.
- **Devices** shows the current output and calls endpoint when available. Battery and replay depend on what the device reports and the available artwork. Use Windows Sound to change the output.
- **Studio** lets you preview dock magnification and reduced motion alongside glass, tint and corners. Apply saves changes. Cancel discards the draft. Environment colours affect Breakwater surfaces. Pebblewick keeps its own weather and time.
- **Focus** has 5, 25 and 50 minute presets. **Controls** opens Control Center on the current screen. Drop, Prayer and Alerts remain under More.

## Verification still needed on a live desktop

Check restore and undo with both apps on mixed-scale displays, including a maximized window. Check a real headphone connection, presentation privacy, game recovery, the companion apps and taskbar recovery before replacing a stable installation.

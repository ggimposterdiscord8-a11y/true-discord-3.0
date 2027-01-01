# True Discord (unofficial)
A WPF / .NET Framework 4.8 / WebView2 window for https://discord.com/app. Not affiliated with or endorsed by Discord.
No script or CSS injection, token or cookie access, or API interception.

## Build and install
Windows 10 x64, .NET SDK, .NET 4.8 and the WebView2 Evergreen Runtime:
`dotnet build src/TrueDiscord -c Release -o publish`
Pushing to GitHub builds the ZIP and unsigned installer (Actions tab); a `v*` tag creates a release.

## Tray modes
- **Connected** (default): the page keeps running.
- **Eco Suspend**: the page is suspended, so messages, notifications and connectivity stop until restore.
  It is skipped if mic/camera was allowed since the last load or audio is playing. A silent listen-only call may not be detected.

## Refresh
After 10 focused minutes a bar asks before reloading; it never reloads by itself. Change `RefreshMinutes` in
`%LOCALAPPDATA%\TrueDiscord\settings.xml`. Login data is in the `Profile` folder there and survives uninstall.

## Limits
Memory varies with servers and media; 100–300 MB is not guaranteed. Screen sharing is unverified.
Not included yet: unit tests, .sln, screenshots, custom title bar, build/package scripts, separate CI/release files.

## Manual tests (all not yet run)
- [ ] Login survives restart
- [ ] Close, restore, second launch
- [ ] Eco suspend and resume
- [ ] Refresh clock pauses when unfocused
- [ ] Voice, video, screen share, device choice
- [ ] Notifications, upload, download, popups
- [ ] Memory and CPU: active, background, tray

## Local diagnostics
Use **Diagnostics** from the app menu or tray menu to take an on-demand, approximately one-second sample of the native app and currently enumerated WebView2 processes. The report includes process-group CPU (normalized against total logical CPU capacity), working set, private bytes, WebView2 initialization time, last navigation completion time, and the synchronous tray/window restore path duration. You can save the report locally as a text file.

Diagnostics are on-demand; there is no continuous background sampler. The report does not inspect Discord page contents, messages, credentials, cookies, tokens, or network traffic. GPU utilization and actual frame presentation are not measured by this service; use Windows Task Manager's GPU Engine columns or a graphics profiler when investigating GPU/frame-pacing issues. Navigation completion is not the same as Discord being fully interactive.

## Regenerate the transparent Windows icon
The transparent source artwork is stored at `assets/app-icon/original.png`; `assets/app-icon/app.ico` contains 16, 24, 32, 48, 64, 128, and 256 pixel variants with alpha transparency. The WPF executable and Inno Setup installer already reference `app.ico`.

On Windows, install Python 3 and Pillow once, then run from the repository root:

```powershell
py -3 -m pip install --user Pillow
.\scripts\Generate-Icon.ps1
```

You can also run the Python generator directly:

```powershell
py -3 scripts/generate_icon.py --input assets/app-icon/original.png --output assets/app-icon/app.ico
```

The script checks for transparency, trims near-transparent outside margins, preserves the source alpha channel, and verifies every requested ICO size. Rebuild the application and installer after regenerating the icon.

## Ice Edition Beta (0.2.0-beta)
Light, Dark and Follow Windows themes; accent colors; settings pages; zoom memory; remembered window position; settings backup/reset; health check; diagnostics page; feedback report; expanded tray menu.

Shortcuts: Ctrl+R reload, Ctrl+0 reset zoom, Ctrl+Alt+Shift+S/D/M settings, diagnostics, tray. (Ctrl+Shift+M/D are left to Discord's mute/deafen.)

Not in this beta: custom title bar, compact mode, navigation layout choice, custom shortcuts, startup destination, GPU usage.

### Beta checklist
- [ ] App launches, Discord loads, login survives restart
- [ ] Voice, video, screen share, upload, download, notifications
- [ ] Each theme; zoom; shortcuts while typing in chat
- [ ] Tray menu, Connected and Eco modes
- [ ] Export, reset, import settings
- [ ] Diagnostics snapshot; installer and portable zip

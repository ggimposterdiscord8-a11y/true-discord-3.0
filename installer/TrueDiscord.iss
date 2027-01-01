[Setup]
AppId=TrueDiscordUnofficial
AppName=True Discord
AppVersion=0.2.0-beta
DefaultDirName={autopf}\True Discord
DefaultGroupName=True Discord
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
SetupIconFile=..\assets\app-icon\app.ico
OutputDir=..\dist
OutputBaseFilename=TrueDiscord-Setup
[Tasks]
Name: desktop; Description: "Desktop shortcut"; Flags: unchecked
[Files]
Source: "..\publish\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion
[Icons]
Name: "{group}\True Discord"; Filename: "{app}\TrueDiscord.exe"
Name: "{autodesktop}\True Discord"; Filename: "{app}\TrueDiscord.exe"; Tasks: desktop
[Code]
function InitializeSetup: Boolean;
var v: String;
begin
  Result := True;
  if not (RegQueryStringValue(HKLM32, 'SOFTWARE\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}', 'pv', v)
    or RegQueryStringValue(HKCU, 'Software\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}', 'pv', v)) then
    MsgBox('Microsoft WebView2 Runtime is required. Please install it from Microsoft.', mbInformation, MB_OK);
end;

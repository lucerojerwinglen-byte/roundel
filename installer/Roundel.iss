; Roundel installer (Inno Setup 6.x). Installs the self-contained publish/ folder per-user.
; Build: publish first (dotnet publish src/WeaponWheel/WeaponWheel.csproj -p:PublishProfile=win-x64),
; then run: ISCC.exe installer\Roundel.iss   (output: dist\RoundelSetup-<version>.exe)
; Keep MyAppVersion equal to <Version> in src/WeaponWheel/WeaponWheel.csproj.

#ifndef MyAppVersion
#define MyAppVersion "1.0.0"
#endif

[Setup]
AppId={{7AB7D17D-F3C8-4D83-8C25-3AD7ECB5F4CE}
AppName=Roundel
AppVersion={#MyAppVersion}
AppPublisher=Roundel
DefaultDirName={autopf}\Roundel
DefaultGroupName=Roundel
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
SetupIconFile=..\src\WeaponWheel\Assets\roundel.ico
UninstallDisplayIcon={app}\Roundel.exe
OutputBaseFilename=RoundelSetup-{#MyAppVersion}
OutputDir=..\dist
; force: Roundel has no visible window, so a polite close can fail on upgrade; pins are saved on every change.
CloseApplications=force
DisableDirPage=yes
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Tasks]
Name: "startup"; Description: "Start Roundel when Windows starts"

[Files]
Source: "..\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[InstallDelete]
Type: files; Name: "{userstartup}\Roundel.lnk"; Tasks: not startup

[Icons]
Name: "{autoprograms}\Roundel"; Filename: "{app}\Roundel.exe"
Name: "{userstartup}\Roundel"; Filename: "{app}\Roundel.exe"; Tasks: startup

[Run]
Filename: "{app}\Roundel.exe"; Description: "Launch Roundel"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "{sys}\taskkill.exe"; Parameters: "/F /IM Roundel.exe"; Flags: runhidden; RunOnceId: "StopRoundel"

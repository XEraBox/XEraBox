; The Xemu Manager installer. Build the app first, then:
;   ISCC.exe /DAppVersion=0.2.0 /DSourceDir=<publish folder> /O<output folder> installer\XemuManager.iss
#ifndef AppVersion
  #define AppVersion "0.2.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\publish"
#endif

[Setup]
; WindowsAppInstaller.cs reads this id
AppId={{7B1D4E9A-3C52-4F6B-9A1E-2D8C5F4B6A10}
AppName=Xemu Manager
AppVersion={#AppVersion}
AppPublisher=Xemu Manager
AppPublisherURL=https://xemu-manager.github.io
DefaultDirName={autopf}\Xemu Manager
; The folder page is always shown: people install straight onto a USB drive
DisableDirPage=no
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
SetupIconFile={#SourceDir}\appicon.ico
UninstallDisplayIcon={app}\XemuManager.Desktop.exe
LicenseFile={#SourceDir}\LICENSE.txt
OutputBaseFilename=XemuManager-{#AppVersion}-beta-setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
; Updating a copy that was never installed on this computer leaves nothing behind
Uninstallable=not IsPortableUpdate
CreateUninstallRegKey=not IsPortableUpdate

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"

[Icons]
Name: "{autoprograms}\Xemu Manager"; Filename: "{app}\XemuManager.Desktop.exe"; Check: not IsPortableUpdate
Name: "{autodesktop}\Xemu Manager"; Filename: "{app}\XemuManager.Desktop.exe"; Tasks: desktopicon; Check: not IsPortableUpdate

[Run]
Filename: "{app}\XemuManager.Desktop.exe"; Description: "Run Xemu Manager"; Flags: nowait postinstall skipifsilent
; After an update started from inside the app
Filename: "{app}\XemuManager.Desktop.exe"; Flags: nowait; Check: IsRelaunch

[Code]
function IsPortableUpdate: Boolean;
begin
  Result := ExpandConstant('{param:portable|0}') = '1';
end;

function IsRelaunch: Boolean;
begin
  Result := ExpandConstant('{param:relaunch|0}') = '1';
end;

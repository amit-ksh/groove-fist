; Windows installer for Groove Fist (Inno Setup 6.3 or later). Export the "Windows Desktop" preset first, then:
;   ISCC.exe tools\installer\GrooveFist.iss
; Writes submission\GrooveFist-Setup.exe. Installs for the current user, so it never asks for administrator rights.
; Saves and settings live in user:// (%APPDATA%) and are left in place on uninstall.

#define AppName "Groove Fist"
#define AppVersion "1.2.0"
#define AppExe "GrooveFist.exe"
#define AppUrl "https://amit-ksh.github.io/groove-fist/"
#define Data "data_GrooveFist_windows_x86_64"
#define Root "..\.."

[Setup]
; Identifies the game to Windows across versions: never change it.
AppId={{E2FC5625-65B9-424F-B6F8-CBDEF84FE5D0}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=Amit Sharma
AppPublisherURL={#AppUrl}
AppSupportURL=https://github.com/amit-ksh/groove-fist/issues
VersionInfoVersion={#AppVersion}
PrivilegesRequired=lowest
DefaultDirName={autopf}\{#AppName}
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
SetupIconFile=groove-fist.ico
UninstallDisplayIcon={app}\groove-fist.ico
WizardStyle=modern
Compression=lzma2/max
SolidCompression=yes
OutputDir={#Root}\submission
OutputBaseFilename=GrooveFist-Setup

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[InstallDelete]
; Upgrading: clear the old runtime so files a newer build no longer ships do not linger.
Type: filesandordirs; Name: "{app}\{#Data}"

[Files]
Source: "{#Root}\build\windows\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
; The .NET debugger and crash-dump files are left out: players never use them.
Source: "{#Root}\build\windows\{#Data}\*"; DestDir: "{app}\{#Data}"; Excludes: "mscordaccore*.dll,mscordbi.dll,Microsoft.DiaSymReader.Native.*.dll,createdump.exe"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "groove-fist.ico"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Root}\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion
Source: "{#Root}\CREDITS.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Root}\tools\fonts\OFL-*.txt"; DestDir: "{app}\licences"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"; IconFilename: "{app}\groove-fist.ico"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; IconFilename: "{app}\groove-fist.ico"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

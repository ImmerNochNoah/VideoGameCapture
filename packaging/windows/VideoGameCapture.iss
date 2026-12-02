; Inno Setup 6.3+ script for VideoGameCapture.
; Don't compile this directly: run build-installer.ps1, which fills in the defines below.

#ifndef BuildDir
  #error BuildDir is not defined. Run packaging\windows\build-installer.ps1 instead.
#endif
#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#ifndef ExeName
  #define ExeName "VideoGameCapture"
#endif
#ifndef OutputDir
  #define OutputDir "dist"
#endif
#ifndef IconFile
  #define IconFile ""
#endif

#define AppName "VideoGameCapture"
#define Publisher "ImmerNochNoah"
#define RepoUrl "https://github.com/ImmerNochNoah/VideoGameCapture"

[Setup]
; Never change AppId: Windows uses it to recognise upgrades and the uninstaller.
AppId={{453DFA16-95C7-4033-BEF0-E4F4F4AD01F6}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#Publisher}
AppPublisherURL={#RepoUrl}
AppSupportURL={#RepoUrl}/issues
AppUpdatesURL={#RepoUrl}/releases
VersionInfoVersion={#AppVersion}
VersionInfoDescription={#AppName} Setup

; Per-user install by default (no admin prompt); the user can choose "all users" instead.
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
DisableWelcomePage=no

ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0

OutputDir={#OutputDir}
OutputBaseFilename={#AppName}-{#AppVersion}-Setup
#if IconFile != ""
SetupIconFile={#IconFile}
#endif
UninstallDisplayIcon={app}\{#ExeName}.exe
UninstallDisplayName={#AppName}
WizardStyle=modern
Compression=lzma2/ultra64
SolidCompression=yes
; Close a running VGC before upgrading.
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "german"; MessagesFile: "compiler:Languages\German.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[InstallDelete]
; Remove the previous version's player data so no stale files survive an upgrade.
; User settings are not stored here (they live in %USERPROFILE%\AppData\LocalLow).
Type: filesandordirs; Name: "{app}\{#ExeName}_Data"
Type: filesandordirs; Name: "{app}\MonoBleedingEdge"

[Files]
Source: "{#BuildDir}\*"; DestDir: "{app}"; Excludes: "*_DoNotShip,*_BackUpThisFolder_ButDontShipItWithYourGame,*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#ExeName}.exe"; WorkingDir: "{app}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#ExeName}.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#ExeName}.exe"; WorkingDir: "{app}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

#define AppName "Music Overlay"
#define AppVersion "2.0.0"
#define AppPublisher "PogaCodes"
#define AppExeName "MusicOverlay.exe"
[Setup]
AppId={{B1A8C6D4-2A37-4A90-9F7D-6F31B5D24E81}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
DefaultDirName={autopf}\Music Overlay
DefaultGroupName={#AppName}
UninstallDisplayIcon={app}\{#AppExeName}
OutputDir=..\artifacts
OutputBaseFilename=MusicOverlay-Setup
ArchitecturesInstallIn64BitMode=x64
ArchitecturesAllowed=x64
PrivilegesRequired=lowest
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
[Files]
Source: "..\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{group}\Music Overlay"; Filename: "{app}\{#AppExeName}"
Name: "{autodesktop}\Music Overlay"; Filename: "{app}\{#AppExeName}"; Tasks: desktopicon
[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional shortcuts:"
[Run]
Filename: "{app}\{#AppExeName}"; Description: "Launch Music Overlay"; Flags: postinstall nowait skipifsilent

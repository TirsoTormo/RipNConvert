; Inno Setup script. CI compiles this with `iscc /DAppVersion=<version> installer\RipNConvert.iss`
; after `dotnet publish` has produced ..\publish\RipNConvert.exe (the self-contained portable exe).
#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif

[Setup]
AppId={{86B1F7B4-3B0F-4C7E-9F1A-2D6E8B5C7A31}
AppName=RipNConvert
AppVersion={#AppVersion}
AppPublisher=TirsoTormo
AppPublisherURL=https://github.com/TirsoTormo/RipNConvert
; Per-user install, no admin prompt - matches the app's own portable/AppData-based design.
DefaultDirName={localappdata}\Programs\RipNConvert
DefaultGroupName=RipNConvert
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir=..\publish
OutputBaseFilename=RipNConvert-Setup
SetupIconFile=..\RipNConvert\Assets\app.ico
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\RipNConvert.exe

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a &desktop shortcut"; Flags: unchecked

[Files]
; The published exe is already self-contained (bundles the .NET runtime) - no other
; dependencies to install. yt-dlp/ffmpeg are downloaded by the app itself on first launch.
Source: "..\publish\RipNConvert.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\RipNConvert"; Filename: "{app}\RipNConvert.exe"
Name: "{autodesktop}\RipNConvert"; Filename: "{app}\RipNConvert.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\RipNConvert.exe"; Description: "Launch RipNConvert"; Flags: nowait postinstall skipifsilent

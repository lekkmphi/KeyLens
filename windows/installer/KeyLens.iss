#ifndef MyAppVersion
  #define MyAppVersion "1.1.3"
#endif
[Setup]
AppId={{B149122F-4D3B-4D8B-B6B8-9529934B8351}
AppName=KeyLens
AppVersion={#MyAppVersion}
AppPublisher=Lekimphi
AppCopyright=Copyright (C) 2026 Lekimphi
VersionInfoCompany=Lekimphi
VersionInfoCopyright=Copyright (C) 2026 Lekimphi
VersionInfoVersion={#MyAppVersion}
DefaultDirName={localappdata}\Programs\KeyLens
DefaultGroupName=KeyLens
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19041
OutputDir=..\..\artifacts\installer
OutputBaseFilename=KeyLens-{#MyAppVersion}-Windows-x64-Setup
Compression=lzma2/fast
SolidCompression=yes
WizardStyle=modern
SetupIconFile=..\KeyLens\KeyLens.ico
UninstallDisplayIcon={app}\KeyLens.Windows.exe
AppMutex=Local\KeyLens.Windows.SingleInstance
CloseApplications=yes
RestartApplications=no

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional shortcuts:"; Flags: unchecked
Name: "autostart"; Description: "Start KeyLens when I sign in"; GroupDescription: "Startup:"; Flags: unchecked

[Files]
Source: "..\..\artifacts\windows-x64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\KeyLens"; Filename: "{app}\KeyLens.Windows.exe"
Name: "{group}\Uninstall KeyLens"; Filename: "{uninstallexe}"
Name: "{userdesktop}\KeyLens"; Filename: "{app}\KeyLens.Windows.exe"; Tasks: desktopicon
Name: "{userstartup}\KeyLens"; Filename: "{app}\KeyLens.Windows.exe"; Tasks: autostart

[Run]
Filename: "{app}\KeyLens.Windows.exe"; Description: "Launch KeyLens"; Flags: nowait postinstall skipifsilent

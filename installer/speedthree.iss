#ifndef MyAppVersion
  #define MyAppVersion "2026.12.20"
#endif

[Setup]
AppId={{8F3A2B1C-4D5E-4670-9A1B-3C4D5E6F7081}
AppName=speedthree
AppVersion={#MyAppVersion}
AppPublisher=0003
AppPublisherURL=https://github.com/0003-team/speed3
AppSupportURL=https://github.com/0003-team/speed3/issues
AppUpdatesURL=https://github.com/0003-team/speed3/releases
DefaultDirName={autopf}\speedthree
DefaultGroupName=speedthree
DisableProgramGroupPage=yes
OutputDir=..\dist
OutputBaseFilename=speedthree-Setup
SetupIconFile=..\logo.ico
UninstallDisplayIcon={app}\speedthree.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
CloseApplications=force
RestartApplications=no
ArchitecturesInstallIn64BitMode=x64compatible

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "autostart"; Description: "Launch speedthree silently on Windows startup"; GroupDescription: "Startup:"

[Files]
Source: "..\speedthree.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\logo.ico"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\speedthree"; Filename: "{app}\speedthree.exe"
Name: "{autodesktop}\speedthree"; Filename: "{app}\speedthree.exe"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "speedthree"; ValueData: """{app}\speedthree.exe"" --minimized"; Flags: uninsdeletevalue; Tasks: autostart

[Run]
Filename: "{app}\speedthree.exe"; Description: "{cm:LaunchProgram,speedthree}"; Flags: nowait postinstall skipifsilent runasoriginaluser

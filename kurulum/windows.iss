#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif
[Setup]
AppId={{8A524D84-3FBD-4FC0-9A3D-1778776F60C9}
AppName=Sıcaklık Gösterge
AppVersion={#AppVersion}
DefaultDirName={autopf}\SicaklikGosterge
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin
DisableDirPage=yes
DisableProgramGroupPage=yes
DisableReadyPage=yes
SetupIconFile=..\Kaynak\Resources\Panel.ico
UninstallDisplayIcon={app}\SicaklikGosterge.exe
OutputDir=..
OutputBaseFilename=SicaklikGosterge-Kurulum-x64
Compression=lzma2/fast
WizardStyle=modern
CloseApplications=no

[Languages]
Name: "tr"; MessagesFile: "compiler:Languages\Turkish.isl"

[Files]
Source: "..\SicaklikGosterge.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{commonprograms}\Sıcaklık Gösterge"; Filename: "{app}\SicaklikGosterge.exe"

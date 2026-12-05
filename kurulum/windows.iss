#ifndef AppVersion
  #define AppVersion "2.0.0"
#endif
#ifndef SourceExe
  #define SourceExe "..\MorPulse.exe"
#endif
[Setup]
AppId={{8A524D84-3FBD-4FC0-9A3D-1778776F60C9}
AppName=MorPulse
AppVersion={#AppVersion}
AppPublisher=Morvotko
AppPublisherURL=https://github.com/Morvotko/MorPulse
AppSupportURL=https://github.com/Morvotko/MorPulse/issues
AppUpdatesURL=https://github.com/Morvotko/MorPulse/releases
VersionInfoVersion={#AppVersion}
VersionInfoProductName=MorPulse
DefaultDirName={autopf}\MorPulse
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin
DisableDirPage=yes
DisableProgramGroupPage=yes
DisableReadyPage=yes
SetupIconFile=..\Kaynak\Resources\Panel.ico
UninstallDisplayIcon={app}\MorPulse.exe
OutputDir=..
OutputBaseFilename=MorPulse-Kurulum-x64
Compression=lzma2/fast
WizardStyle=modern
CloseApplications=yes
CloseApplicationsFilter=*.exe
RestartApplications=no
AppMutex=Local\MorPulse

[Languages]
Name: "tr"; MessagesFile: "compiler:Languages\Turkish.isl"

[Tasks]
Name: "pawnio"; Description: "CPU sıcaklık sürücüsünü (PawnIO) kur (önerilen)"; Check: IsPawnIoMissing

[Files]
Source: "{#SourceExe}"; DestDir: "{app}"; DestName: "MorPulse.exe"; Flags: ignoreversion
Source: "..\Kaynak\Resources\PawnIO_setup.exe"; DestDir: "{tmp}"; Flags: deleteafterinstall; Tasks: pawnio

[Icons]
Name: "{commonprograms}\MorPulse"; Filename: "{app}\MorPulse.exe"

[Run]
Filename: "{tmp}\PawnIO_setup.exe"; Parameters: "-install -silent"; StatusMsg: "CPU sıcaklık sürücüsü (PawnIO) kuruluyor..."; Flags: waituntilterminated runhidden; Tasks: pawnio
Filename: "{app}\MorPulse.exe"; Description: "MorPulse'u başlat"; Flags: nowait postinstall skipifsilent shellexec

[UninstallRun]
Filename: "schtasks.exe"; Parameters: "/Delete /TN ""MorPulse"" /F"; Flags: runhidden; RunOnceId: "RemoveStartupTask"

[UninstallDelete]
Type: filesandordirs; Name: "{localappdata}\MorPulse\runtime"
Type: filesandordirs; Name: "{localappdata}\MorPulse\webview2"

[Code]
function IsPawnIoMissing: Boolean;
begin
  Result := not RegKeyExists(HKLM, 'SYSTEM\CurrentControlSet\Services\PawnIO');
end;

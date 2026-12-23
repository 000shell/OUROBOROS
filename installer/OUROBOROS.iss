; OUROBOROS installer (Inno Setup 6). Built by build.ps1 / CI:
;   ISCC.exe /DAppVersion=0.1.0 /DPublishDir=..\artifacts\publish /DOutDir=..\artifacts installer\OUROBOROS.iss
#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#ifndef PublishDir
  #define PublishDir "..\artifacts\publish"
#endif
#ifndef OutDir
  #define OutDir "..\artifacts"
#endif

[Setup]
AppId={{6E0B7A1C-0B0F-4F3A-9C1E-0A5D2B7C9E11}
AppName=OUROBOROS
AppVersion={#AppVersion}
AppVerName=OUROBOROS {#AppVersion}
AppPublisher=OUROBOROS contributors
AppPublisherURL=https://github.com/000shell/OUROBOROS
AppSupportURL=https://github.com/000shell/OUROBOROS/issues
DefaultDirName={autopf}\OUROBOROS
DefaultGroupName=OUROBOROS
DisableProgramGroupPage=yes
LicenseFile=..\LICENSE
OutputDir={#OutDir}
OutputBaseFilename=OUROBOROS-Setup-{#AppVersion}
SetupIconFile=..\assets\ouroboros.ico
UninstallDisplayIcon={app}\OUROBOROS.exe
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
; x64 Windows only: ARM64 and 32-bit Windows get Inno Setup's "not supported" message (spec 0.2).
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
MinVersion=10.0.17763
CloseApplications=yes
RestartApplications=no
VersionInfoVersion={#AppVersion}
VersionInfoProductName=OUROBOROS

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Shortcuts:"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\Documentation\*.md"; DestDir: "{app}\docs"; Flags: ignoreversion
Source: "..\Documentation\pt-BR\*.md"; DestDir: "{app}\docs\pt-BR"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\OUROBOROS"; Filename: "{app}\OUROBOROS.exe"
Name: "{autodesktop}\OUROBOROS"; Filename: "{app}\OUROBOROS.exe"; Tasks: desktopicon

[Run]
; shellexec: the exe requires administrator, so it must start through ShellExecute (UAC) and not CreateProcess.
Filename: "{app}\OUROBOROS.exe"; Description: "Start OUROBOROS"; Flags: nowait postinstall skipifsilent shellexec

[Code]
var
  RestoreTweaks, DeleteData: Boolean;

function InitializeUninstall(): Boolean;
var
  Code: Integer;
begin
  Result := True;
  RestoreTweaks := False;
  DeleteData := False;
  // The window can be hidden next to the clock, so ask the program itself to close.
  Exec(ExpandConstant('{app}\OUROBOROS.exe'), '--quit', '', SW_HIDE, ewWaitUntilTerminated, Code);
  Sleep(1500);
  if UninstallSilent() then Exit;
  RestoreTweaks := MsgBox('Restore every change OUROBOROS applied before removing it?' + #13#10 + #13#10 +
    'Yes: each setting is put back to the value recorded before OUROBOROS changed it.' + #13#10 +
    'No: your current settings stay as they are.', mbConfirmation, MB_YESNO) = IDYES;
  if RestoreTweaks then
  begin
    if not Exec(ExpandConstant('{app}\OUROBOROS.exe'), '--restore-all', '', SW_HIDE, ewWaitUntilTerminated, Code) or (Code <> 0) then
      MsgBox('Some changes could not be restored automatically (exit code ' + IntToStr(Code) + ').' + #13#10 +
        'Details are in %LocalAppData%\OUROBOROS\logs. Uninstallation will continue; app data is kept so you can reinstall and retry.',
        mbError, MB_OK)
    else
      DeleteData := MsgBox('All changes were restored.' + #13#10 + #13#10 +
        'Also delete OUROBOROS data (snapshots, history, logs, settings) in %LocalAppData%\OUROBOROS?', mbConfirmation, MB_YESNO) = IDYES;
  end
  else
    DeleteData := MsgBox('Delete OUROBOROS data (snapshots, history, logs, settings) in %LocalAppData%\OUROBOROS?' + #13#10 + #13#10 +
      'Keep it if you may want to restore changes later: the recorded original values are stored there.', mbConfirmation, MB_YESNO) = IDYES;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if (CurUninstallStep = usPostUninstall) and DeleteData then
    DelTree(ExpandConstant('{localappdata}\OUROBOROS'), True, True, True);
end;

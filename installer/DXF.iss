[Setup]
AppId=DXFExporterV2
AppName=DXF Exporter V2.1.2 Preview
AppVersion=2.1.2
DefaultDirName={autopf}\DXF Exporter
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin
OutputDir=..\artifacts
OutputBaseFilename=DXF_Exporter_V2_1_2_Preview_Setup_x64
UninstallDisplayIcon={app}\DXF_Exporter.exe
CloseApplications=yes
RestartApplications=no
[Files]
Source: "..\staging\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion
[Icons]
Name: "{autoprograms}\DXF Exporter"; Filename: "{app}\DXF_Exporter.exe"
[UninstallRun]
Filename: "{win}\Microsoft.NET\Framework64\v4.0.30319\RegAsm.exe"; Parameters: """{app}\DXF_Exporter.Addin.dll"" /unregister"; Flags: runhidden waituntilterminated
[Code]
function RegisterAddin(): Boolean;
var
  ResultCode: Integer;
begin
  ResultCode := -1;
  Result := Exec(ExpandConstant('{win}\Microsoft.NET\Framework64\v4.0.30319\RegAsm.exe'),
    '"' + ExpandConstant('{app}\DXF_Exporter.Addin.dll') + '" /codebase',
    ExpandConstant('{app}'), SW_HIDE, ewWaitUntilTerminated, ResultCode) and (ResultCode = 0);
  Log('RegAsm exit code: ' + IntToStr(ResultCode));
end;
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  OldDll: String;
  ResultCode: Integer;
begin
  Result := '';
  OldDll := ExpandConstant('{app}\DXF_Exporter.Addin.dll');
  if FileExists(OldDll) then
  begin
    ResultCode := -1;
    if not Exec(ExpandConstant('{win}\Microsoft.NET\Framework64\v4.0.30319\RegAsm.exe'),
      '"' + OldDll + '" /unregister', ExpandConstant('{app}'), SW_HIDE, ewWaitUntilTerminated, ResultCode)
      or (ResultCode <> 0) then
      Result := 'Unable to unregister the previous DXF Exporter add-in. Close SolidWorks and DXF Exporter, then retry. If needed, uninstall the old version first.';
    Log('Previous RegAsm unregister exit code: ' + IntToStr(ResultCode));
  end;
end;
procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then
  begin
    if not RegisterAddin() then
      RaiseException('DXF Exporter COM registration failed. Close SolidWorks and run Setup as administrator. See installer log.');
  end;
end;

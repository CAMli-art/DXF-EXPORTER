[Setup]
AppId=DXFExporterV2
AppName=DXF Exporter V2.0 Preview
AppVersion=2.0
DefaultDirName={autopf}\DXF Exporter
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin
OutputDir=..\artifacts
OutputBaseFilename=DXF_Exporter_V2_Preview_Setup_x64
UninstallDisplayIcon={app}\DXF_Exporter.exe
[Files]
Source: "..\staging\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion
[Icons]
Name: "{autoprograms}\DXF Exporter"; Filename: "{app}\DXF_Exporter.exe"
[Run]
Filename: "{win}\Microsoft.NET\Framework64\v4.0.30319\RegAsm.exe"; Parameters: """{app}\DXF_Exporter.Addin.dll"" /codebase"; Flags: runhidden waituntilterminated
[UninstallRun]
Filename: "{win}\Microsoft.NET\Framework64\v4.0.30319\RegAsm.exe"; Parameters: """{app}\DXF_Exporter.Addin.dll"" /unregister"; Flags: runhidden waituntilterminated

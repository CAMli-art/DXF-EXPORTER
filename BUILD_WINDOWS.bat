@echo off
setlocal
cd /d "%~dp0"
where msbuild >nul 2>&1 || (echo Please install Visual Studio Build Tools 2022 with .NET desktop build tools. & exit /b 1)
where nuget >nul 2>&1 && nuget restore src\DXF.Exporter\DXF.Exporter.csproj
msbuild src\DXF.Exporter\DXF.Exporter.csproj /m /p:Configuration=Release /p:Platform=x64
if errorlevel 1 exit /b 1
echo Built: src\DXF.Exporter\bin\x64\Release\DXF_Exporter.exe

@echo off
cd /d "%~dp0"
"%windir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /codepage:65001 /nologo /target:winexe /out:TVLinkTray.exe /r:System.Management.dll /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll Tray.cs Setup.cs Installer.cs
if errorlevel 1 exit /b 1
if not exist config.json copy config.example.json config.json

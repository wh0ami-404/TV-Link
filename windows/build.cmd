@echo off
cd /d "%~dp0"
"%windir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /out:TVLinkTray.exe /r:System.Management.dll /r:System.Web.Extensions.dll Tray.cs
if errorlevel 1 exit /b 1
if not exist config.json copy config.example.json config.json

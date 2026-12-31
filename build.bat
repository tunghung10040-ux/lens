@echo off
cd /d "%~dp0"
taskkill /IM Lens.exe /F >nul 2>&1
ping -n 2 127.0.0.1 >nul
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
"%CSC%" /nologo /codepage:65001 /target:winexe /out:Lens.exe /win32icon:lens.ico /resource:lens.ico,lens.ico /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll Lens.cs Extras.cs
if errorlevel 1 (pause) else (start "" Lens.exe)

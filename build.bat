@echo off
setlocal
set "CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo [!] C# compiler not found at %CSC%
    pause
    exit /b 1
)

echo [*] Building True Stretch Toggler.exe...
"%CSC%" /nologo /target:winexe /optimize+ /platform:x64 ^
    /out:"%~dp0True Stretch Toggler.exe" ^
    /win32manifest:"%~dp0app.manifest" ^
    /r:System.dll ^
    /r:System.Core.dll ^
    /r:System.Drawing.dll ^
    /r:System.Windows.Forms.dll ^
    "%~dp0Program.cs" ^
    "%~dp0ModernControls.cs" ^
    "%~dp0MainForm.cs" ^
    "%~dp0DisplayService.cs" ^
    "%~dp0MonitorService.cs" ^
    "%~dp0ConfigManager.cs"

if errorlevel 1 (
    echo [!] Build failed.
    exit /b 1
)
echo [+] Built True Stretch Toggler.exe successfully.

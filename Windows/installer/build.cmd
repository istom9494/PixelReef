@echo off
rem ============================================================
rem  PixelReef build script  (ASCII only - keep it that way)
rem    1) compiles ..\Tank.cs with the .NET Framework C# compiler
rem    2) packs stage\ into ..\dist\PixelReef-Setup-<version>.exe
rem       with Inno Setup 6 (ISCC.exe)
rem  Requirements: Windows 10/11 (.NET Framework 4.x is built in)
rem                and Inno Setup 6 (winget install JRSoftware.InnoSetup)
rem ============================================================
setlocal
set "HERE=%~dp0"
set "ROOT=%~dp0.."
set "STAGE=%HERE%stage"
set "ISS=%HERE%PixelReef.iss"

rem Version lives in the .iss (#define AppVersion "x.y.z")
set "VER="
for /f "tokens=3 delims= " %%v in ('findstr /b /c:"#define AppVersion" "%ISS%"') do set "VER=%%~v"
if not defined VER echo ERROR: cannot read AppVersion from PixelReef.iss & goto :fail
set "OUT=%ROOT%\dist\PixelReef-Setup-%VER%.exe"

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"

rem System.Windows.Automation lives in the GAC, not next to csc.exe
set "GAC=%WINDIR%\Microsoft.NET\assembly\GAC_MSIL"
set "UIA1=" & set "UIA2=" & set "WB="
for /d %%d in ("%GAC%\UIAutomationClient\v*_*") do set "UIA1=%%~fd\UIAutomationClient.dll"
for /d %%d in ("%GAC%\UIAutomationTypes\v*_*") do set "UIA2=%%~fd\UIAutomationTypes.dll"
rem WindowsBase.dll: System.Windows.Rect, returned by AutomationElement.BoundingRectangle
for /d %%d in ("%GAC%\WindowsBase\v*_*") do set "WB=%%~fd\WindowsBase.dll"

set "ISCC=%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe"
if not exist "%ISCC%" set "ISCC=%ProgramFiles%\Inno Setup 6\ISCC.exe"
if not exist "%ISCC%" set "ISCC=%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe"

if not exist "%CSC%"  echo ERROR: csc.exe not found & goto :fail
if not exist "%UIA1%" echo ERROR: UIAutomationClient.dll not found in the GAC & goto :fail
if not exist "%UIA2%" echo ERROR: UIAutomationTypes.dll not found in the GAC & goto :fail
if not exist "%WB%"   echo ERROR: WindowsBase.dll not found in the GAC & goto :fail
if not exist "%ISCC%" echo ERROR: ISCC.exe not found, install Inno Setup 6 first & goto :fail

if not exist "%STAGE%" mkdir "%STAGE%"
del /q "%STAGE%\*" 2>nul

echo [1/2] Compiling Tank.cs ...
"%CSC%" /nologo /target:winexe /optimize+ /debug- /platform:anycpu ^
  /out:"%STAGE%\PixelReef.exe" /win32icon:"%ROOT%\fish.ico" /win32manifest:"%ROOT%\dpi.manifest" ^
  /r:"%WB%" /r:"%UIA1%" /r:"%UIA2%" "%ROOT%\Tank.cs"
if errorlevel 1 goto :fail
copy /y "%ROOT%\fish.ico" "%STAGE%\fish.ico" >nul

echo [2/2] Building installer with Inno Setup ...
del /q "%OUT%" 2>nul
"%ISCC%" "%ISS%"
if not exist "%OUT%" goto :fail

echo.
echo   OK: %OUT%
exit /b 0

:fail
echo.
echo   BUILD FAILED
exit /b 1

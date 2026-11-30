@echo off
setlocal
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
set UIA_CLIENT=%WINDIR%\Microsoft.NET\assembly\GAC_MSIL\UIAutomationClient\v4.0_4.0.0.0__31bf3856ad364e35\UIAutomationClient.dll
set UIA_TYPES=%WINDIR%\Microsoft.NET\assembly\GAC_MSIL\UIAutomationTypes\v4.0_4.0.0.0__31bf3856ad364e35\UIAutomationTypes.dll

"%CSC%" /target:winexe /platform:anycpu /optimize+ /codepage:65001 ^
 /win32icon:"%~dp0lcd.ico" ^
 /out:"%~dp0LCDControlStudio.exe" ^
 /reference:System.dll ^
 /reference:System.Core.dll ^
 /reference:System.Drawing.dll ^
 /reference:System.Windows.Forms.dll ^
 /reference:"%UIA_CLIENT%" ^
 /reference:"%UIA_TYPES%" ^
 /reference:Microsoft.VisualBasic.dll ^
 /reference:System.Management.dll ^
 /reference:System.Web.Extensions.dll ^
 /reference:"%WINDIR%\System32\WinMetadata\Windows.Storage.winmd" ^
 /resource:"%~dp0src\arx-applet.html",arx-applet.html ^
 /reference:"%WINDIR%\System32\WinMetadata\Windows.Media.winmd" ^
 /reference:"%WINDIR%\System32\WinMetadata\Windows.Foundation.winmd" ^
 /reference:"%WINDIR%\Microsoft.NET\assembly\GAC_MSIL\System.Runtime\v4.0_4.0.0.0__b03f5f7f11d50a3a\System.Runtime.dll" ^
 /recurse:"%~dp0src\*.cs"

if errorlevel 1 (
  echo Build failed.
  exit /b 1
)

echo Build complete: %~dp0LCDControlStudio.exe

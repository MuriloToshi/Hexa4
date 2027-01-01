@echo off
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo C# compiler for .NET Framework 4 was not found.
  echo Install the .NET Framework 4 developer tools, then try again.
  pause
  exit /b 1
)
"%CSC%" /nologo /target:winexe /platform:x64 /optimize+ /win32icon:hexa4.ico /out:novo.exe /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll src\*.cs
if errorlevel 1 goto erro
move /y novo.exe Hexa4.exe >nul
if errorlevel 1 goto erro
echo Build complete. Run Hexa4.exe.
pause
exit /b 0
:erro
echo Build failed. Close Hexa4 and try again, or copy the error message above.
pause
exit /b 1

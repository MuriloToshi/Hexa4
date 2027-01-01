@echo off
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

if not exist "%CSC%" goto no_compiler
if exist "novo.exe" del /q "novo.exe"

"%CSC%" /nologo /target:winexe /platform:x64 /optimize+ /win32icon:hexa4.ico /out:novo.exe /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll src\*.cs
if errorlevel 1 goto build_failed

move /y "novo.exe" "Hexa4.exe" >nul
if errorlevel 1 goto build_failed

echo.
echo Build complete. Run Hexa4.exe.
pause
exit /b 0

:no_compiler
echo ERROR: The .NET Framework 4 C# compiler was not found.
echo Install the .NET Framework 4 developer tools and try again.
pause
exit /b 1

:build_failed
if exist "novo.exe" del /q "novo.exe"
echo.
echo Build failed. Copy the compiler error message above.
pause
exit /b 1

@echo off
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
"%CSC%" /nologo /target:winexe /platform:x64 /optimize+ /win32icon:hexa4.ico /out:novo.exe /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll src\Hexa4.cs src\Controles.cs
if errorlevel 1 goto erro
move /y novo.exe Hexa4.exe >nul
if errorlevel 1 goto erro
echo Pronto! Abra o Hexa4.exe.
pause
exit /b 0
:erro
echo Falhou. Feche o emulador e tente de novo, ou copie a mensagem acima.
pause

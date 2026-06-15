@echo off
setlocal

rem Sozdaet yarlyk ProxyToggle.exe v papke avtozapuska Windows
set "EXE=%~dp0ProxyToggle.exe"

if not exist "%EXE%" (
  echo ERROR: ProxyToggle.exe ne nayden.
  echo Snachala soberite ego cherez build.bat.
  pause
  exit /b 1
)

set "STARTUP=%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup"
set "LNK=%STARTUP%\ProxyToggle.lnk"

powershell -NoProfile -Command ^
  "$s=(New-Object -ComObject WScript.Shell).CreateShortcut('%LNK%');" ^
  "$s.TargetPath='%EXE%';" ^
  "$s.WorkingDirectory=Split-Path '%EXE%';" ^
  "$s.Description='ProxyToggle';" ^
  "$s.Save()"

if exist "%LNK%" (
  echo OK: ProxyToggle dobavlen v avtozapusk.
  echo Yarlyk: %LNK%
) else (
  echo BUILD FAILED: yarlyk ne sozdan.
)
pause

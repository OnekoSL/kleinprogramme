@echo off
setlocal
pushd "%~dp0"
if errorlevel 1 goto path_error
if not exist "runtime\1.3.1\tic80.exe" goto missing_runtime
if not exist "dist\hanse.tic" goto missing_cartridge
if /i "%~1"=="--check" goto check
if not exist "runtime\user" mkdir "runtime\user"
if not exist "runtime\user" goto filesystem_error
"runtime\1.3.1\tic80.exe" "%CD%\dist\hanse.tic" --soft --skip --scale=4 "--fs=%CD%\runtime\user"
set "hanse_exit=%errorlevel%"
if not "%hanse_exit%"=="0" goto launch_error
popd
exit /b 0
:check
"runtime\1.3.1\tic80.exe" --version
set "hanse_exit=%errorlevel%"
popd
exit /b %hanse_exit%
:missing_runtime
echo Die portable TIC-80-Laufzeit fehlt. Siehe Hanse.TIC80\README.md.
goto failed
:missing_cartridge
echo Das Cartridge fehlt. Bitte zuerst Hanse.TIC80\build.ps1 ausfuehren.
goto failed
:filesystem_error
echo Der Speicherordner runtime\user konnte nicht erstellt werden.
goto failed
:launch_error
echo TIC-80 wurde mit Fehlercode %hanse_exit% beendet.
goto failed
:path_error
echo Der Hanse-Projektordner ist nicht erreichbar.
pause
exit /b 1
:failed
pause
popd
exit /b 1

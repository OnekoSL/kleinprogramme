@echo off
setlocal DisableDelayedExpansion
cd /d "%~dp0"

if not defined KAISER_VICE_DIR set "KAISER_VICE_DIR=%~dp0tools\vice"
set "VICE=%KAISER_VICE_DIR%\bin\x64sc.exe"
if not exist "%VICE%" (
    echo VICE fehlt. Die Einrichtung steht in der README.md.
    pause
    exit /b 1
)

if not exist "spielstand\KaiserIII.d64" (
    if not exist "spielstand" mkdir "spielstand"
    copy /b "dist\KaiserIII.d64" "spielstand\KaiserIII.d64" >nul
    if errorlevel 1 (
        echo Die Arbeitsdiskette konnte nicht angelegt werden.
        pause
        exit /b 1
    )
)

start "Kaiser III" "%VICE%" -default -pal -keymap 2 -symkeymap "%KAISER_VICE_DIR%\C64\gtk3_sym_de.vkm" -drive8type 1541 -drive8truedrive +autostart-handle-tde -autostart-warp -autostart "%~dp0spielstand\KaiserIII.d64"

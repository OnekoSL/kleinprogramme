@echo off
setlocal
set "LICHTER_PICO="
if not "%~1"=="" if exist "%~1" set "LICHTER_PICO=%~1"
if not defined LICHTER_PICO if exist "%~dp0pico8.exe" set "LICHTER_PICO=%~dp0pico8.exe"
if not defined LICHTER_PICO for %%P in (pico8.exe) do set "LICHTER_PICO=%%~$PATH:P"
if not defined LICHTER_PICO if exist "%ProgramFiles%\PICO-8\pico8.exe" set "LICHTER_PICO=%ProgramFiles%\PICO-8\pico8.exe"
if not defined LICHTER_PICO if exist "%ProgramFiles(x86)%\PICO-8\pico8.exe" set "LICHTER_PICO=%ProgramFiles(x86)%\PICO-8\pico8.exe"
if not defined LICHTER_PICO (
  echo PICO-8 wurde nicht gefunden.
  echo Ziehe deine pico8.exe auf diese Startdatei.
  echo Alternativ lichter.p8 in das PICO-8-Fenster ziehen und RUN eingeben.
  pause
  exit /b 1
)
start "" "%LICHTER_PICO%" -run "%~dp0lichter.p8"

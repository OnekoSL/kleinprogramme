@echo off
setlocal
if not defined TIC80_EXE set "TIC80_EXE=tic80.exe"
if not exist "%TIC80_EXE%" (
  where.exe "%TIC80_EXE%" >nul 2>&1
  if errorlevel 1 (
    echo Bitte TIC-80 installieren und zu PATH hinzufuegen.
    echo Alternativ TIC80_EXE auf den vollstaendigen Pfad zu tic80.exe setzen.
    pause
    exit /b 1
  )
)
start "" "%TIC80_EXE%" --soft --skip --scale=4 --fs="%~dp0tic80\carts" --cmd="load lichter.tic & run"

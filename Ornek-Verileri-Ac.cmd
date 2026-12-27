@echo off
setlocal
set "app=%~dp0src\UI\bin\Release\Sanliurfa\OgrenciServis.exe"
if not exist "%app%" (
    call "%~dp0scripts\build.cmd"
    if errorlevel 1 (
        pause
        exit /b 1
    )
)
start "" "%app%" --demo

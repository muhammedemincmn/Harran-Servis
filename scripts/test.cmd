@echo off
setlocal
call "%~dp0build.cmd"
if errorlevel 1 exit /b 1
set "results=%~dp0..\TestResults"
start "" /wait "%~dp0..\src\UI\bin\Release\Sanliurfa\OgrenciServis.exe" --self-test "%results%"
set "result=%errorlevel%"
if not "%result%"=="0" (
    echo Test basarisiz. TestResults\self-test.txt dosyasini kontrol edin.
    exit /b %result%
)
echo Testler basarili. Ayrintilar TestResults\self-test.txt dosyasinda.

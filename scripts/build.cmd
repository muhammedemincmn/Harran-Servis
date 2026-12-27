@echo off
setlocal
set "vswhere=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"
set "builder="
if exist "%vswhere%" (
    for /f "usebackq delims=" %%M in (`"%vswhere%" -latest -products * -requires Microsoft.VisualStudio.Workload.ManagedDesktop -find MSBuild\**\Bin\MSBuild.exe`) do if not defined builder set "builder=%%M"
)
if not defined builder for %%M in (MSBuild.exe) do set "builder=%%~$PATH:M"
if not defined builder (
    echo MSBuild bulunamadi. Visual Studio Developer Command Prompt ile tekrar deneyin.
    exit /b 1
)
"%builder%" "%~dp0..\OgrenciServis.sln" /restore /m /p:Configuration=Release /v:minimal
exit /b %errorlevel%

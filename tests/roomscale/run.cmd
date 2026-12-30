@echo off
setlocal
pushd "%~dp0..\.." || exit /b 1
call :test
set "RESULT=%ERRORLEVEL%"
popd
exit /b %RESULT%

:test
set "VSWHERE=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"
set "CSC="
for /f "usebackq tokens=*" %%V in (`"%VSWHERE%" -latest -products * -requires Microsoft.Component.MSBuild -property installationPath`) do set "CSC=%%V\MSBuild\Current\Bin\Roslyn\csc.exe"
if not exist "%CSC%" (
    echo Install Visual Studio with MSBuild and the C# compiler.
    exit /b 1
)
if not exist build\roomscale mkdir build\roomscale || exit /b 1
rem Compile the production policy and Unity math from the x64 wrapper. No game, headset or native libraries run.
"%CSC%" /nologo /optimize+ /unsafe /langversion:7.3 /nowarn:0169,0649,0414 /define:IL2CPP /platform:x64 /target:exe /main:RoomscaleTests /out:build\roomscale\tests.exe src\managed\*.cs src\shared\*.cs src\il2cpp\*.cs tests\roomscale\RoomscaleTests.cs || exit /b 1
build\roomscale\tests.exe
exit /b %ERRORLEVEL%

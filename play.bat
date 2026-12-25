@echo off
rem Double-click to play the test street. Wants Godot 4.8 (.NET) and the .NET 10 SDK in ..\godot-tools: STATUS.md says how
set T=%~dp0..\godot-tools
set DOTNET_ROOT=%T%\dotnet
set PATH=%T%\dotnet;%PATH%
cd /d "%~dp0"
dotnet build -v q || (pause & exit /b 1)
set G="%T%\godot\Godot_v4.8-stable_mono_win64\Godot_v4.8-stable_mono_win64.exe"
if not exist .godot\imported %G% --path . --import --headless
start "" %G% --path . --fullscreen

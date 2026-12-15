@echo off
cd /d "%~dp0"
set "engine=.tools\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe"
if not exist "Game\.godot\mono\temp\bin\Debug\KaraYemin.dll" (
  pushd Game
  dotnet build || (pause & exit /b 1)
  popd
)
start "" "%engine%" --screen 0 --path "%CD%\Game" res://tests/RelicPreview.tscn -- slow

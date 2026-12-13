@echo off
setlocal
cd /d "%~dp0"
dotnet build "%~dp0aw_tool_inputVision.csproj" -c Release
if errorlevel 1 exit /b 1
if exist "%~dp0..\aw_tool_inputVision.pdb" del /q "%~dp0..\aw_tool_inputVision.pdb"
if exist "%~dp0..\aw_tool_inputVision.exe.config" del /q "%~dp0..\aw_tool_inputVision.exe.config"
echo Built %~dp0..\aw_tool_inputVision.exe
exit /b 0

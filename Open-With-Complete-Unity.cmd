@echo off
set "UNITY_EDITOR=E:\Programs\Unity\Hub\Editor\6000.3.15f1\Editor\Unity.exe"
if not exist "%UNITY_EDITOR%" (
  echo Unity Editor was not found at "%UNITY_EDITOR%".
  pause
  exit /b 1
)
start "" "%UNITY_EDITOR%" -projectPath "%~dp0."
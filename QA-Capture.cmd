@echo off
cd /d "%~dp0..\HoaSon-StS-Windows"
start /wait "" HoaSonKiemLo.exe -qaCapture -screen-width 1920 -screen-height 1080 -screen-fullscreen 0
echo Anh QA nam trong thu muc HoaSon-StS-Windows\QA

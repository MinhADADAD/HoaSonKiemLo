@echo off
setlocal
cd /d "%~dp0"
set "PROJ=%CD%"
set "UNITY=C:\Program Files\Unity\Hub\Editor\2022.3.55f1\Editor\Unity.exe"
echo [%date% %time%] Bat dau build + QA > build-status.txt
if exist "%PROJ%\Temp\UnityLockfile" (
  echo Unity dang mo du an nay. Hay dong Unity roi chay lai.
  echo Unity dang mo >> build-status.txt
  pause
  exit /b 1
)
echo Buoc 1/2: chay test va build...
"%UNITY%" -batchmode -nographics -projectPath "%PROJ%" -executeMethod BuildGame.Build -logFile "%PROJ%\build.log"
if errorlevel 1 (
  echo BUILD THAT BAI >> build-status.txt
  echo BUILD THAT BAI - xem build.log
  pause
  exit /b 1
)
echo BUILD XONG >> build-status.txt
echo Buoc 2/2: game se tu mo, tu chup anh roi tu tat. Dung bam gi trong luc nay...
cd /d "%PROJ%\..\HoaSon-StS-Windows"
start /wait "" HoaSonKiemLo.exe -qaCapture -screen-width 1920 -screen-height 1080 -screen-fullscreen 0
cd /d "%PROJ%"
echo QA XONG >> build-status.txt
echo XONG. Quay lai Claude va nhan "xong".
pause

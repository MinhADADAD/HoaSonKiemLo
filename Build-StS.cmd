@echo off
setlocal
cd /d "%~dp0"
set "PROJ=%CD%"
set "UNITY=C:\Program Files\Unity\Hub\Editor\2022.3.55f1\Editor\Unity.exe"
echo [%date% %time%] Bat dau > build-status.txt
if not exist "%UNITY%" (
  echo Khong tim thay Unity tai "%UNITY%" >> build-status.txt
  echo Khong tim thay Unity 2022.3.55f1 tai "%UNITY%".
  pause
  exit /b 1
)
if exist "%PROJ%\Temp\UnityLockfile" (
  echo Unity dang mo du an nay. Hay dong Unity roi chay lai. >> build-status.txt
  echo Unity dang mo du an nay. Hay dong cua so Unity roi chay lai file nay.
  pause
  exit /b 1
)
echo Dang chay test va build Hoa Son Kiem Lo, mat khoang 5-15 phut. Dung tat cua so nay...
"%UNITY%" -batchmode -nographics -projectPath "%PROJ%" -executeMethod BuildGame.Build -logFile "%PROJ%\build.log"
if errorlevel 1 (
  echo BUILD THAT BAI >> build-status.txt
  echo BUILD THAT BAI - xem file build.log
  pause
  exit /b 1
)
echo BUILD XONG >> build-status.txt
echo BUILD XONG: ..\HoaSon-StS-Windows\HoaSonKiemLo.exe
pause

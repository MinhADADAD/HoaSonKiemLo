@echo off
setlocal
cd /d "%~dp0"
set "PROJ=%CD%"
set "UNITY=C:\Program Files\Unity\Hub\Editor\2022.3.55f1\Editor\Unity.exe"
set "OUT=%PROJ%\..\HoaSonKiemLo-ban-choi.zip"
echo === Build lai game tu ma nguon hien tai roi nen thanh file zip choi duoc ===
if exist "%PROJ%\Temp\UnityLockfile" (
  echo Unity dang mo du an nay. Hay dong cua so Unity roi chay lai file nay.
  pause
  exit /b 1
)
if not exist "%UNITY%" (
  echo Khong tim thay Unity 2022.3.55f1 tai "%UNITY%".
  pause
  exit /b 1
)
echo Buoc 1/2: test va build (khoang 5-15 phut, dung tat cua so)...
"%UNITY%" -batchmode -nographics -projectPath "%PROJ%" -executeMethod BuildGame.Build -logFile "%PROJ%\build.log"
if errorlevel 1 (
  echo BUILD THAT BAI - xem file build.log
  pause
  exit /b 1
)
echo Buoc 2/2: nen ban choi (bo thu muc QA va file ghi chu)...
set "STAGE=%TEMP%\HoaSonKiemLo"
if exist "%STAGE%" rmdir /s /q "%STAGE%"
mkdir "%STAGE%"
robocopy "%PROJ%\..\HoaSon-StS-Windows" "%STAGE%" /E /XD QA "HoaSonKiemLo_BurstDebugInformation_DoNotShip" /XF *.md /NFL /NDL /NJH /NJS >nul
if exist "%OUT%" del "%OUT%"
powershell -NoProfile -Command "Compress-Archive -Path '%STAGE%' -DestinationPath '%OUT%' -CompressionLevel Optimal"
rmdir /s /q "%STAGE%"
if not exist "%OUT%" (
  echo NEN THAT BAI.
  pause
  exit /b 1
)
echo.
echo XONG: %OUT%
echo Giai nen ra, mo thu muc HoaSonKiemLo va chay HoaSonKiemLo.exe.
pause

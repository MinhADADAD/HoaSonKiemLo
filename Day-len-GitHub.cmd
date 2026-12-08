@echo off
setlocal
cd /d "%~dp0"
echo === Day source code Hoa Son Kiem Lo len GitHub ===
where git >nul 2>nul
if errorlevel 1 (
  echo Chua cai Git. Tai tai https://git-scm.com/download/win roi chay lai file nay.
  start https://git-scm.com/download/win
  pause
  exit /b 1
)
echo Buoc 1/3: luu thay doi (commit)...
git add -A
git commit -q -m "Ban 08-12-2026: nen menu moi, nut bang giay Hoa Mai, go tranh ve, bo bai khoi dau" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" -m "Claude-Session: https://claude.ai/code/session_01GvCoVafitZSheYDYkGncbp"
git log -1 --oneline

echo Buoc 2/3: kiem tra kho tren mang...
git remote get-url origin >nul 2>nul
if not errorlevel 1 goto push

where gh >nul 2>nul
if errorlevel 1 goto manual
gh auth status >nul 2>nul
if errorlevel 1 gh auth login --web --git-protocol https
gh repo create hoa-son-kiem-lo --private --source . --remote origin --push
if not errorlevel 1 goto done

:manual
echo.
echo Trinh duyet se mo trang tao kho GitHub.
echo   - Repository name: hoa-son-kiem-lo
echo   - Chon Private
echo   - KHONG tick "Add a README"
echo   - Bam Create repository, roi copy link https://github.com/.../hoa-son-kiem-lo.git
start https://github.com/new
set /p URL=Dan link kho vao day roi nhan Enter: 
if "%URL%"=="" (echo Chua nhap link. & pause & exit /b 1)
git remote add origin %URL%

:push
echo Buoc 3/3: day len (lan dau co the hien cua so dang nhap GitHub)...
git push -u origin HEAD
if errorlevel 1 (echo DAY LEN THAT BAI - xem loi o tren. & pause & exit /b 1)

:done
echo.
echo XONG. Link kho:
git remote get-url origin
pause

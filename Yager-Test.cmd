@echo off
setlocal
set "root=%USERPROFILE%\AppData\Local\Temp\Yager-Reforged-321"
echo Yager Reforged - Windows 11
echo [1] Original D3D8
echo [2] Vulkan DXVK with FPS and frame times
echo [3] Vulkan DXVK with 60 FPS limit
choice /c 123 /n /m "Test (1/2/3): "
set "test=%errorlevel%"
if %test% GTR 3 exit /b 1
if %test% LSS 1 exit /b 1
set "mode=Vulkan"
if "%test%"=="1" set "mode=Original"
pushd "%root%\%mode%" || goto missing
if not exist yager_sse.exe goto missing
if "%mode%"=="Vulkan" if not exist d3d8.dll goto missing
if "%mode%"=="Vulkan" if not exist d3d9.dll goto missing
set "__COMPAT_LAYER=WINXPSP3"
set "DXVK_HUD=devinfo,fps,frametimes"
set "DXVK_LOG_PATH=%CD%"
set "DXVK_CONFIG="
if "%test%"=="3" set "DXVK_CONFIG=d3d9.maxFrameRate = 60"
start "" /wait ".\yager_sse.exe"
echo Exit code: %errorlevel%
if "%mode%"=="Vulkan" dir /b *.log
popd
pause
exit /b
:missing
echo Test files missing. Run Prepare.ps1 first.
pause
exit /b 1


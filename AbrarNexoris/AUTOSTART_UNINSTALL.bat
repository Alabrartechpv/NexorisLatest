@echo off
title Uninstall Nexoris Auto-Start Task
color 0C
echo ===============================================================
echo   UNINSTALLING NEXORIS SERVICES AUTO-START
echo ===============================================================
echo.

set "SHORTCUT_PATH=%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup\NexorisSyncServices.lnk"
set "REMOVED=0"

if exist "%SHORTCUT_PATH%" (
    del /f /q "%SHORTCUT_PATH%"
    if not exist "%SHORTCUT_PATH%" set "REMOVED=1"
)

schtasks /query /tn "NexorisSyncServices" >nul 2>&1
if %ERRORLEVEL% EQU 0 (
    schtasks /delete /tn "NexorisSyncServices" /f >nul 2>&1
    if %ERRORLEVEL% EQU 0 set "REMOVED=1"
)

if "%REMOVED%"=="1" (
    echo.
    echo [OK] Auto-Start "NexorisSyncServices" removed successfully.
) else (
    echo.
    echo [WARN] Auto-Start shortcut or task not found, or already removed.
)

echo.
pause

@echo off
setlocal
title TEZOS ARENA - Local WebGL Launcher
cd /d "%~dp0"

echo ================================================================
echo   TEZOS ARENA - Starting Local Browser Game (Port 8080)
echo ================================================================

where node >nul 2>&1
if errorlevel 1 (
    echo [ERROR] Node.js was not found in PATH. Please install Node.js 18+ to run the local Brotli WebGL server.
    pause
    exit /b 1
)

REM Check whether port 8080 is already listening
powershell -NoProfile -Command "$c = New-Object System.Net.Sockets.TcpClient; try { $c.Connect('127.0.0.1', 8080); $c.Close(); exit 0 } catch { exit 1 }"
if %errorlevel% equ 0 (
    echo [OK] TEZOS ARENA server is already running on http://127.0.0.1:8080/
    echo Opening game in your default browser...
    start "" "http://127.0.0.1:8080/"
    timeout /t 2 >nul
    exit /b 0
)

echo Opening http://127.0.0.1:8080/ in your default browser...
start "" cmd /c "timeout /t 1 /nobreak >nul & start "" http://127.0.0.1:8080/"

echo Starting Brotli WebGL Server (keep this window open while playing; press Ctrl+C to stop)...
echo.
node "%~dp0tools\webgl-server\server.mjs" --port 8080 --host 127.0.0.1
pause

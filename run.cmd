@echo off
rem Builds the API, installs the frontend packages on first run, starts both and opens the app.
rem Arguments are passed to the API, e.g. "run.cmd --reset-db" reseeds the database.
setlocal
set "ROOT=%~dp0"

where dotnet >nul 2>&1 || (echo .NET 10 SDK not found: https://dotnet.microsoft.com/download & exit /b 1)
where npm >nul 2>&1 || (echo Node.js not found: https://nodejs.org & exit /b 1)

echo Building the API...
dotnet build "%ROOT%backend\SupportDesk.slnx" -v q -nologo
if errorlevel 1 (
  echo Build failed. If the API is already running, close its window first.
  exit /b 1
)

if not exist "%ROOT%frontend\node_modules" (
  echo Installing frontend packages...
  pushd "%ROOT%frontend"
  call npm ci --no-audit --no-fund
  if errorlevel 1 (popd & echo npm ci failed. & exit /b 1)
  popd
)

start "Support Desk API" /D "%ROOT%backend" dotnet run --no-build --project src\SupportDesk.Api -- %*
start "Support Desk UI" /D "%ROOT%frontend" cmd /c npm run dev

echo Waiting for http://localhost:5173 ...
powershell -NoProfile -Command "for ($i = 0; $i -lt 60; $i++) { try { Invoke-WebRequest http://localhost:5173 -UseBasicParsing -TimeoutSec 2 | Out-Null; exit 0 } catch { Start-Sleep 1 } }; exit 1"
if errorlevel 1 (
  echo The UI did not answer within 60 seconds. Check the "Support Desk UI" window.
  exit /b 1
)
start "" http://localhost:5173
echo Support Desk is running. Close the two windows to stop it.

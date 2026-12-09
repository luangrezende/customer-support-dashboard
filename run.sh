#!/usr/bin/env sh
# Builds the API, installs the frontend packages on first run and starts both; Ctrl+C stops both.
# Arguments are passed to the API, e.g. "./run.sh --reset-db" reseeds the database.
set -e
cd "$(dirname "$0")"

dotnet build backend/SupportDesk.slnx -v q -nologo
[ -d frontend/node_modules ] || (cd frontend && npm ci --no-audit --no-fund)

dotnet run --no-build --project backend/src/SupportDesk.Api -- "$@" &
api_pid=$!
trap 'kill "$api_pid" 2>/dev/null' EXIT INT TERM

echo "Open http://localhost:5173"
cd frontend && npm run dev

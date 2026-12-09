#!/usr/bin/env sh
# Runs on every attach to the container; a second attach must not start a second copy of the app.
if curl -s -o /dev/null http://localhost:5173; then
  echo "Support Desk is already running: open the Ports tab and the \"Support Desk\" port (5173)."
  exit 0
fi

exec ./run.sh

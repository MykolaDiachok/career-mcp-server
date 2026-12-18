#!/usr/bin/env bash
set -euo pipefail
export ASPNETCORE_URLS=http://127.0.0.1:18085
export Career__AccessToken=ci-demo-token-only-not-for-production-12345
export Career__ProfileFile="$PWD/scripts/sample-profile.json"
dotnet run --no-launch-profile --no-build -c Release --project src/CareerMcp.Server > /tmp/career-mcp-ci.log 2>&1 &
pid=$!
trap 'kill "$pid" 2>/dev/null || true; cat /tmp/career-mcp-ci.log' EXIT
for i in {1..30}; do
  if curl -fsS http://127.0.0.1:18085/health >/dev/null; then break; fi
  sleep 1
done
curl -fsS http://127.0.0.1:18085/health
[[ "$(curl -s -o /dev/null -w '%{http_code}' http://127.0.0.1:18085/mcp)" == 401 ]]
python scripts/mcp-check.py

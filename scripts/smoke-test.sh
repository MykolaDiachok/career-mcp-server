#!/usr/bin/env bash
set -euo pipefail
export ASPNETCORE_URLS=http://127.0.0.1:18085
export Career__AccessToken=ci-demo-token-only-not-for-production-12345
export Career__ProfileFile="$PWD/scripts/sample-profile.json"
dotnet run --no-build -c Release --project src/CareerMcp.Server > /tmp/career-mcp-ci.log 2>&1 &
pid=$!
trap 'kill "$pid" 2>/dev/null || true; cat /tmp/career-mcp-ci.log' EXIT
for i in {1..30}; do
  if curl -fsS http://127.0.0.1:18085/health >/dev/null; then break; fi
  sleep 1
done
curl -fsS http://127.0.0.1:18085/health
[[ "$(curl -s -o /dev/null -w '%{http_code}' http://127.0.0.1:18085/mcp)" == 401 ]]
python3 - <<'PY'
import json, urllib.request, os
url = "http://127.0.0.1:18085/mcp"
headers = {"Authorization": "Bearer " + os.environ["Career__AccessToken"], "Content-Type":"application/json","Accept":"application/json, text/event-stream"}
def request(method, params, i=None):
    payload = {"jsonrpc":"2.0","method":method,"params":params}
    if i is not None: payload["id"] = i
    req = urllib.request.Request(url, json.dumps(payload).encode(), headers, method="POST")
    with urllib.request.urlopen(req, timeout=15) as result:
        body = result.read().decode()
        if not body: return {}
        if result.headers.get("Content-Type","").startswith("text/event-stream"):
            body = next(line[6:] for line in body.splitlines() if line.startswith("data: "))
        return json.loads(body)
init = request("initialize", {"protocolVersion":"2025-11-25","capabilities":{},"clientInfo":{"name":"smoke-test","version":"1"}}, 1)
assert "result" in init, init
headers["MCP-Protocol-Version"] = init["result"]["protocolVersion"]
request("notifications/initialized", {})
listed = request("tools/list", {}, 2)
assert "get_profile" in [t["name"] for t in listed["result"]["tools"]], listed
matched = request("tools/call", {"name":"match_job_requirements","arguments":{"requirements":["C#","Kubernetes","MCP","distributed inventory application"]}}, 3)
result = matched["result"]
assert not result.get("isError"), result
serialized = json.loads(result["content"][0]["text"])
rows = serialized["data"]
assert [r["status"] for r in rows] == ["literal_evidence_found","not_verified","literal_evidence_found","literal_evidence_found"], rows
assert any(e["maturity"] == "In development" for e in rows[2]["evidence"]), rows
profile = request("tools/call", {"name":"get_profile","arguments":{}}, 4)["result"]
assert not profile.get("isError"), profile
profile_data = json.loads(profile["content"][0]["text"])
assert profile_data["sourceCommitSha"] == "a"*40, profile_data
assert profile_data["data"]["schemaVersion"] == 1
projects = request("tools/call", {"name":"get_projects","arguments":{}}, 5)["result"]
assert not projects.get("isError"), projects
projects_data = json.loads(projects["content"][0]["text"])["data"]
assert projects_data["aiProjectIds"] == ["demo-mcp"], projects_data
assert projects_data["employment"][0]["projects"][0]["maturity"] == "In development"
print("MCP profile/matching smoke test passed")
PY

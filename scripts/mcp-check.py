import json, urllib.request, os
url = os.environ.get("CAREER_MCP_URL", "http://127.0.0.1:18085/mcp")
headers = {"Authorization": "Bearer " + os.environ["Career__AccessToken"], "Content-Type":"application/json","Accept":"application/json, text/event-stream"}
def request(method, params, i=None):
    payload = {"jsonrpc":"2.0","method":method,"params":params}
    if i is not None: payload["id"] = i
    req = urllib.request.Request(url, json.dumps(payload).encode(), headers, method="POST")
    with urllib.request.urlopen(req, timeout=15) as result:
        if result.headers.get("Mcp-Session-Id"):
            headers["Mcp-Session-Id"] = result.headers["Mcp-Session-Id"]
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
expected = {"get_profile": set(), "get_experience": {"id"}, "get_skills": set(), "get_projects": set(), "refresh_profile": set(), "match_job_requirements": {"requirements"}}
assert {t["name"] for t in listed["result"]["tools"]} == set(expected)
for tool in listed["result"]["tools"]:
    assert set(tool["inputSchema"].get("properties", {})) == expected[tool["name"]], tool
for i, name in enumerate(expected, 10):
    args = {"requirements": ["C#", ".NET", "React", "Angular", "Microsoft SQL Server", "MongoDB", "Azure DevOps", "Enterprise Modernization", "IT Leadership", "Model Context Protocol", "Kubernetes"]} if name == "match_job_requirements" else {}
    result = request("tools/call", {"name": name, "arguments": args}, i)["result"]
    assert not result.get("isError"), result
    data = json.loads(result["content"][0]["text"])
    if name == "get_profile":
        assert data["data"]["schemaVersion"] == 1
        assert "experiences" in data["data"]
        profile = data["data"]
        projects = profile.get("projects", []) + [p for e in profile["experiences"] for p in e.get("projects", [])]
        assert set(profile.get("aiProjectIds", [])) <= {p["id"] for p in projects}
        if os.environ.get("CAREER_LIVE") == "1":
            import re
            assert re.fullmatch("[0-9a-f]{40}", data["sourceCommitSha"])
            assert profile["education"] and profile["languages"] and profile["skills"]
            assert any(e.get("endDate", "absent") is None for e in profile["experiences"])
        if profile["experiences"]:
            entry = profile["experiences"][0]
            detail = request("tools/call", {"name":"get_experience", "arguments":{"id":entry["id"]}}, 100)["result"]
            assert not detail.get("isError"), detail
            assert json.loads(detail["content"][0]["text"])["data"] == [entry]
    if name == "match_job_requirements":
        print("Requirements:", [(r["requirement"], r["status"]) for r in data["data"]])
if os.environ.get("CAREER_LIVE") == "1":
    print("Live endpoint: all six tools and schemas passed")
    raise SystemExit(0)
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

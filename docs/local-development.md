# Local development on Windows

Requires .NET 10 SDK and Python 3 for the integration client. Open CareerMcp.sln in Rider. A workspace SDK was installed in `.dotnet` for this validation; select `.dotnet/dotnet.exe` in Settings > Build, Execution, Deployment > Toolset and Build if no system SDK is available. The SDK directory is ignored.

## Run and debug

From the repository root in PowerShell (use `.\.dotnet\dotnet` in place of `dotnet` for the workspace SDK):

```powershell
dotnet build
powershell -ExecutionPolicy Bypass -File scripts/setup-local.ps1
dotnet run --project src/CareerMcp.Server --launch-profile 'CareerMCP Local'
```

The setup script generates a random bearer token and stores it through stdin in .NET User Secrets. It rotates any existing local token. User Secrets are a development store, not encrypted storage. Never copy secrets to repository files or logs. To use an existing token, use Rider's Manage User Secrets action and set `Career:AccessToken` to a secret of at least 32 characters. Do not send it through chat. The project UserSecretsId is `CareerMcp.Server-local-development`.

Rider imports Properties/launchSettings.json. Select `CareerMCP Local` in Run/Debug Configurations (add a .NET Launch Settings Profile configuration selecting the server project if necessary). Run or Debug it. The profile sets Development and binds only 127.0.0.1:8085. Set a breakpoint inside CareerTools.GetProfile, start Debug, then call get_profile from a client; execution should pause. Resume to complete the request. Rider Debug verification passed: get_profile paused at CareerTools.cs:25 and returned successfully after Resume. Stop with Rider's Stop button or Ctrl+C in the terminal. No Docker is needed.

`GET /health` is unauthenticated liveness, not a profile readiness check. `/mcp` requires `Authorization: Bearer <secret>`. The live GitHub endpoint is the default. Career__ProfileFile overrides it for synthetic tests; remove that environment variable when using the live profile. Development loads User Secrets automatically; other environments require secure configuration such as Career__AccessToken.

## Validation and individual tools

```powershell
dotnet build -c Release
dotnet test -c Release --no-build
powershell -ExecutionPolicy Bypass -File scripts/test-local.ps1
powershell -ExecutionPolicy Bypass -File scripts/test-local.ps1 -Live
```

The Windows runner creates a transient token, starts a loopback-only server on 18085, checks absent/wrong bearer tokens (401) and Origin rejection (403), and stops the server in finally. It does not change User Secrets. The live check reads the published data without saving a profile copy. Bash alternative: `bash scripts/smoke-test.sh` after a Release build; Python must be available as `python`.

For an already running server set Career__AccessToken in your private process environment, CAREER_MCP_URL to http://127.0.0.1:8085/mcp, and CAREER_LIVE=1, then run `python scripts/mcp-check.py`. This integration client initializes MCP, sends initialized, retains session/protocol headers, discovers all tools and calls each. It asserts exact input properties so ProfileProvider and CancellationToken cannot silently become tool inputs.

Tool arguments: get_profile `{}`, get_skills `{}`, get_projects `{}`, refresh_profile `{}`, get_experience `{}` or `{"id":"<published experience ID>"}`, match_job_requirements `{"requirements":["C#","Kubernetes"]}`. Requirement strings are literal phrases, maximum 50 entries of 150 characters. Output includes evidence paths, maturity when supplied, sourceCommitSha, fetchedAt and isStale. not_verified means missing literal evidence, not a confirmed absence of skill. No commercial ATS score is calculated. Missing maturity remains unknown; project prototypes must never become production claims.

## Client configurations

These examples follow client documentation; the underlying HTTP endpoint and tool schemas were tested using scripts/mcp-check.py. Codex CLI 0.178.0 was exercised successfully; the other named applications were not exercised in this session. Keep secret substitutions in private user configuration. A placeholder is not an environment-variable expansion unless the client documents it. Cloud-hosted clients cannot reach this loopback address. No OAuth or legacy SSE endpoint is provided.

Codex CLI: in private ~/.codex/config.toml, set the token in the environment of the process that launches Codex:

```toml
[mcp_servers.career]
url = "http://127.0.0.1:8085/mcp"
bearer_token_env_var = "CAREER_MCP_TOKEN"
```

Tested on this machine: `codex.cmd mcp add career --url http://127.0.0.1:8085/mcp --bearer-token-env-var CAREER_MCP_TOKEN` registers the server without a secret. Start the server in Rider, then run `powershell -ExecutionPolicy Bypass -File scripts/test-codex.ps1` from the repository root. The script loads the current Windows user's token from .NET User Secrets into the child process environment, runs Codex exec with read-only sandbox and automatic approval review, then restores the environment. It never writes the token to configuration. The CLI uses the existing Codex login; run it under the same Windows account as Rider.

This bundled CLI rejects an unrelated desktop transport in the existing user config (`invalid transport` in `mcp_servers.cua_repl`). The tested script uses `--ignore-user-config` with explicit CareerMCP settings, preserving the original configuration and existing login. Noninteractive exec with human approval cancels MCP calls; the script requests automatic review instead. No approval or sandbox settings are changed persistently. Using `codex.cmd` also avoids PowerShell blocking the npm `codex.ps1` shim. No inference model is overridden.

GitHub Copilot in VS Code: use user-level MCP configuration, with an inherited CAREER_MCP_TOKEN:

```json
{"servers":{"career":{"type":"http","url":"http://127.0.0.1:8085/mcp","headers":{"Authorization":"Bearer ${env:CAREER_MCP_TOKEN}"}}}}
```

Copilot harness/version behavior varies; do not assume input prompts work as HTTP secrets in every harness. GitHub-hosted agents cannot access this machine's localhost.

Google Antigravity: MCP Servers > Manage > raw mcp_config.json in private user settings:

```json
{"mcpServers":{"career":{"serverUrl":"http://127.0.0.1:8085/mcp","headers":{"Authorization":"Bearer <PRIVATE_TOKEN>"}}}}
```

JetBrains AI Assistant: Settings > Tools > AI Assistant > Model Context Protocol > Add > HTTP, private user scope:

```json
{"mcpServers":{"career":{"url":"http://127.0.0.1:8085/mcp","headers":{"Authorization":"Bearer <PRIVATE_TOKEN>"}}}}
```

Header support must be checked in the installed AI Assistant version. The documented URL transport alone is insufficient for this authenticated server. If custom headers are unavailable, that version is incompatible; do not disable authentication to connect it.

MCP Inspector: run `npx @modelcontextprotocol/inspector`, select Streamable HTTP, URL http://127.0.0.1:8085/mcp, and add Authorization with Bearer plus the private token. Connect, List Tools, select a tool and use the arguments above. Use the Inspector backend/proxy; direct browser requests carry Origin and are intentionally rejected. Never publish Inspector or its session URL. Inspector UI verification remains pending.

References: [Codex configuration](https://learn.chatgpt.com/docs/extend/mcp), [Copilot MCP configuration](https://code.visualstudio.com/docs/agents/reference/mcp-configuration), [Antigravity MCP](https://antigravity.google/docs/mcp/), [JetBrains MCP](https://www.jetbrains.com/help/ai-assistant/mcp.html), [Inspector](https://modelcontextprotocol.io/docs/tools/inspector).

## Troubleshooting

SDK not found: install .NET 10 or select the workspace SDK in Rider. NuGet restore requires network access. Port in use: stop the previous local server. Startup token error: configure User Secrets and use Development; environment variables override User Secrets. 401: client token differs from server token. 403: the client sent Origin; use a backend HTTP transport. Profile load error: check HTTPS availability and integer schemaVersion 1; the old wrapped string-version fixture is unsupported. Stale results preserve the last valid in-memory profile after refresh failure; restarting removes that cache. Empty matches can reflect vocabulary differences; matching does not infer synonyms. A source SHA identifies published provenance, not independently verified qualifications.



# Implementation status

## Verified locally on 2026-12-18

- Reviewed PR #1 (fix/resume-json-contract), merged upstream as 91f3ec6. Local checkout began clean on master at 87af43d and advanced externally to the merged commit during this session. No agent commit, push or merge was performed.
- Public flat schema v1 importer, sourceCommitSha, descriptions and aiProjectIds agree with react-cv/docs/resume-schema.md. Profile data remains unmodified.
- Installed ignored workspace .NET SDK 10.0.405. Solution build Release passes with zero warnings/errors.
- Seven xUnit cases pass: valid loading with optional fields absent, invalid schema versions, missing required experiences, malformed JSON, HTTP failure, cache expiration/stale refresh/recovery, matching and maturity preservation. TimeProvider enables deterministic cache tests.
- Bash scripts/smoke-test.sh passes. Windows synthetic and separate live MCP integration runners pass initialization, session/protocol handling, discovery and execution of all six tools. Exact input schema checks exclude DI services and CancellationToken.
- Windows authentication checks pass: missing/wrong tokens return 401; authenticated requests with Origin return 403; valid authenticated calls succeed.
- Development launch profile tested directly with generated .NET User Secrets at 127.0.0.1:8085; health returns ok. Processes stopped after checks.
- Live endpoint returned schemaVersion 1, sourceCommitSha ec80a1b491b0a91a53f5a875f04d0018ef2985c8, 12 experiences, 13 skills, 6 portfolio projects, 3 AI references, 3 education records, 4 languages and 1 ongoing employment record. No professional profile fixture was saved.
- Live matching returned literal_evidence_found for C#, .NET, React, Angular, Microsoft SQL Server, MongoDB, Azure DevOps, IT Leadership and Model Context Protocol; Enterprise Modernization and Kubernetes returned not_verified. This is vocabulary-dependent evidence retrieval, not an ATS score.
- Synthetic protocol checks preserve In development maturity; unit checks preserve Prototype maturity. AI IDs remain references to original project collections.

## Pending verification and limitations

- Docker CLI unavailable: container build could not run. Existing Dockerfile retained; CI still builds it.
- Actual Rider solution opening and breakpoint pause/resume were not exercised: connected IDE currently has react-cv open. Solution and launch profile are supplied, build and direct Development startup verified.
- Codex CLI 0.178.0 verified: career registered globally with bearer_token_env_var, authenticated match_job_requirements completed through codex exec with automatic approval review. Nine literal matches; Enterprise Modernization and Kubernetes not_verified; Model Context Protocol evidence retains In development maturity. scripts/test-codex.ps1 provides repeatable execution using User Secrets. Existing desktop transport config is incompatible with this CLI, so the script isolates configuration without modifying existing entries.
- Copilot, Antigravity, AI Assistant and Inspector application sessions remain untested. AI Assistant custom header support requires installed-version confirmation.
- CI configuration now runs automated tests; new remote CI execution is pending owner commit/push approval.
- .NET User Secrets configured for the execution account; if Rider uses a different Windows account run scripts/setup-local.ps1 under that account.
- Deferred: deployment, image publishing, OAuth, semantic matching, persistent storage, PDF/DOCX generation. No ports exposed to the Internet.


## Desktop ChatGPT custom HTTP MCP limitation (verified 2026-12-18)

- Installed desktop package: OpenAI.Codex 26.1215.2850.0; diagnostic release 26.1215.22330.
- Desktop logs at LocalCache/Local/Codex/Logs/2026/12/18 show MCP catalog loading. logs_2.sqlite records successful CareerMCP handshake under mcpServerStatus/list at 12:27 local time. That is settings discovery, not a chat tool invocation; its temporary connection is then cancelled normally.
- Inspection of the installed read-only webview.asar bundle, assets/async/749749.8be22a1a20.js, confirms the local_executor execution-target builder skips configured MCP entries unless they contain command. Its metadata transform also retains only command entries. The standalone CareerMCP URL entry therefore appears in Settings with six tools but is omitted from this ChatGPT local-executor registration path.
- This is a client routing limitation of the inspected build, not a failed server handshake or evidence that changing Instant/model would solve it. Codex CLI HTTP matching remains verified separately.
- Potential workaround: register a local stdio-to-HTTP bridge with command and keep authentication private to the local process. No bridge or installed-app patch was implemented as part of diagnosis. Re-test this behavior after a desktop update; do not assume the restriction applies to all versions or runtimes.

# CareerMCP

Evidence-based career assistant using ASP.NET Core 10 and the official C# MCP SDK. Reads the published GitHub CV as the single source of professional facts and exposes authenticated Streamable HTTP at `/mcp`. No document generation is implemented.

Open `CareerMcp.sln` in Rider and follow [local development](docs/local-development.md) for SDK selection, secure User Secrets setup, Run/Debug, testing and client configurations. The Development launch profile binds to http://127.0.0.1:8085; `/health` checks liveness.

The default source is https://mykoladiachok.github.io/react-cv/resume.json. The importer accepts the flat public schema with integer schemaVersion 1 and preserves optional sourceCommitSha, ongoing employment dates, education, languages, projects and AI references. Optional fields remain absent when the source omits them. Professional records are never copied into local fixtures; scripts/sample-profile.json is synthetic.

Tools: get_profile, get_experience, get_skills, get_projects, refresh_profile, match_job_requirements. Matching returns literal evidence and project maturity, not semantic matching, an ATS score or proof of qualifications. Missing evidence is reported as not_verified.

Build and validate with `dotnet build -c Release`, `dotnet test -c Release --no-build`, and `bash scripts/smoke-test.sh`. Windows and live endpoint runners are documented in the development guide. See [verified results and pending work](docs/implementation-status.md).

Dockerfile and compose.yaml remain available for private deployment, but no deployment or image publishing is part of this work. Static bearer authentication is for trusted personal clients; browser Origin requests are rejected. No public port exposure, OAuth, persistent storage, PDF or DOCX generation is provided.

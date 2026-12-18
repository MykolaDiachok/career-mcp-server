# CareerMCP

Private, evidence-based career assistant for Synology DS918+ using ASP.NET Core 10 and the official C# MCP SDK. This initial MVP reads a structured profile and exposes six Streamable HTTP tools. It does not generate resumes yet.

## Run locally

Requires .NET 10 SDK. PowerShell:

    $env:Career__AccessToken = [Convert]::ToHexString([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
    $env:Career__ProfileFile = "$PWD/scripts/sample-profile.json"
    dotnet run --project src/CareerMcp.Server --urls http://127.0.0.1:8085

Connect a client supporting Streamable HTTP and custom headers to http://127.0.0.1:8085/mcp with Authorization: Bearer <secret>. GET /health checks liveness only. Client compatibility must be verified individually.

For the live candidate remove Career__ProfileFile and ensure https://mykoladiachok.github.io/react-cv/resume.json is deployed. The server validates schema version, fetches only from configuration (not MCP arguments), caches a valid response in memory and labels stale results when refresh fails. No job-application data is stored in this MVP.

## Synology

Build in Container Manager from compose.yaml or use Docker Compose. Create a private .env from .env.example and set the random token; never commit it. The initial mapping binds only to NAS loopback. Use a private HTTPS reverse proxy or VPN with TLS and restrict firewall access before changing the binding. Do not expose the port on a public router. The static bearer authentication is intended only for personal trusted clients; browser-origin requests are disabled. Cloud MCP clients requiring OAuth or public endpoints need a separate design.

## Source contract

Add a static endpoint to react-cv: src/pages/resume.json.ts:

    import type { APIRoute } from 'astro';
    import { cvEn } from '../data/cv-en.ts';
    export const prerender = true;
    export const GET: APIRoute = () => new Response(
      JSON.stringify({
        schemaVersion: '1.0',
        source: { repository: 'MykolaDiachok/react-cv', commitSha: import.meta.env.GITHUB_SHA ?? null },
        profile: cvEn,
      }),
      { headers: { 'Content-Type': 'application/json' } },
    );

The CV repository owner must review the exported fields before publishing; do not introduce new personal data. Verify CI, JSON artifact and live endpoint. Environment-variable availability must be confirmed in the Astro build.

## Tools

get_profile, get_experience, get_skills, get_projects, refresh_profile, match_job_requirements.

Matching is a literal heuristic, not semantic matching, ATS scoring, or proof of a qualification. It returns evidence text, stable IDs and project maturity where supplied. Clients should not claim production experience based on prototypes or work in progress.

## Validation

CI compiles the project, executes an HTTP MCP smoke test with synthetic data, and builds the container. Initial authoring environment lacked .NET and Docker, so no successful build is claimed until CI runs.

## Next

Publish JSON endpoint; confirm build and tests; publish versioned GHCR image; deploy privately on NAS; implement semantic evidence validation and DOCX/PDF generation.

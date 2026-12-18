# Implementation status
- Authenticated Streamable HTTP MCP host, profile provider, six tools, literal evidence matching, Dockerfile, Compose, CI and smoke test authored.
- Pending: compile/test/build in CI or on developer machine; .NET and Docker absent in authoring environment.
- Pending: publish resume.json from react-cv, validate live import.
- Pending: configure private TLS/VPN and deploy on Synology.
- Deferred: persistent storage, document generation, semantic matching, OAuth, GHCR publishing.

## Schema integration
- Initial master CI passed .NET build, MCP smoke test, and Docker build.
- Adapted importer and synthetic fixture to the react-cv public schema (flat object, integer version 1, sourceCommitSha, role description, AI project ID references).
- Added smoke assertions covering the contract and provenance. New CI result pending.

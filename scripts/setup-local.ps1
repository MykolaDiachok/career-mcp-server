$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot
$dotnet = if (Test-Path "$repo/.dotnet/dotnet.exe") { "$repo/.dotnet/dotnet.exe" } else { 'dotnet' }
$bytes = New-Object byte[] 32
$rng = [Security.Cryptography.RandomNumberGenerator]::Create()
try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
# Pipe the generated secret via stdin; never put it in command arguments or output.
@{ 'Career:AccessToken' = [Convert]::ToBase64String($bytes) } | ConvertTo-Json -Compress | & $dotnet user-secrets set --project "$repo/src/CareerMcp.Server"
if ($LASTEXITCODE -ne 0) { throw 'User Secrets configuration failed' }
Write-Host 'Local token configured in .NET User Secrets. Existing token was rotated.'

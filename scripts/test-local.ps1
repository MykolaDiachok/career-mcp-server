param([switch]$Live)
$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot
$dotnet = if (Test-Path "$repo/.dotnet/dotnet.exe") { "$repo/.dotnet/dotnet.exe" } else { 'dotnet' }
$oldToken = $env:Career__AccessToken
$oldFile = $env:Career__ProfileFile
$oldLive = $env:CAREER_LIVE
try {
    $env:Career__AccessToken = ([Guid]::NewGuid().ToString("N") + [Guid]::NewGuid().ToString("N"))
    $env:Career__ProfileFile = if ($Live) { '' } else { "$repo/scripts/sample-profile.json" }
    $env:CAREER_LIVE = if ($Live) { '1' } else { '0' }
    $env:CAREER_MCP_URL = 'http://127.0.0.1:18085/mcp'
    $server = Start-Process $dotnet -ArgumentList @('run','--no-launch-profile','--no-build','-c','Release','--project',"$repo/src/CareerMcp.Server",'--urls','http://127.0.0.1:18085') -WindowStyle Hidden -PassThru -RedirectStandardOutput "$repo/server-test.log" -RedirectStandardError "$repo/server-test-error.log"
    $ready = $false
    for ($i=0; $i -lt 30; $i++) {
        try { $null = Invoke-RestMethod 'http://127.0.0.1:18085/health'; $ready = $true; break } catch { Start-Sleep -Seconds 1 }
    }
    if (!$ready) { throw 'Server did not start' }
    foreach ($headers in @(@{}, @{Authorization='Bearer invalid'}, @{Authorization="Bearer $env:Career__AccessToken"; Origin='http://localhost'})) {
        $expected = if ($headers.ContainsKey('Origin')) { 403 } else { 401 }
        try { Invoke-WebRequest 'http://127.0.0.1:18085/mcp' -Headers $headers -UseBasicParsing; throw 'Authentication unexpectedly accepted' }
        catch { if ([int]$_.Exception.Response.StatusCode -ne $expected) { throw } }
    }
    python "$repo/scripts/mcp-check.py"
    if ($LASTEXITCODE -ne 0) { throw 'MCP check failed' }
} finally {
    if ($server -and !$server.HasExited) { Stop-Process -Id $server.Id }
    $env:Career__AccessToken = $oldToken
    $env:Career__ProfileFile = $oldFile
    $env:CAREER_LIVE = $oldLive
    Remove-Item Env:CAREER_MCP_URL -ErrorAction SilentlyContinue
}


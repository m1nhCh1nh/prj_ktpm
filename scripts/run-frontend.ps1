$ErrorActionPreference = 'Stop'
$frontendPath = Join-Path (Split-Path -Parent $PSScriptRoot) 'frontend'
if (!(Test-Path -LiteralPath (Join-Path $frontendPath '.env'))) {
    Copy-Item -LiteralPath (Join-Path $frontendPath '.env.example') -Destination (Join-Path $frontendPath '.env')
}
Push-Location $frontendPath
try { & npm.cmd run dev }
finally { Pop-Location }

$ErrorActionPreference = 'Stop'
$repoPath = Split-Path -Parent $PSScriptRoot
$localDotnet = Join-Path (Split-Path -Parent $repoPath) '.dotnet\dotnet.exe'
if (Test-Path -LiteralPath $localDotnet) {
    $dotnetCommand = $localDotnet
    $env:DOTNET_ROOT = Split-Path -Parent $localDotnet
    $env:PATH = "$env:DOTNET_ROOT;$env:PATH"
    $env:DOTNET_CLI_HOME = Join-Path (Split-Path -Parent $repoPath) '.tools\dotnet-home'
    $env:NUGET_PACKAGES = Join-Path (Split-Path -Parent $repoPath) '.tools\nuget'
} else {
    $dotnetCommand = 'dotnet'
}
$apiPath = Join-Path $repoPath 'backend\ElectroShop.Api'
if (!(Test-Path -LiteralPath (Join-Path $apiPath '.env'))) {
    Copy-Item -LiteralPath (Join-Path $apiPath '.env.example') -Destination (Join-Path $apiPath '.env')
}
Push-Location $apiPath
try { & $dotnetCommand run --launch-profile http }
finally { Pop-Location }

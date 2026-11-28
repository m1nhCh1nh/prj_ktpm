$ErrorActionPreference = 'Stop'
$apiProject = (Resolve-Path (Join-Path $PSScriptRoot '..\..\ElectroShop.Api.csproj')).Path
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..')).Path
$work = Join-Path (Split-Path $repo -Parent) ('tv4-smoke-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $work | Out-Null
try {
    $escapedProject = [Security.SecurityElement]::Escape($apiProject)
    @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable></PropertyGroup>
  <ItemGroup><ProjectReference Include="$escapedProject" /><FrameworkReference Include="Microsoft.AspNetCore.App" /></ItemGroup>
</Project>
"@ | Set-Content -Encoding UTF8 -Path (Join-Path $work 'Smoke.csproj')
    Copy-Item (Join-Path $PSScriptRoot 'OrderTrackingSmokeTest.cs.txt') (Join-Path $work 'Program.cs')
    dotnet run --project (Join-Path $work 'Smoke.csproj') -p:NuGetAudit=false
    if ($LASTEXITCODE -ne 0) { throw "OrderTracking smoke tests failed ($LASTEXITCODE)" }
} finally {
    Remove-Item -LiteralPath $work -Recurse -Force
}

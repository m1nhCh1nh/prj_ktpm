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
$envPath = Join-Path $apiPath '.env'
if (!(Test-Path -LiteralPath $envPath)) {
    Copy-Item -LiteralPath (Join-Path $apiPath '.env.example') -Destination $envPath
}

function Get-SettingValue([string]$Name) {
    $processValue = [Environment]::GetEnvironmentVariable($Name, 'Process')
    if ($null -ne $processValue) { return $processValue.Trim().Trim('"').Trim("'") }

    foreach ($line in [System.IO.File]::ReadLines($envPath)) {
        $text = $line.Trim()
        if ($text.Length -eq 0 -or $text.StartsWith('#')) { continue }
        $separator = $text.IndexOf('=')
        if ($separator -gt 0 -and $text.Substring(0, $separator).Trim() -eq $Name) {
            return $text.Substring($separator + 1).Trim().Trim('"').Trim("'")
        }
    }
    return $null
}

function Read-SharedLog([string]$Path) {
    $stream = [System.IO.File]::Open(
        $Path,
        [System.IO.FileMode]::Open,
        [System.IO.FileAccess]::Read,
        [System.IO.FileShare]::ReadWrite
    )
    try {
        $reader = [System.IO.StreamReader]::new($stream)
        try { return $reader.ReadToEnd() }
        finally { $reader.Dispose() }
    }
    finally {
        if ($stream) { $stream.Dispose() }
    }
}

$sepayEnabled = (Get-SettingValue 'Payment__SePay__Enabled') -match '^(true|1|yes)$'
$tunnelProcess = $null
$stdoutLog = $null
$stderrLog = $null

if ($sepayEnabled) {
    $webhookApiKey = Get-SettingValue 'Payment__SePay__WebhookApiKey'
    if ([string]::IsNullOrWhiteSpace($webhookApiKey)) {
        $randomBytes = New-Object byte[] 32
        $randomGenerator = [System.Security.Cryptography.RandomNumberGenerator]::Create()
        try { $randomGenerator.GetBytes($randomBytes) }
        finally { $randomGenerator.Dispose() }
        $webhookApiKey = [BitConverter]::ToString($randomBytes).Replace('-', '').ToLowerInvariant()

        $lines = [System.IO.File]::ReadAllLines($envPath)
        $keyLineFound = $false
        for ($index = 0; $index -lt $lines.Length; $index++) {
            if ($lines[$index] -match '^\s*Payment__SePay__WebhookApiKey\s*=') {
                $lines[$index] = "Payment__SePay__WebhookApiKey=$webhookApiKey"
                $keyLineFound = $true
            }
        }
        if (!$keyLineFound) { $lines += "Payment__SePay__WebhookApiKey=$webhookApiKey" }
        [System.IO.File]::WriteAllLines($envPath, $lines, [System.Text.UTF8Encoding]::new($false))
        [Environment]::SetEnvironmentVariable('Payment__SePay__WebhookApiKey', $webhookApiKey, 'Process')
        Write-Host "Generated SePay webhook API key. Enter this key in SePay Webhooks > Authentication > API Key:" -ForegroundColor Yellow
        Write-Host $webhookApiKey -ForegroundColor Yellow
    }

    $cloudflared = Get-Command cloudflared -ErrorAction SilentlyContinue
    if ($null -eq $cloudflared) { throw 'cloudflared was not found on PATH. Install Cloudflare Tunnel before starting SePay.' }

    $logId = [Guid]::NewGuid().ToString('N')
    $stdoutLog = Join-Path $env:TEMP "electroshop-cloudflared-$logId.out.log"
    $stderrLog = Join-Path $env:TEMP "electroshop-cloudflared-$logId.err.log"
    $tunnelProcess = Start-Process -FilePath $cloudflared.Source `
        -ArgumentList @('tunnel', '--url', 'http://localhost:5247') `
        -NoNewWindow -PassThru -RedirectStandardOutput $stdoutLog -RedirectStandardError $stderrLog

    try {
        $publicOrigin = $null
        $deadline = (Get-Date).AddSeconds(60)
        while ((Get-Date) -lt $deadline -and $null -eq $publicOrigin) {
            if ($tunnelProcess.HasExited) { throw 'cloudflared exited before creating a Quick Tunnel.' }
            $logs = ''
            if (Test-Path -LiteralPath $stdoutLog) { $logs += Read-SharedLog $stdoutLog }
            if (Test-Path -LiteralPath $stderrLog) { $logs += Read-SharedLog $stderrLog }
            $match = [regex]::Match($logs, 'https://[a-z0-9-]+\.trycloudflare\.com')
            if ($match.Success) { $publicOrigin = $match.Value }
            else { Start-Sleep -Seconds 1 }
        }
        if ($null -eq $publicOrigin) { throw 'Timed out waiting for Cloudflare Quick Tunnel URL. Check cloudflared connectivity and try again.' }

        Write-Host ''
        Write-Host "SePay webhook URL: $publicOrigin/api/webhooks/sepay" -ForegroundColor Green
        Write-Host 'In SePay choose incoming transactions, JSON body, and API Key authentication.' -ForegroundColor Green
        Write-Host 'Quick Tunnel URLs change on restart; update the URL in SePay each time.' -ForegroundColor Yellow
        Write-Host ''
    }
    catch {
        if ($tunnelProcess -and !$tunnelProcess.HasExited) { Stop-Process -Id $tunnelProcess.Id -Force }
        if (Test-Path -LiteralPath $stdoutLog) { Get-Content -LiteralPath $stdoutLog -Tail 10 | Write-Host }
        if (Test-Path -LiteralPath $stderrLog) { Get-Content -LiteralPath $stderrLog -Tail 10 | Write-Host }
        if (Test-Path -LiteralPath $stdoutLog) { Remove-Item -LiteralPath $stdoutLog -Force }
        if (Test-Path -LiteralPath $stderrLog) { Remove-Item -LiteralPath $stderrLog -Force }
        throw
    }
}

Push-Location $apiPath
try { & $dotnetCommand run --launch-profile http }
finally {
    Pop-Location
    if ($tunnelProcess -and !$tunnelProcess.HasExited) { Stop-Process -Id $tunnelProcess.Id -Force }
    if ($stdoutLog -and (Test-Path -LiteralPath $stdoutLog)) { Remove-Item -LiteralPath $stdoutLog -Force }
    if ($stderrLog -and (Test-Path -LiteralPath $stderrLog)) { Remove-Item -LiteralPath $stderrLog -Force }
}

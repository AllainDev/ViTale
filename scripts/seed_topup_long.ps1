$ErrorActionPreference = 'Stop'

Set-Location 'D:/Project/Vitale/backend/tools/GenerateHanoiKb/bin/Release/net10.0'

$raw = docker inspect vitale_api --format '{{range .Config.Env}}{{println .}}{{end}}' 2>&1

function GetEnv([string]$name) {
    $line = ($raw | Select-String -Pattern ("^" + $name + "=")).Line
    if (-not $line) { throw "$name not set" }
    return $line.Split('=', 2)[1]
}

$env:MINIMAX_API_KEY = GetEnv 'MINIMAX_API_KEY'
$env:MINIMAX_BASE_URL = GetEnv 'MINIMAX_BASE_URL'
$env:MINIMAX_MODEL = 'MiniMax-M2.5'
$dbcs = (GetEnv 'DB_CONNECTION_STRING') -replace 'Host=db;', 'Host=localhost;'
$env:DB_CONNECTION_STRING = $dbcs

Write-Host "MINIMAX_MODEL: $env:MINIMAX_MODEL"
Write-Host "DB_CONNECTION_STRING: $($env:DB_CONNECTION_STRING.Substring(0, 60))..."
Write-Host ""
Write-Host "=== Starting TOPUP-LONG: delete short answers + re-seed with 200-350 word prompt ==="
Write-Host "    --topup --only-missing --only-facts"
Write-Host ""

& .\GenerateHanoiKb.exe --topup --only-missing --only-facts

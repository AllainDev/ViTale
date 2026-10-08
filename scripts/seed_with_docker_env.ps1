$ErrorActionPreference = 'Stop'

Set-Location 'D:/Project/Vitale/backend/tools/GenerateHanoiKb/bin/Release/net10.0'

# Get env vars from vitale_api container (avoids reading .env file)
$rawEnvs = docker inspect vitale_api --format '{{range .Config.Env}}{{println .}}{{end}}' 2>&1

function GetEnv([string]$name) {
    $line = ($rawEnvs | Select-String -Pattern "^${name}=").Line
    if (-not $line) { throw "$name not set in vitale_api container" }
    return $line.Split('=', 2)[1]
}

$env:MINIMAX_API_KEY = GetEnv 'MINIMAX_API_KEY'
$env:MINIMAX_BASE_URL = GetEnv 'MINIMAX_BASE_URL'
$env:MINIMAX_MODEL = GetEnv 'MINIMAX_MODEL'

# Get DB connection from container but rewrite Host=db -> Host=localhost since we're running outside docker
$dbcs = GetEnv 'DB_CONNECTION_STRING'
$dbcs = $dbcs -replace 'Host=db;', 'Host=localhost;'
$env:DB_CONNECTION_STRING = $dbcs

Write-Host "MINIMAX_API_KEY length: $($env:MINIMAX_API_KEY.Length)"
Write-Host "MINIMAX_BASE_URL: $env:MINIMAX_BASE_URL"
Write-Host "MINIMAX_MODEL: $env:MINIMAX_MODEL"
Write-Host "DB_CONNECTION_STRING: $($env:DB_CONNECTION_STRING.Substring(0, 60))..."
Write-Host ""
Write-Host "=== Starting seeding (Groq-Style tool with MiniMax provider) ==="
Write-Host ""

& .\GenerateHanoiKb.exe

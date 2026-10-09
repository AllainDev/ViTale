$ErrorActionPreference = 'Stop'

# Delete the 3 short entries (HCM en failed) so --only-missing re-seeds them.
# Also delete any remaining short entries that aren't worth keeping.
docker exec vitale_db psql -U postgres -d vitale_db -c "DELETE FROM hanoi_knowledge WHERE char_length(answer) < 800;"

Write-Host ""
Write-Host "Running seed (only-missing + only-facts)..."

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
Write-Host ""

& .\GenerateHanoiKb.exe --only-missing --only-facts

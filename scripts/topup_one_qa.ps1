$ErrorActionPreference = 'Stop'

$topicsToReset = Get-Content 'D:/Project/Vitale/scripts/topup_topics.txt' -Encoding UTF8 | Where-Object { $_.Trim() -ne '' }

foreach ($t in $topicsToReset) {
    $escaped = $t.Trim().Replace("'", "''")
    Write-Host "Deleting vi entry for: $t"
    docker exec vitale_db psql -U postgres -d vitale_db -c "DELETE FROM hanoi_knowledge WHERE topic='$escaped' AND language='vi';"
}

Write-Host ""
Write-Host "Re-running seed (top up vi only)..."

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

& .\GenerateHanoiKb.exe --only-missing --only-facts

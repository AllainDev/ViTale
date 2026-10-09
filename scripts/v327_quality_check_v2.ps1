$ErrorActionPreference = 'Stop'

$lines = Get-Content 'D:/Project/Vitale/scripts/v327_topics.txt' -Encoding UTF8 | Where-Object { $_.Trim() -ne '' }

Write-Host "=== V-32.7 Quality Check: entries >=500 chars (>=80 words) ==="
Write-Host ""
$ok = 0; $miss = 0
foreach ($t in $lines) {
    $escapedTopic = $t.Replace("'", "''")
    $sql = "SELECT language, COUNT(*) FROM hanoi_knowledge WHERE topic = '$escapedTopic' AND char_length(answer) >= 500 GROUP BY language ORDER BY language;"
    $result = docker exec vitale_db psql -U postgres -d vitale_db -tA -F '|' -c $sql 2>&1
    $vi = 0; $en = 0
    foreach ($line in $result) {
        $parts = $line.Split('|')
        if ($parts.Count -lt 2) { continue }
        if ($parts[0] -eq 'vi') { [int]::TryParse($parts[1], [ref]$vi) | Out-Null }
        elseif ($parts[0] -eq 'en') { [int]::TryParse($parts[1], [ref]$en) | Out-Null }
    }
    $mark = if ($vi -ge 1 -and $en -ge 1) { '[OK]' } else { '[GAP]' }
    if ($vi -ge 1 -and $en -ge 1) { $ok++ } else { $miss++ }
    Write-Host ("{0} {1,-55} vi={2} en={3}" -f $mark, $t, $vi, $en)
}
Write-Host ""
Write-Host ("=== Summary: {0}/19 topics have BOTH vi and en entries (>=500 chars), {1}/19 GAP ===" -f $ok, $miss)

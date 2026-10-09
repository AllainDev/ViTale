$ErrorActionPreference = 'Stop'

$lines = Get-Content 'D:/Project/Vitale/scripts/v327_topics.txt' -Encoding UTF8 | Where-Object { $_.Trim() -ne '' }

$unions = ''
foreach ($t in $lines) {
    $escaped = $t.Trim().Replace("'", "''")
    if ($unions -ne '') { $unions += ' UNION ALL ' }
    $unions += "SELECT '$escaped' AS topic"
}
$sql = "WITH t(topic) AS ($unions) SELECT t.topic, COALESCE(SUM(CASE WHEN h.language='vi' THEN 1 ELSE 0 END),0)::int AS vi_count, COALESCE(SUM(CASE WHEN h.language='en' THEN 1 ELSE 0 END),0)::int AS en_count FROM t LEFT JOIN hanoi_knowledge h ON h.topic=t.topic GROUP BY t.topic ORDER BY t.topic;"

Write-Host "=== V-32.7 DB coverage ==="
$out = docker exec vitale_db psql -U postgres -d vitale_db -tA -c $sql
$ok = 0; $miss = 0
foreach ($line in $out) {
    $parts = $line.Split('|')
    if ($parts.Count -lt 3) { continue }
    $topic = $parts[0]
    $vi = [int]$parts[1]
    $en = [int]$parts[2]
    $mark = if ($vi -ge 2 -and $en -ge 2) { '✓' } else { 'X' }
    if ($vi -ge 2 -and $en -ge 2) { $ok++ } else { $miss++ }
    Write-Host ("$mark {0,-55} vi={1} en={2}" -f $topic, $vi, $en)
}
Write-Host ""
Write-Host "=== Summary: $ok/19 fully seeded, $miss missing ==="

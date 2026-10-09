$ErrorActionPreference = 'Stop'

docker exec -i vitale_db psql -U postgres -d vitale_db -At -F '|' -c "SELECT topic, language, category, question, replace(replace(answer, E'\n', ' / '), E'\r', ''), keywords FROM hanoi_knowledge WHERE language = 'vi' ORDER BY topic, id;" > 'D:/Project/Vitale/data_raw.txt'

$raw = Get-Content 'D:/Project/Vitale/data_raw.txt' -Encoding UTF8
Write-Host "Raw lines: $($raw.Count)"

$data = $raw | Where-Object { $_ -and $_ -notmatch '^(psql:|ERROR|notice:|WARNING|---|rows)' }

$csv = @()
$csv += 'stt,topic,category,question,answer,keywords'
$stt = 0
foreach ($line in $data) {
    if ($line -notmatch '\|') { continue }
    $parts = $line.Split('|', 6)
    if ($parts.Count -lt 6) { continue }
    $stt++
    $cleanTopic = $parts[0]
    $cleanCat   = $parts[2]
    $cleanQ     = $parts[3]
    $cleanA     = $parts[4]
    $cleanK     = $parts[5]
    $csv += "`"$stt`",`"$cleanTopic`",`"$cleanCat`",`"$cleanQ`",`"$cleanA`",`"$cleanK`""
}

Set-Content -Path 'D:/Project/Vitale/data_export_vi.csv' -Value $csv -Encoding UTF8
Write-Host "Saved $($stt) entries to D:/Project/Vitale/data_export_vi.csv"

$ErrorActionPreference = 'Stop'

# Get all vi answers with word count
docker exec -i vitale_db psql -U postgres -d vitale_db -At -F '|' -c "SELECT topic, language, category, length(answer) AS char_len, array_length(string_to_array(answer, ' '), 1) AS word_count FROM hanoi_knowledge WHERE language='vi' ORDER BY word_count;" > 'D:/Project/Vitale/answer_lengths.txt'

$raw = Get-Content 'D:/Project/Vitale/answer_lengths.txt' -Encoding UTF8
$data = $raw | Where-Object { $_ -match '\|' -and $_ -notmatch '^(topic|---|rows|psql)' }

$rows = @()
foreach ($line in $data) {
    $parts = $line.Split('|')
    if ($parts.Count -lt 5) { continue }
    $rows += [PSCustomObject]@{
        Topic    = $parts[0]
        Lang     = $parts[1]
        Category = $parts[2]
        Chars    = [int]$parts[3]
        Words    = [int]$parts[4]
    }
}

Write-Host "Total vi entries: $($rows.Count)"
Write-Host ""
Write-Host "=== Word count distribution ==="
$buckets = @(
    @{ Min = 0;   Max = 50;  Label = '0-50 (too short)' },
    @{ Min = 50;  Max = 100; Label = '50-100 (short)' },
    @{ Min = 100; Max = 200; Label = '100-200 (target)' },
    @{ Min = 200; Max = 400; Label = '200-400 (good)' },
    @{ Min = 400; Max = 999999; Label = '400+ (great)' }
)
foreach ($b in $buckets) {
    $count = ($rows | Where-Object { $_.Words -ge $b.Min -and $_.Words -lt $b.Max }).Count
    Write-Host ("  {0,-22} : {1} entries" -f $b.Label, $count)
}

Write-Host ""
Write-Host "=== Statistics ==="
$allWords = $rows | ForEach-Object { $_.Words }
$avg = ($allWords | Measure-Object -Average).Average
$min = ($allWords | Measure-Object -Minimum).Minimum
$max = ($allWords | Measure-Object -Maximum).Maximum
Write-Host ("  Average: {0:N0} words" -f $avg)
Write-Host ("  Min:     {0} words" -f $min)
Write-Host ("  Max:     {0} words" -f $max)

Write-Host ""
Write-Host "=== Shortest 15 vi answers (top up needed) ==="
$short = $rows | Sort-Object Words | Select-Object -First 15
foreach ($r in $short) {
    Write-Host ("  {0,3} words | {1,-50} | {2}" -f $r.Words, $r.Topic, $r.Category)
}

Write-Host ""
Write-Host "=== Per-topic summary: 1st/2nd answer word counts ==="
$byTopic = $rows | Group-Object Topic
$shortSummary = @()
foreach ($grp in $byTopic) {
    $sorted = $grp.Group | Sort-Object Words
    $shortSummary += [PSCustomObject]@{
        Topic  = $grp.Name
        First  = $sorted[0].Words
        Second = if ($sorted.Count -gt 1) { $sorted[1].Words } else { 0 }
    }
}
$bad = $shortSummary | Where-Object { ($_.First + $_.Second) -lt 200 } | Sort-Object { $_.First + $_.Second }
Write-Host "Topics where BOTH answers combined < 200 words: $($bad.Count)"
foreach ($b in $bad) {
    Write-Host ("  Total {0,3} (1st={1} 2nd={2}) | {3}" -f ($b.First + $b.Second), $b.First, $b.Second, $b.Topic)
}

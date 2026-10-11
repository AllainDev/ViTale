$ErrorActionPreference = 'Stop'

$rows = Get-Content 'D:/Project/Vitale/data_export_vi.csv' -Encoding UTF8

# Parse CSV; deduplicate topic (first row wins)
$seen = @{}
$unique = New-Object 'System.Collections.Generic.List[psobject]'
$stt = 0
for ($i = 1; $i -lt $rows.Count; $i++) {
    $line = $rows[$i]
    if (-not $line.Trim()) { continue }

    # Quick CSV parse: split fields respecting quotes
    $fields = New-Object 'System.Collections.Generic.List[string]'
    $cur = ''
    $inQuote = $false
    for ($j = 0; $j -lt $line.Length; $j++) {
        $c = $line[$j]
        if ($c -eq '"') {
            if ($inQuote -and $j + 1 -lt $line.Length -and $line[$j + 1] -eq '"') {
                $cur += '"'; $j++
            } else {
                $inQuote = -not $inQuote
            }
        } elseif ($c -eq ',' -and -not $inQuote) {
            $fields.Add($cur); $cur = ''
        } else {
            $cur += $c
        }
    }
    $fields.Add($cur)
    if ($fields.Count -lt 6) { continue }
    $topic = $fields[1]
    if ($seen.ContainsKey($topic)) { continue }
    $seen[$topic] = $true
    $stt++
    $unique.Add([PSCustomObject]@{
        STT      = $stt
        Topic    = $topic
        Category = $fields[2]
        Question = $fields[3]
        Answer   = $fields[4]
        Keywords = $fields[5]
    })
}

Write-Host "Distinct topics (Vietnamese, one row each): $($unique.Count)"
Write-Host ""

# Save deduped JSON
$unique | ConvertTo-Json -Depth 3 | Set-Content -Path 'D:/Project/Vitale/data_deduped.json' -Encoding UTF8

# Show category counts
$unique | Group-Object Category | Sort-Object Name | ForEach-Object {
    Write-Host ("  {0,-20} : {1} topics" -f $_.Name, $_.Count)
}

Write-Host ""
Write-Host "=== All 70 distinct topics by category ==="
foreach ($cat in ($unique | Group-Object Category | Sort-Object Name)) {
    Write-Host ""
    Write-Host "### $($cat.Name) ($($cat.Count))"
    Write-Host ""
    $topics = $cat.Group | Sort-Object STT
    foreach ($t in $topics) {
        $ansPreview = $t.Answer.Substring(0, [Math]::Min(150, $t.Answer.Length))
        Write-Host "  $($t.STT). **$($t.Topic)**"
        Write-Host "     $ansPreview..."
        Write-Host ""
    }
}

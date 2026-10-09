$ErrorActionPreference = 'Stop'

# Get full data: one vi answer per topic (the most informative)
$rows = docker exec vitale_db psql -U postgres -d vitale_db -tA -c "SELECT topic, language, question, answer, keywords, category FROM hanoi_knowledge ORDER BY topic, language, ROW_NUMBER() OVER (PARTITION BY topic, language ORDER BY created_at)" 2>&1

# Parse output into structured list
$entries = New-Object 'System.Collections.Generic.List[psobject]'
$current = $null
foreach ($line in $rows) {
    if (-not $line) { continue }
    # psql -tA tab-sep format: topic|lang|question|answer|keywords|category
    $parts = $line -split "`t", 6
    if ($parts.Count -lt 6) { continue }
    $obj = [PSCustomObject]@{
        Topic    = $parts[0]
        Lang     = $parts[1]
        Question = $parts[2]
        Answer   = $parts[3]
        Keywords = $parts[4]
        Category = $parts[5]
    }
    $entries.Add($obj)
}

Write-Host "Total rows: $($entries.Count)"
Write-Host "Distinct topics: $(($entries | Select-Object Topic -Unique).Count)"
Write-Host ""

# Group by topic, take first vi answer
$byTopic = $entries | Group-Object Topic
$stt = 0
$table = New-Object 'System.Collections.Generic.List[psobject]'
foreach ($grp in $byTopic) {
    $viList = $grp.Group | Where-Object { $_.Lang -eq 'vi' }
    $best = if ($viList) { $viList[0] } else { $grp.Group[0] }
    $stt++
    $table.Add([PSCustomObject]@{
        STT      = $stt
        Topic    = $grp.Name
        Category = $best.Category
        Question = $best.Question
        Answer   = $best.Answer
        Keywords = $best.Keywords
    })
}

# Save full to file so user can keep it
$table | Export-Csv -Path 'D:/Project/Vitale/data_export_v327.csv' -NoTypeInformation -Encoding UTF8

Write-Host "=== Full export saved to data_export_v327.csv ==="
Write-Host ""
Write-Host "=== Sample (first 5 entries): ==="
$table | Select-Object -First 5 | Format-Table STT, Topic, Category, @{Name='AnswerSnippet';Expression={ if ($_.Answer.Length -gt 80) { $_.Answer.Substring(0,80)+'...' } else { $_.Answer } } }

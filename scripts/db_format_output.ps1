$ErrorActionPreference = 'Stop'

$csv = Get-Content 'D:/Project/Vitale/data_export_vi.csv' -Encoding UTF8

$rows = @()
for ($i = 1; $i -lt $csv.Count; $i++) {
    $line = $csv[$i]
    if (-not $line.Trim()) { continue }
    $fields = @()
    $cur = ''
    $inQuote = $false
    for ($j = 0; $j -lt $line.Length; $j++) {
        $c = $line[$j]
        if ($c -eq '"') {
            if ($inQuote -and $j + 1 -lt $line.Length -and $line[$j + 1] -eq '"') { $cur += '"'; $j++ }
            else { $inQuote = -not $inQuote }
        } elseif ($c -eq ',' -and -not $inQuote) {
            $fields += $cur; $cur = ''
        } else { $cur += $c }
    }
    $fields += $cur
    if ($fields.Count -lt 6) { continue }
    $rows += [PSCustomObject]@{
        STT      = [int]$fields[0]
        Topic    = $fields[1]
        Category = $fields[2]
        Question = $fields[3]
        Answer   = $fields[4]
        Keywords = $fields[5]
    }
}

$seen = @{}
$unique = @()
foreach ($r in $rows) {
    if ($seen.ContainsKey($r.Topic)) { continue }
    $seen[$r.Topic] = $true
    $unique += $r
}

$stt = 0
$outLines = @()
$template = Get-Content 'D:/Project/Vitale/scripts/format_template.txt' -Encoding UTF8
$outLines += $template

$categories = $unique | Group-Object Category | Sort-Object Name
foreach ($cat in $categories) {
    $sorted = $cat.Group | Sort-Object Topic
    foreach ($r in $sorted) {
        $stt++
        $line = ("{0,3} | {1,-17} | {2}" -f $stt, $r.Category, $r.Topic)
        $outLines += $line
    }
}

$outLines | Out-File -FilePath 'D:/Project/Vitale/list_pretty.txt' -Encoding UTF8
$outLines | ForEach-Object { Write-Host $_ }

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

# Build rows HTML
$rowsHtml = @()
$stt = 0
$cats = $unique | Group-Object Category | Sort-Object Name
foreach ($cat in $cats) {
    $sorted = $cat.Group | Sort-Object Topic
    foreach ($r in $sorted) {
        $stt++
        $snip = $r.Answer
        if ($snip.Length -gt 220) { $snip = $snip.Substring(0, 220) }
        $snipHtml = [System.Net.WebUtility]::HtmlEncode($snip)
        $q = [System.Net.WebUtility]::HtmlEncode($r.Question)
        $t = [System.Net.WebUtility]::HtmlEncode($r.Topic)
        $cn = $r.Category
        $rowsHtml += "<tr><td>$stt</td><td><span class='cat cat-$cn'>$cn</span></td><td class='t'>$t</td><td class='snip'>$q</td><td class='snip'>$snipHtml...</td></tr>"
    }
}

$rowsStr = $rowsHtml -join "`n"
$template = Get-Content 'D:/Project/Vitale/scripts/html_template.txt' -Encoding UTF8 -Raw
$html = $template -replace '__ROWS__', $rowsStr

# Save
$utf8NoBom = New-Object System.Text.UTF8Encoding $False
[System.IO.File]::WriteAllText('D:/Project/Vitale/v327_data.html', $html, $utf8NoBom)
Write-Host "Wrote D:/Project/Vitale/v327_data.html ($stt entries)"

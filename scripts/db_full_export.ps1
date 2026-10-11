$ErrorActionPreference = 'Stop'

$raw = docker exec -i vitale_db psql -U postgres -d vitale_db -At -F '|' -c "SELECT topic, language, category, replace(replace(answer, E'\n', ' / '), E'\r', ''), keywords FROM hanoi_knowledge WHERE language = 'vi' ORDER BY category, topic, id;"

$lines = $raw -split "`r?`n"

$entries = @{}
foreach ($line in $lines) {
    if (-not $line -or $line -notmatch '\|') { continue }
    $parts = $line.Split('|', 5)
    if ($parts.Count -lt 5) { continue }
    $topic    = $parts[0]
    $cat      = $parts[2]
    $answer   = $parts[3]
    $keywords = $parts[4]
    if (-not $entries.ContainsKey($topic)) {
        $entries[$topic] = [PSCustomObject]@{
            Topic    = $topic
            Category = $cat
            Answer   = $answer
            Keywords = $keywords
        }
    }
}

Write-Host "Distinct topics: $($entries.Count)"
Write-Host ""
Write-Host "=== CATEGORY BREAKDOWN ==="
$entries.Values | Group-Object Category | Sort-Object Name | ForEach-Object {
    Write-Host ("  {0,-20} : {1} topics" -f $_.Name, $_.Count)
}

Write-Host ""
Write-Host "=== FOOD/RESTAURANT topics (Category=food OR name has cafe/Quan/Nha hang): ==="
$entries.Values | Where-Object {
    ($_.Category -match 'food') -or
    ($_.Topic -match 'Quán|nhà hàng|phở|bún|bánh|cà phê|cafe|coffee|Pho|Bun|banh')
} | ForEach-Object {
    $snip = $_.Answer.Substring(0, [Math]::Min(120, $_.Answer.Length))
    Write-Host "  - $($_.Topic) | $($_.Category)"
    Write-Host "    $snip..."
    Write-Host ""
}

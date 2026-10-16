$ErrorActionPreference = 'Stop'

$viRaw = Get-Content 'D:/Project/Vitale/scripts/accessories_vi.txt' -Encoding UTF8 | Where-Object { $_.Trim() -ne '' }
$enRaw = Get-Content 'D:/Project/Vitale/scripts/accessories_en.txt' -Encoding UTF8 | Where-Object { $_.Trim() -ne '' }

function ParseAccessoryEntry([string]$line) {
    $idx1 = $line.IndexOf('|')
    if ($idx1 -lt 0) { return $null }
    $topic = $line.Substring(0, $idx1)
    $rest = $line.Substring($idx1 + 1)
    $idx2 = $rest.IndexOf('|')
    if ($idx2 -lt 0) { return $null }
    $text = $rest.Substring(0, $idx2)
    $src = $rest.Substring($idx2 + 1)
    return [PSCustomObject]@{ Topic = $topic; Text = $text; Source = $src }
}

$viMap = @{}
foreach ($line in $viRaw) {
    $e = ParseAccessoryEntry $line
    if ($e) { $viMap[$e.Topic] = $e }
}
$enMap = @{}
foreach ($line in $enRaw) {
    $e = ParseAccessoryEntry $line
    if ($e) { $enMap[$e.Topic] = $e }
}

function SqlEscape([string]$s) { return $s.Replace("'", "''") }

$catMap = @{}
Get-Content 'D:/Project/Vitale/scripts/accessories_categories.txt' -Encoding UTF8 | ForEach-Object {
    $parts = $_.Split('|')
    $catMap[$parts[0].Trim()] = $parts[1].Trim()
}

$sqlFile = 'D:/Project/Vitale/scripts/insert_accessories.sql'
$sqlContent = New-Object 'System.Collections.Generic.List[string]'
foreach ($topic in $catMap.Keys) {
    $category = $catMap[$topic]
    $vi = $viMap[$topic]
    $en = $enMap[$topic]
    if (-not $vi -or -not $en) { continue }

    $escTopic = SqlEscape $topic
    $escViText = SqlEscape $vi.Text
    $escViSource = SqlEscape $vi.Source
    $escEnText = SqlEscape $en.Text
    $escEnSource = SqlEscape $en.Source
    $escViQ = SqlEscape "Ke ve $topic va y nghia lich su?"
    $escEnQ = SqlEscape "Tell me about $topic"

    $sqlContent.Add("INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (gen_random_uuid(), '$category', '$escTopic', '$escViQ', '$escViText', 'vi', 'phu kien vi', '$escViSource', true, NOW());")
    $sqlContent.Add("INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (gen_random_uuid(), '$category', '$escTopic', '$escEnQ', '$escEnText', 'en', 'accessory en', '$escEnSource', true, NOW());")
}

$utf8 = New-Object System.Text.UTF8Encoding $False
[System.IO.File]::WriteAllText($sqlFile, ($sqlContent -join "`n"), $utf8)

Write-Host "SQL written to $sqlFile"
Write-Host "Piping into docker psql..."
$output = Get-Content $sqlFile -Raw -Encoding UTF8 | docker exec -i vitale_db psql -U postgres -d vitale_db 2>&1
Write-Host $output

Write-Host ""
Write-Host "Done."

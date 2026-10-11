$ErrorActionPreference = 'Stop'

$keyFactsPath = 'D:/Project/Vitale/backend/tools/GenerateHanoiKb/key-facts.json'
$rawJson = Get-Content $keyFactsPath -Raw -Encoding UTF8

$catMap = @{}
Get-Content 'D:/Project/Vitale/scripts/v327_categories.txt' -Encoding UTF8 | Where-Object { $_.Trim() -ne '' } | ForEach-Object {
    $parts = $_.Split('|', 2)
    $catMap[$parts[0].Trim()] = $parts[1].Trim()
}

function ExtractField([string]$json, [string]$topic, [string]$field) {
    $idx = $json.IndexOf('"' + $topic + '":')
    if ($idx -lt 0) { return $null }
    $braceStart = $json.IndexOf('{', $idx)
    if ($braceStart -lt 0) { return $null }
    $depth = 1
    $p = $braceStart + 1
    while ($p -lt $json.Length -and $depth -gt 0) {
        $c = $json[$p]
        if ($c -eq '{') { $depth++ }
        elseif ($c -eq '}') { $depth-- }
        $p++
    }
    $body = $json.Substring($braceStart, $p - $braceStart)
    $pat = '"' + $field + '"\s*:\s*"(?<val>(?:[^"\\]|\\.)*)"'
    $m = [regex]::Match($body, $pat)
    if ($m.Success) {
        return $m.Groups['val'].Value -replace '\\n', "`n" -replace '\\"', '"'
    }
    return $null
}

function SqlEscape([string]$s) {
    return $s.Replace("'", "''")
}

foreach ($topic in $catMap.Keys) {
    $category = $catMap[$topic]
    $viText = ExtractField $rawJson $topic 'vi'
    $enText = ExtractField $rawJson $topic 'en'

    if (-not $viText -or $viText.Length -lt 100) {
        Write-Host "SKIP (no vi text): $topic"
        continue
    }
    if (-not $enText -or $enText.Length -lt 100) {
        $enText = $viText
    }

    $escTopic = SqlEscape $topic
    $escapedQ = SqlEscape "Ke ve $topic va y nghia voi lich su Hanoi?"

    # Check per lang - only insert if missing
    $viCount = docker exec vitale_db psql -U postgres -d vitale_db -tA -c "SELECT COUNT(*) FROM hanoi_knowledge WHERE topic = '$escTopic' AND language = 'vi' AND char_length(answer) >= 800" 2>&1 | Out-String
    $enCount = docker exec vitale_db psql -U postgres -d vitale_db -tA -c "SELECT COUNT(*) FROM hanoi_knowledge WHERE topic = '$escTopic' AND language = 'en' AND char_length(answer) >= 800" 2>&1 | Out-String

    $viN = 0; $enN = 0
    [int]::TryParse($viCount.Trim(), [ref]$viN) | Out-Null
    [int]::TryParse($enCount.Trim(), [ref]$enN) | Out-Null

    $needsVi = $viN -lt 1
    $needsEn = $enN -lt 1

    if (-not $needsVi -and -not $needsEn) {
        Write-Host "[skip] $topic already has both lang long"
        continue
    }

    $status = @()
    if ($needsVi) { $status += "vi" }
    if ($needsEn) { $status += "en" }
    Write-Host "[fill $($status -join '+')] $topic (have vi=$viN en=$enN)"

    if ($needsVi) {
        $escVi = SqlEscape $viText
        docker exec vitale_db psql -U postgres -d vitale_db -tA -c "INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (gen_random_uuid(), '$category', '$escTopic', '$escapedQ', '$escVi', 'vi', 'recovered v32.7', 'ViTale KB v32.7', true, NOW());" 2>&1 | Select-String 'ERROR|INSERT' | ForEach-Object { Write-Host "  vi: $_" }
    }
    if ($needsEn) {
        $escEn = SqlEscape $enText
        $enQ = SqlEscape "Tell me the story of $topic and its historical significance"
        docker exec vitale_db psql -U postgres -d vitale_db -tA -c "INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (gen_random_uuid(), '$category', '$escTopic', '$enQ', '$escEn', 'en', 'recovered v32.7', 'ViTale KB v32.7', true, NOW());" 2>&1 | Select-String 'ERROR|INSERT' | ForEach-Object { Write-Host "  en: $_" }
    }
}

Write-Host ""
Write-Host "Done. Re-run v327_quality_check.ps1 to verify."

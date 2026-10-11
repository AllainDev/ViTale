$ErrorActionPreference = 'Stop'

# 1. Read key-facts.json
$keyFactsPath = 'D:/Project/Vitale/backend/tools/GenerateHanoiKb/key-facts.json'
$rawJson = Get-Content $keyFactsPath -Raw -Encoding UTF8

# 2. Load topic->category map
$catMap = @{}
Get-Content 'D:/Project/Vitale/scripts/v327_categories.txt' -Encoding UTF8 | Where-Object { $_.Trim() -ne '' } | ForEach-Object {
    $parts = $_.Split('|', 2)
    $catMap[$parts[0].Trim()] = $parts[1].Trim()
}

# 3. For each topic, parse the vi/en text from key-facts.json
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

# 4. Process each topic
$successCount = 0
$skipped = 0
foreach ($topic in $catMap.Keys) {
    $category = $catMap[$topic]
    $viText = ExtractField $rawJson $topic 'vi'
    $enText = ExtractField $rawJson $topic 'en'

    if (-not $viText -or $viText.Length -lt 100) {
        Write-Host "SKIP (no vi text): $topic"
        $skipped++
        continue
    }
    if (-not $enText -or $enText.Length -lt 100) {
        $enText = $viText
    }

    # Skip if already has data with long answer
    $existing = docker exec vitale_db psql -U postgres -d vitale_db -tA -c "SELECT COUNT(*) FROM hanoi_knowledge WHERE topic = '$($topic -replace "'", "''")' AND char_length(answer) >= 800" 2>&1 | Out-String
    if ($existing.Trim() -match '^\d+$') {
        $existingNum = [int]$existing.Trim()
        if ($existingNum -ge 2) {
            Write-Host "ALREADY (2+ long): $topic"
            $skipped++
            continue
        }
    }

    # Question for chatbot (English-clean, no Vietnamese since rest of infrastructure is clean for en)
    $viQ = "Ke ve $topic va y nghia lich su voi Hanoi?"
    $enQ = "Tell me the story of $topic and its historical significance to Hanoi"

    $escTopic = SqlEscape $topic
    $escViQ = SqlEscape $viQ
    $escEnQ = SqlEscape $enQ
    $escViText = SqlEscape $viText
    $escEnText = SqlEscape $enText

    Write-Host "Inserting: $topic ($category) vi=$($viText.Length) chars en=$($enText.Length) chars"

    # INSERT vi row
    $resultVi = docker exec vitale_db psql -U postgres -d vitale_db -tA -c "INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (gen_random_uuid(), '$category', '$escTopic', '$escViQ', '$escViText', 'vi', 'recovered v32.7', 'ViTale KB v32.7', true, NOW());" 2>&1
    Write-Host "  vi: $(($resultVi | Select-String 'ERROR|INSERT') -join ' / ')"
    if ($resultVi -match 'ERROR') { Write-Host "  vi ERROR details: $($resultVi -join '`n')" }

    # INSERT en row
    $resultEn = docker exec vitale_db psql -U postgres -d vitale_db -tA -c "INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (gen_random_uuid(), '$category', '$escTopic', '$escEnQ', '$escEnText', 'en', 'recovered v32.7', 'ViTale KB v32.7', true, NOW());" 2>&1
    Write-Host "  en: $(($resultEn | Select-String 'ERROR|INSERT') -join ' / ')"
    if ($resultEn -match 'ERROR') { Write-Host "  en ERROR details: $($resultEn -join '`n')" }

    $successCount++
}

Write-Host ""
Write-Host "Done. Inserted: $successCount, Skipped: $skipped"

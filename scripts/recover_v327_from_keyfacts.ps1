$ErrorActionPreference = 'Stop'

# Strategy: Read key-facts.json (which has 70 high-quality entries with history/legend text),
# then DIRECTLY INSERT into hanoi_knowledge for the 19 V-32.7 topics that need recovery.
# Each entry becomes 1 row per language (vi, en) with the key-fact text as the 'answer'.

$keyFactsPath = 'D:/Project/Vitale/backend/tools/GenerateHanoiKb/key-facts.json'
$rawJson = Get-Content $keyFactsPath -Raw -Encoding UTF8

# Use a simpler regex parser since ConvertFrom-Json is awkward with Vietnamese in PS5.1
$facts = @{}
# Match "Key": { sections
$regex = '"(?<key>[^"]+)":\s*\{\s*"confidence":\s*"(?<conf>[^"]+)"'
$matches = [regex]::Matches($rawJson, $regex)
foreach ($m in $matches) {
    $facts[$m.Groups['key'].Value] = @{ Confidence = $m.Groups['conf'].Value }
}

# For each key, parse vi, en, sources
$keyRegex = [regex]'"(?<key>[^"]+)":\s*\{(?<body>(?:[^{}]|\{[^{}]*\})*)\}'
$matches = $keyRegex.Matches($rawJson)
foreach ($m in $matches) {
    $k = $m.Groups['key'].Value
    $body = $m.Groups['body'].Value
    if (-not $facts.ContainsKey($k)) { continue }
    # Extract vi text
    $viMatch = [regex]::Match($body, '"vi"\s*:\s*"(?<text>(?:[^"\\]|\\.)*)"')
    if ($viMatch.Success) {
        $facts[$k].Vi = $viMatch.Groups['text'].Value -replace '\\n', "`n" -replace '\\"', '"'
    }
    $enMatch = [regex]::Match($body, '"en"\s*:\s*"(?<text>(?:[^"\\]|\\.)*)"')
    if ($enMatch.Success) {
        $facts[$k].En = $enMatch.Groups['text'].Value -replace '\\n', "`n" -replace '\\"', '"'
    }
    # Confidence
    $confMatch = [regex]::Match($body, '"confidence"\s*:\s*"(?<text>[^"]+)"')
    if ($confMatch.Success) { $facts[$k].Confidence = $confMatch.Groups['text'].Value }
    # Category inferred from key prefix
    $facts[$k].Category = 'history'
}

Write-Host "Loaded $($facts.Count) entries from key-facts.json"

# The 17 V-32.7 topics that need recovery (per latest v327_check)
$v327Topics = @{
    '36 streets of Old Quarter' = '36 phố phường có từ bao giờ'
    'Hanoi 36 phố phường 1000 years crafts' = '36 phố phường 1000 năm'
    'Hanoi calligraphers Tết streets' = 'ông đồ thư pháp Tết'
    'Ho Chi Minh Mausoleum' = 'lăng Chủ tịch Hồ Chí Minh'
    'Hoan Kiem Lake' = 'hồ Hoàn Kiếm'
    'Hàng Bông cotton street history' = 'phố Hàng Bông'
    'Hàng Bạc silver street craft' = 'phố Hàng Bạc'
    'Hàng Mã funeral paper street' = 'phố Hàng Mã'
    'Imperial Citadel of Thang Long' = 'Hoàng thành Thăng Long'
    'Múa rối nước Thủy Cung village origin' = 'làng rối nước Đào Thục'
    'Nhà tù Hỏa Lò ''Hilton of Hanoi'' history' = 'nhà tù Hỏa Lò'
    'Phố Pháp French Quarter Hanoi' = 'khu phố Pháp Hà Nội'
    'Phố cổ Hà Nội architecture age' = 'kiến trúc phố cổ'
    'Tet Nguyen Dan Lunar New Year traditions' = 'Tết Nguyên Đán'
    'Vietnamese street food etiquette' = 'văn hoá ẩm thực'
    'Water puppetry múa rối nước' = 'múa rối nước'
    'One Pillar Pagoda' = 'Chùa Một Cột'
}

foreach ($key in $v327Topics.Keys) {
    if (-not $facts.ContainsKey($key)) {
        Write-Host "  SKIP (not in key-facts): $key"
        continue
    }
    $f = $facts[$key]
    $viText = $f.Vi
    $enText = $f.En
    $conf = $f.Confidence
    Write-Host "  OK: $key (conf=$conf vi_len=$($viText.Length) en_len=$($enText.Length))"
}

Write-Host ""
Write-Host "Done. Loaded $(($facts.Keys | Where-Object { $v327Topics.ContainsKey($_) }).Count) of 17 V-32.7 topics."

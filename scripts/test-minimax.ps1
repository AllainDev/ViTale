#Requires -Version 5.1
<#
.SYNOPSIS
    ViTale - goi thang MiniMax API de kiem tra key / base URL / model (TASK-00 buoc 6.2).
.DESCRIPTION
    Doc MINIMAX_* tu file .env ma APP THAT SU DUNG (mac dinh backend\WebApi\.env).
    KHONG BAO GIO in key ra man hinh.

    .\scripts\test-minimax.ps1                          # kiem tra voi cau hinh trong .env
    .\scripts\test-minimax.ps1 -AllRegions              # thu ca Global va China, bao host nao dung
    .\scripts\test-minimax.ps1 -CompareWithClaudeCode   # so key/host voi cau hinh Claude Code cua ban
    .\scripts\test-minimax.ps1 -BaseUrl https://api.minimaxi.com/v1
    .\scripts\test-minimax.ps1 -Model MiniMax-M2
    .\scripts\test-minimax.ps1 -FakeKey                 # key gia de xem 401 trong ra sao
    .\scripts\test-minimax.ps1 -EnvFile .env            # doc tu .env goc (docker-compose)
#>

param(
    [string]$EnvFile = 'backend\WebApi\.env',
    [string]$BaseUrl,
    [string]$Model,
    [switch]$AllRegions,
    [switch]$CompareWithClaudeCode,
    [switch]$FakeKey
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$path = Join-Path $repo $EnvFile

$Regions = [ordered]@{
    'Global (platform.minimax.io)'  = 'https://api.minimax.io/v1'
    'China  (platform.minimaxi.com)' = 'https://api.minimaxi.com/v1'
}

function Read-EnvValue([string]$File, [string]$Key) {
    foreach ($line in [System.IO.File]::ReadAllLines($File)) {
        if ($line -match "^\s*$Key\s*=\s*(.*)$") {
            return $Matches[1].Trim().Trim('"').Trim("'")
        }
    }
    return $null
}

function Get-Sha([string]$s) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    $b = $sha.ComputeHash([System.Text.Encoding]::UTF8.GetBytes($s))
    return ([BitConverter]::ToString($b) -replace '-', '')
}

function Invoke-MiniMax([string]$Base, [string]$Key, [string]$ModelName) {
    $url = $Base.TrimEnd('/') + '/chat/completions'
    $body = @{
        model           = $ModelName
        messages        = @(@{ role = 'user'; content = 'Chao ban, tra loi mot cau ngan bang tieng Viet.' })
        max_tokens      = 512
        reasoning_split = $true
    } | ConvertTo-Json -Depth 5 -Compress

    # Body ghi ra file tam: tranh loi escape dau nhay khi truyen JSON qua command line
    $tmp = [System.IO.Path]::GetTempFileName()
    [System.IO.File]::WriteAllText($tmp, $body, (New-Object System.Text.UTF8Encoding($false)))
    try {
        # Header la MOT doi so duy nhat -> khong bi tach nhu kieu 'Bearer ' + $key
        $auth = "Authorization: Bearer $Key"
        $raw = & curl.exe -s -S --max-time 60 -w "`n__HTTP_STATUS__%{http_code}" `
            -X POST $url -H $auth -H 'Content-Type: application/json' `
            --data-binary "@$tmp" 2>&1 | Out-String
    } finally {
        Remove-Item $tmp -ErrorAction SilentlyContinue
    }
    $status = 0
    $m = [regex]::Match($raw, '__HTTP_STATUS__(\d{3})')
    if ($m.Success) { $status = [int]$m.Groups[1].Value }
    return @{ Url = $url; Status = $status; Body = ($raw -replace '__HTTP_STATUS__\d{3}', '').Trim() }
}

# ---------------------------------------------------------------------------
if (-not (Test-Path $path)) {
    Write-Host "Khong tim thay $path" -ForegroundColor Red
    exit 1
}

$key      = Read-EnvValue $path 'MINIMAX_API_KEY'
$envBase  = Read-EnvValue $path 'MINIMAX_BASE_URL'
$envModel = Read-EnvValue $path 'MINIMAX_MODEL'

$base = $BaseUrl
if (-not $base) { $base = $envBase }
if (-not $base) { $base = 'https://api.minimax.io/v1' }
if (-not $Model) { $Model = $envModel }
if (-not $Model) { $Model = 'MiniMax-M2.5' }
if ($FakeKey)    { $key = 'sai-key-co-tinh-de-test-401' }

if (-not $key -or $key -match '^(your_|CHANGE|<)') {
    Write-Host "MINIMAX_API_KEY trong $EnvFile dang trong hoac la placeholder." -ForegroundColor Red
    exit 1
}

$kind = 'khong ro'
if ($key.StartsWith('sk-cp-'))  { $kind = 'Coding/Token Plan (sk-cp-)' }
elseif ($key.StartsWith('sk-api-')) { $kind = 'Pay-as-you-go (sk-api-)' }
elseif ($key.StartsWith('eyJ'))     { $kind = 'key kieu JWT cu (eyJ...)' }

Write-Host ''
Write-Host ("File env : {0}" -f $EnvFile)
Write-Host ("Key      : {0} ky tu, loai: {1}{2}" -f $key.Length, $kind, $(if ($FakeKey) { ' (KEY GIA)' } else { '' }))
Write-Host ("Model    : {0}" -f $Model)

$groq = Read-EnvValue $path 'GROQ_API_KEYS'
if ($groq) {
    Write-Host ''
    Write-Host "CANH BAO: $EnvFile dang co GROQ_API_KEYS - app se thu GROQ TRUOC, MiniMax chi la du phong." -ForegroundColor Yellow
    Write-Host '  Comment 3 dong GROQ_* trong file do truoc khi test chat qua app.' -ForegroundColor Yellow
}

# --- So voi cau hinh Claude Code (khong in key) ------------------------------
if ($CompareWithClaudeCode) {
    Write-Host ''
    Write-Host '--- So voi Claude Code ---' -ForegroundColor Cyan
    $found = $false
    foreach ($cc in @(
        (Join-Path $env:USERPROFILE '.claude\settings.json'),
        (Join-Path $env:USERPROFILE '.claude\settings.local.json'),
        (Join-Path $repo '.claude\settings.local.json'))) {
        if (-not (Test-Path $cc)) { continue }
        try { $j = Get-Content $cc -Raw -Encoding UTF8 | ConvertFrom-Json } catch { continue }
        if (-not $j.env) { continue }
        $ccBase = $j.env.ANTHROPIC_BASE_URL
        $ccKey  = $j.env.ANTHROPIC_AUTH_TOKEN
        if (-not $ccKey) { $ccKey = $j.env.ANTHROPIC_API_KEY }
        if (-not $ccBase -and -not $ccKey) { continue }
        $found = $true
        Write-Host ("File      : {0}" -f $cc)
        Write-Host ("Base URL  : {0}" -f $ccBase)
        if ($ccKey) {
            $same = (Get-Sha $ccKey) -eq (Get-Sha $key)
            Write-Host ("Key giong .env? {0}" -f $same) -ForegroundColor $(if ($same) { 'Green' } else { 'Yellow' })
            if (-not $same) {
                Write-Host '  -> Claude Code dang dung MOT KEY KHAC voi .env. Neu Claude Code chay duoc,' -ForegroundColor Yellow
                Write-Host '     key trong .env co the da bi thu hoi / tao lai. Copy dung key vao .env.' -ForegroundColor Yellow
            }
        }
        if ($ccBase -match 'minimaxi\.com') {
            Write-Host '  -> Tai khoan thuoc vung CHINA. Dat MINIMAX_BASE_URL=https://api.minimaxi.com/v1' -ForegroundColor Yellow
        } elseif ($ccBase -match 'minimax\.io') {
            Write-Host '  -> Tai khoan thuoc vung GLOBAL. MINIMAX_BASE_URL=https://api.minimax.io/v1 la dung.' -ForegroundColor Green
        }
    }
    if (-not $found) {
        Write-Host 'Khong tim thay ANTHROPIC_BASE_URL / ANTHROPIC_AUTH_TOKEN trong settings cua Claude Code.' -ForegroundColor DarkGray
        Write-Host '(Co the ban dat chung bang bien moi truong he thong thay vi settings.json.)' -ForegroundColor DarkGray
    }
}

# --- Thu ca hai vung ---------------------------------------------------------
if ($AllRegions) {
    Write-Host ''
    Write-Host '--- Thu ca hai vung ---' -ForegroundColor Cyan
    $winner = $null
    foreach ($name in $Regions.Keys) {
        $r = Invoke-MiniMax $Regions[$name] $key $Model
        $color = if ($r.Status -eq 200) { 'Green' } else { 'DarkGray' }
        Write-Host ("  {0,-32} {1}  HTTP {2}" -f $name, $Regions[$name], $r.Status) -ForegroundColor $color
        if ($r.Status -eq 200 -and -not $winner) { $winner = $Regions[$name] }
    }
    Write-Host ''
    if ($winner) {
        Write-Host ("KET LUAN: key hop le voi {0}" -f $winner) -ForegroundColor Green
        Write-Host ("  Dat trong {0}:  MINIMAX_BASE_URL={1}" -f $EnvFile, $winner) -ForegroundColor Green
        exit 0
    }
    Write-Host 'KET LUAN: key KHONG hop le o ca hai vung -> key da bi thu hoi, het han, hoac copy sai.' -ForegroundColor Red
    Write-Host '  Tao key moi trong console MiniMax roi dan vao .env.' -ForegroundColor Red
    exit 1
}

# --- Kiem tra mot URL --------------------------------------------------------
$r = Invoke-MiniMax $base $key $Model
Write-Host ("URL      : {0}" -f $r.Url)
Write-Host ''
Write-Host ("HTTP {0}" -f $r.Status)

if ($r.Status -eq 200) {
    try { $json = $r.Body | ConvertFrom-Json } catch {
        Write-Host 'HTTP 200 nhung body khong phai JSON:' -ForegroundColor Yellow
        Write-Host $r.Body
        exit 1
    }
    if (-not $json.choices -or $json.choices.Count -eq 0) {
        Write-Host 'HTTP 200 nhung KHONG co choices - MiniMax bao loi trong body:' -ForegroundColor Red
        if ($json.base_resp) {
            Write-Host ("  base_resp.status_code = {0}" -f $json.base_resp.status_code) -ForegroundColor Red
            Write-Host ("  base_resp.status_msg  = {0}" -f $json.base_resp.status_msg) -ForegroundColor Red
        } else { Write-Host $r.Body -ForegroundColor DarkGray }
        exit 1
    }
    $content = $json.choices[0].message.content
    if ($content -match '<think>') {
        Write-Host 'CANH BAO: content van chua <think>...</think> - reasoning_split khong co tac dung.' -ForegroundColor Yellow
        Write-Host '  StripThinking() trong MiniMaxChatProvider se loc phan nay.' -ForegroundColor Yellow
    }
    $clean = ($content -replace '(?s)<think>.*?</think>', '').Trim()
    Write-Host ''
    Write-Host 'Tra loi:' -ForegroundColor Green
    Write-Host ("  {0}" -f $clean)
    Write-Host ''
    Write-Host ("Tokens: prompt={0} completion={1}" -f $json.usage.prompt_tokens, $json.usage.completion_tokens)
    Write-Host ''
    Write-Host 'PASS - key, URL va model deu dung. Co the chay app.' -ForegroundColor Green
    exit 0
}

$short = $r.Body
if ($short.Length -gt 400) { $short = $short.Substring(0, 400) + '...' }
Write-Host $short -ForegroundColor DarkGray
Write-Host ''

switch ($r.Status) {
    0   { Write-Host 'Khong ket noi duoc (mang / DNS / proxy / timeout).' -ForegroundColor Red }
    401 {
        if ($FakeKey) { Write-Host 'Dung nhu mong doi: key gia -> 401.' -ForegroundColor Green; exit 0 }
        Write-Host 'Key bi tu choi. Hai nguyen nhan thuong gap:' -ForegroundColor Red
        Write-Host '  1. Sai VUNG: key mua o platform.minimaxi.com (China) phai goi api.minimaxi.com.' -ForegroundColor Red
        Write-Host '  2. Key da bi thu hoi / tao lai / copy sai.' -ForegroundColor Red
        Write-Host ''
        Write-Host 'Chan doan tu dong:' -ForegroundColor Cyan
        Write-Host '  .\scripts\test-minimax.ps1 -AllRegions -CompareWithClaudeCode' -ForegroundColor Cyan
    }
    403 { Write-Host 'Key khong co quyen voi endpoint/model nay.' -ForegroundColor Red }
    404 { Write-Host 'Sai base URL hoac duong dan. Base URL phai ket thuc bang /v1.' -ForegroundColor Red }
    400 { Write-Host 'Request sai - thuong la sai ten model. Thu: -Model MiniMax-M2' -ForegroundColor Red }
    429 { Write-Host 'Het quota hoac bi gioi han toc do.' -ForegroundColor Red }
    default { Write-Host ("Loi khac ({0}). Xem body o tren." -f $r.Status) -ForegroundColor Red }
}
Write-Host 'DUNG LAI: loi nam o tai khoan / URL / model, khong phai o code. Dung chay app.' -ForegroundColor Red
exit 1

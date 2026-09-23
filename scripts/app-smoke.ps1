#Requires -Version 5.1
<#
.SYNOPSIS
    ViTale - smoke test runtime cho chat (TASK-00 buoc 6.3 + 6.4).
.DESCRIPTION
    Khoi dong API (dotnet run, profile http, cong 5000), cho /health,
    in dong log "MiniMax provider ... ready", dang nhap tai khoan dev seed,
    goi POST /api/v1/chat/message, roi TAT app (ke ca process con).

    Khong in toan bo log app - chi cac dong lien quan provider/chat/loi.
    Log day du: docs\fix-plan\_runner\app-smoke-out.log (bi .gitignore).

    Yeu cau: container Postgres dang chay, cong 5000 dang trong.
#>
param([int]$StartupTimeoutSec = 150)

$ErrorActionPreference = 'Continue'
$repo    = Split-Path -Parent $PSScriptRoot
$backend = Join-Path $repo 'backend'
$outDir  = Join-Path $repo 'docs\fix-plan\_runner'
$outLog  = Join-Path $outDir 'app-smoke-out.log'
$errLog  = Join-Path $outDir 'app-smoke-err.log'
$base    = 'http://localhost:5000'
$api     = "$base/api/v1"
$fail    = $false

if (Get-NetTCPConnection -LocalPort 5000 -State Listen -ErrorAction SilentlyContinue) {
    Write-Host 'DUNG: cong 5000 dang co process khac nghe (app dang chay?). Tat no roi chay lai.' -ForegroundColor Red
    exit 2
}

$env:DOTNET_CLI_UI_LANGUAGE = 'en'
$p = Start-Process -FilePath 'dotnet' -ArgumentList @('run', '--project', 'WebApi', '--launch-profile', 'http') `
        -WorkingDirectory $backend -RedirectStandardOutput $outLog -RedirectStandardError $errLog `
        -NoNewWindow -PassThru
Write-Host ("App PID {0} - cho /health toi da {1}s" -f $p.Id, $StartupTimeoutSec)

function Show-Relevant {
    $pat = 'MiniMax|Groq|provider|Chat|AiService|fail|error|exception|No chat providers'
    foreach ($f in @($outLog, $errLog)) {
        if (Test-Path $f) {
            Get-Content $f -ErrorAction SilentlyContinue | Select-String -Pattern $pat |
                Select-Object -Last 40 | ForEach-Object { Write-Host ("  | {0}" -f $_.Line) }
        }
    }
}

try {
    $up = $false
    $sw = [Diagnostics.Stopwatch]::StartNew()
    while ($sw.Elapsed.TotalSeconds -lt $StartupTimeoutSec) {
        if ($p.HasExited) { break }
        try {
            $h = Invoke-WebRequest -Uri "$base/health" -UseBasicParsing -TimeoutSec 3
            if ($h.StatusCode -eq 200) { $up = $true; break }
        } catch { }
        Start-Sleep -Seconds 2
    }
    if (-not $up) {
        Write-Host ("6.3 FAIL: app khong len (exited={0})" -f $p.HasExited) -ForegroundColor Red
        Show-Relevant
        $fail = $true
        throw 'SMOKE_ABORT'
    }
    Write-Host ("App len sau {0}s" -f [int]$sw.Elapsed.TotalSeconds) -ForegroundColor Green

    Write-Host '--- 6.3 dong log provider ---' -ForegroundColor Cyan
    $ready = Select-String -Path $outLog -Pattern "MiniMax provider '.*' ready" -ErrorAction SilentlyContinue | Select-Object -Last 1
    if ($ready) {
        Write-Host ("  {0}" -f $ready.Line)
        if ($ready.Line -match 'minimax\.chat') { Write-Host '6.3 FAIL: van dung host cu api.minimax.chat' -ForegroundColor Red; $fail = $true }
        else { Write-Host '6.3 PASS' -ForegroundColor Green }
    } else {
        Write-Host '6.3 FAIL: khong thay dong "MiniMax provider ... ready" (MINIMAX_API_KEY chua duoc nap?)' -ForegroundColor Red
        $fail = $true
    }
    $groq = Select-String -Path $outLog -Pattern "Groq" -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($groq) { Write-Host '  CANH BAO: log co nhac Groq - neu GROQ_API_KEYS con bat thi Groq duoc thu truoc (F-007)' -ForegroundColor Yellow }

    Write-Host '--- 6.4 login + chat ---' -ForegroundColor Cyan
    $s = $null
    $loginBody = '{"email":"dev@vitale.vn","password":"DevPass123!"}'
    try {
        $l = Invoke-WebRequest -Uri "$api/auth/login" -Method Post -ContentType 'application/json' `
                -Body $loginBody -SessionVariable s -UseBasicParsing -TimeoutSec 20
        Write-Host ("  login: {0}" -f $l.StatusCode)
    } catch {
        $code = 0; if ($_.Exception.Response) { $code = [int]$_.Exception.Response.StatusCode }
        Write-Host ("6.4 FAIL: login tra {0}" -f $code) -ForegroundColor Red
        $fail = $true
        throw 'SMOKE_ABORT'
    }

    $chatBody = [Text.Encoding]::UTF8.GetBytes('{"message":"Ho Guom o dau?","languageCode":"vi-VN"}')
    $status = 0; $text = ''
    try {
        $c = Invoke-WebRequest -Uri "$api/chat/message" -Method Post -ContentType 'application/json; charset=utf-8' `
                -Body $chatBody -WebSession $s -UseBasicParsing -TimeoutSec 90
        $status = [int]$c.StatusCode
        $text = [Text.Encoding]::UTF8.GetString($c.RawContentStream.ToArray())
    } catch {
        if ($_.Exception.Response) {
            $status = [int]$_.Exception.Response.StatusCode
            try {
                $rd = New-Object IO.StreamReader($_.Exception.Response.GetResponseStream(), [Text.Encoding]::UTF8)
                $text = $rd.ReadToEnd()
            } catch { }
        } else { $text = $_.Exception.Message }
    }
    if ($text.Length -gt 500) { $text = $text.Substring(0, 500) + '...' }
    Write-Host ("  chat: HTTP {0}" -f $status)
    Write-Host ("  body: {0}" -f $text)
    if ($status -eq 200 -and $text -notmatch '<think>') { Write-Host '6.4 PASS' -ForegroundColor Green }
    else { Write-Host '6.4 FAIL' -ForegroundColor Red; $fail = $true; Show-Relevant }
}
catch {
    if ("$_" -ne 'SMOKE_ABORT') { Write-Host ("LOI: {0}" -f $_) -ForegroundColor Red; $fail = $true }
}
finally {
    if (-not $p.HasExited) {
        & taskkill.exe /PID $p.Id /T /F | Out-Null
        Write-Host ("Da tat app (PID {0} va process con)" -f $p.Id)
    }
}

if ($fail) { exit 1 } else { exit 0 }

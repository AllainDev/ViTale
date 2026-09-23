#Requires -Version 5.1
<#
.SYNOPSIS
    ViTale - chay API tu source hien tai va goi mot bo probe HTTP, roi tat app.
.DESCRIPTION
    .\scripts\app-smoke.ps1 -Set task02      # TASK-02 6.3: exception -> dung HTTP status
    .\scripts\app-smoke.ps1 -Set chat        # TASK-00 6.3/6.4: provider log + login + chat

    - Chay tu backend\WebApi (DotNetEnv doc backend\WebApi\.env), --no-launch-profile,
      cong rieng (mac dinh 5099) de KHONG dung cong 5000 cua container vitale_api.
    - Khong in toan bo log app; log day du o docs\fix-plan\_runner\app-smoke-*.log (gitignore).
    - Luu y: app chay migration luc khoi dong vao DB dev (localhost:5432).
#>
param(
    [ValidateSet('chat', 'task02')]
    [string]$Set = 'chat',
    [int]$Port = 5099,
    [int]$StartupTimeoutSec = 150
)

$ErrorActionPreference = 'Continue'
$repo    = Split-Path -Parent $PSScriptRoot
$webApi  = Join-Path $repo 'backend\WebApi'
$outDir  = Join-Path $repo 'docs\fix-plan\_runner'
$outLog  = Join-Path $outDir 'app-smoke-out.log'
$errLog  = Join-Path $outDir 'app-smoke-err.log'
$base    = "http://localhost:$Port"
$api     = "$base/api/v1"
$script:fail = $false

if (Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue) {
    Write-Host "DUNG: cong $Port dang co process khac nghe." -ForegroundColor Red
    exit 2
}

$env:DOTNET_CLI_UI_LANGUAGE = 'en'
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ASPNETCORE_URLS        = $base
$p = Start-Process -FilePath 'dotnet' -ArgumentList @('run', '--no-launch-profile') `
        -WorkingDirectory $webApi -RedirectStandardOutput $outLog -RedirectStandardError $errLog `
        -NoNewWindow -PassThru
Write-Host ("App PID {0} tren {1} - cho /health toi da {2}s" -f $p.Id, $base, $StartupTimeoutSec)

function Show-Relevant {
    $pat = 'MiniMax|Groq|provider|fail|error|exception|No chat providers|Now listening'
    foreach ($f in @($outLog, $errLog)) {
        if (Test-Path $f) {
            Get-Content $f -ErrorAction SilentlyContinue | Select-String -Pattern $pat |
                Select-Object -Last 30 | ForEach-Object { Write-Host ("  | {0}" -f $_.Line) }
        }
    }
}

function Invoke-Http {
    param([string]$Method, [string]$Url, [string]$Body, $Session)
    $r = @{ Status = 0; Body = '' }
    $prm = @{ Uri = $Url; Method = $Method; UseBasicParsing = $true; TimeoutSec = 90 }
    if ($null -ne $Body) {
        $prm.ContentType = 'application/json; charset=utf-8'
        $prm.Body = [Text.Encoding]::UTF8.GetBytes($Body)
    }
    if ($Session) { $prm.WebSession = $Session }
    try {
        $resp = Invoke-WebRequest @prm
        $r.Status = [int]$resp.StatusCode
        $r.Body = [Text.Encoding]::UTF8.GetString($resp.RawContentStream.ToArray())
    } catch {
        if ($_.Exception.Response) {
            $r.Status = [int]$_.Exception.Response.StatusCode
            try {
                $rd = New-Object IO.StreamReader($_.Exception.Response.GetResponseStream(), [Text.Encoding]::UTF8)
                $r.Body = $rd.ReadToEnd()
            } catch { }
        } else { $r.Body = $_.Exception.Message }
    }
    return $r
}

function Probe {
    param([string]$Name, [string]$Method, [string]$Path, [string]$Body, [int]$Expect, [string]$Contains, $Session)
    $r = Invoke-Http $Method "$api/$Path" $Body $Session
    $short = $r.Body; if ($short.Length -gt 300) { $short = $short.Substring(0, 300) + '...' }
    $ok = ($r.Status -eq $Expect) -and (-not $Contains -or $r.Body -match [regex]::Escape($Contains))
    $color = 'Green'; $tag = 'PASS'
    if (-not $ok) { $color = 'Red'; $tag = 'FAIL'; $script:fail = $true }
    Write-Host ("[{0}] {1}: {2} /{3} -> HTTP {4} (mong doi {5}{6})" -f $tag, $Name, $Method, $Path, $r.Status, $Expect, $(if ($Contains) { " + '$Contains'" } else { '' })) -ForegroundColor $color
    Write-Host ("       body: {0}" -f $short)
    return $r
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
        Write-Host ("FAIL: app khong len (exited={0})" -f $p.HasExited) -ForegroundColor Red
        Show-Relevant
        $script:fail = $true
        throw 'SMOKE_ABORT'
    }
    Write-Host ("App len sau {0}s" -f [int]$sw.Elapsed.TotalSeconds) -ForegroundColor Green

    switch ($Set) {
        'task02' {
            Probe '6.3 ValidationException -> 400' 'POST' 'chat/message' '{"message":""}' 400 '"errorCode":"VALIDATION_ERROR"' | Out-Null
            Probe '6.3 UnauthorizedException -> 401' 'POST' 'auth/refresh' $null 401 '"errorCode":"UNAUTHORIZED"' | Out-Null
        }
        'chat' {
            $ready = Select-String -Path $outLog -Pattern "MiniMax provider '.*' ready" -ErrorAction SilentlyContinue | Select-Object -Last 1
            if ($ready -and $ready.Line -notmatch 'minimax\.chat') { Write-Host ("[PASS] 6.3 {0}" -f $ready.Line) -ForegroundColor Green }
            else { Write-Host '[FAIL] 6.3 khong thay dong "MiniMax provider ... ready" dung host' -ForegroundColor Red; $script:fail = $true }
            $s = New-Object Microsoft.PowerShell.Commands.WebRequestSession
            Probe 'login dev' 'POST' 'auth/login' '{"email":"dev@vitale.vn","password":"DevPass123!"}' 200 '' $s | Out-Null
            $c = Probe '6.4 chat' 'POST' 'chat/message' '{"message":"Ho Guom o dau?","languageCode":"vi-VN"}' 200 '' $s
            if ($c.Body -match '<think>') { Write-Host '[FAIL] 6.4 cau tra loi con <think>' -ForegroundColor Red; $script:fail = $true }
        }
    }
    if ($script:fail) { Show-Relevant }
}
catch {
    if ("$_" -ne 'SMOKE_ABORT') { Write-Host ("LOI: {0}" -f $_) -ForegroundColor Red; $script:fail = $true }
}
finally {
    if (-not $p.HasExited) {
        & taskkill.exe /PID $p.Id /T /F | Out-Null
        Write-Host ("Da tat app (PID {0} va process con)" -f $p.Id)
    }
}

if ($script:fail) { exit 1 } else { exit 0 }

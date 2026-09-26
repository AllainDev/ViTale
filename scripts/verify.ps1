#Requires -Version 5.1
<#
.SYNOPSIS
    ViTale - cong kiem chung sau moi TASK.
.DESCRIPTION
    Quy tac (R6): so loi build phai = 0, so test FAIL chi duoc GIAM so voi moc.

    .\scripts\verify.ps1              # chay day du (backend + frontend)
    .\scripts\verify.ps1 -Baseline    # ghi moc (chay MOT lan truoc TASK dau tien)
    .\scripts\verify.ps1 -Backend     # chi backend
    .\scripts\verify.ps1 -Frontend    # chi frontend

    Ban sua F-006: output duoc giu trong bo nho (khong doc lai tu file),
    log ghi UTF-8 khong BOM, dotnet bi ep in tieng Anh va tat terminal logger,
    nen regex khop on dinh tren ca Windows PowerShell 5.1 lan PowerShell 7.
#>

param(
    [switch]$Baseline,
    [switch]$Backend,
    [switch]$Frontend
)

$ErrorActionPreference = 'Continue'
$repo      = Split-Path -Parent $PSScriptRoot
$planDir   = Join-Path $repo 'docs\fix-plan'
$stateFile = Join-Path $planDir '_baseline.json'

if (-not $Backend -and -not $Frontend) { $Backend = $true; $Frontend = $true }
if (-not (Test-Path $planDir)) { New-Item -ItemType Directory -Path $planDir | Out-Null }

# Output on dinh, khong phu thuoc locale / console encoding
$env:DOTNET_CLI_UI_LANGUAGE = 'en'
$env:DOTNET_NOLOGO          = '1'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:CI                     = 'true'
try { [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false) } catch { }

$Utf8NoBom  = New-Object System.Text.UTF8Encoding($false)
$results    = @{}
$script:Regressed = $false

function Section([string]$t) {
    Write-Host ''
    Write-Host ("--- {0} " -f $t).PadRight(64, '-') -ForegroundColor Cyan
}

function Invoke-Logged {
    param([string]$WorkDir, [string]$Exe, [string[]]$ArgList, [string]$LogName)
    $log = Join-Path $planDir $LogName
    Push-Location $WorkDir
    try {
        Write-Host ("> {0} {1}" -f $Exe, ($ArgList -join ' ')) -ForegroundColor DarkGray
        # Giu output trong bo nho - KHONG ghi ra file roi doc lai (nguyen nhan F-006)
        $text = (& $Exe @ArgList 2>&1 | ForEach-Object { "$_" }) -join "`n"
        $code = $LASTEXITCODE
    } finally { Pop-Location }
    [System.IO.File]::WriteAllText($log, $text, $Utf8NoBom)
    return @{ Log = $log; Exit = $code; Text = $text }
}

function Sum-Matches([string]$Text, [string]$Pattern) {
    if (-not $Text) { return 0 }
    $sum = 0
    foreach ($m in [regex]::Matches($Text, $Pattern)) { $sum += [int]$m.Groups[1].Value }
    return $sum
}

# == BACKEND =============================================================
if ($Backend) {
    $backendDir = Join-Path $repo 'backend'

    Section 'dotnet build'
    $b = Invoke-Logged $backendDir 'dotnet' @('build', 'backend.slnx', '-tl:off', '-clp:Summary') '_verify-build.txt'
    $buildErrors = Sum-Matches $b.Text '(?m)^\s*(\d+)\s+Error\(s\)'
    if ($b.Exit -ne 0 -and $buildErrors -eq 0) { $buildErrors = 1 }   # exit code la su that
    $results['build_errors'] = $buildErrors
    if ($b.Exit -eq 0) {
        $warn = Sum-Matches $b.Text '(?m)^\s*(\d+)\s+Warning\(s\)'
        Write-Host ("  build: OK (0 error, {0} warning)" -f $warn) -ForegroundColor Green
    } else {
        Write-Host ("  build: FAIL (exit {0}) -> {1}" -f $b.Exit, $b.Log) -ForegroundColor Red
        $script:Regressed = $true
    }

    Section 'dotnet test'
    if ($b.Exit -ne 0) {
        Write-Host '  BO QUA test vi build fail.' -ForegroundColor Yellow
    } else {
        $t = Invoke-Logged $backendDir 'dotnet' @('test', 'backend.slnx', '--no-build', '-tl:off') '_verify-test.txt'
        # VSTest in 1 dong tong ket cho moi project test:
        #   "Failed!  - Failed:     2, Passed:    33, Skipped:     0, Total:    35"
        $failed = Sum-Matches $t.Text 'Failed:\s+(\d+),'
        $passed = Sum-Matches $t.Text 'Passed:\s+(\d+),'
        $totals = [regex]::Matches($t.Text, 'Total:\s+\d+').Count

        if ($totals -eq 0) {
            # Khong doc duoc dong tong ket -> KHONG duoc coi la pass
            Write-Host ("  test: KHONG DOC DUOC ket qua (exit {0}) -> xem {1}" -f $t.Exit, $t.Log) -ForegroundColor Red
            $failed = [int]::MaxValue
            $script:Regressed = $true
        } elseif ($t.Exit -ne 0 -and $failed -eq 0) {
            Write-Host ("  test: exit {0} nhung khong thay test fail - co the loi dung test host -> {1}" -f $t.Exit, $t.Log) -ForegroundColor Red
            $script:Regressed = $true
        } else {
            $color = if ($failed -eq 0) { 'Green' } else { 'Yellow' }
            Write-Host ("  test: {0} passed, {1} failed ({2} project) -> {3}" -f $passed, $failed, $totals, $t.Log) -ForegroundColor $color
        }
        $results['test_failed'] = $failed
        $results['test_passed'] = $passed
    }
}

# == FRONTEND ============================================================
if ($Frontend) {
    $frontDir = Join-Path $repo 'frontend'

    if (-not (Test-Path (Join-Path $frontDir 'node_modules'))) {
        Write-Host ''
        Write-Host '  BO QUA frontend: chua co node_modules (chay: cd frontend; npm install)' -ForegroundColor Yellow
    } else {
        Section 'tsc --noEmit'
        # Goi thang npx.cmd / npm.cmd: npx.ps1 / npm.ps1 doc lai $MyInvocation.Line
        # nen khi goi qua bien ($Exe) chung nhan nham tham so "Exe" (F-010)
        $ts = Invoke-Logged $frontDir 'npx.cmd' @('tsc', '--noEmit') '_verify-tsc.txt'
        $tsErrors = [regex]::Matches($ts.Text, 'error TS\d+').Count
        if ($ts.Exit -ne 0 -and $tsErrors -eq 0) {
            # Exit khac 0 ma khong thay loi TS -> tsc khong chay duoc, KHONG duoc coi la 0 loi
            Write-Host ("  tsc: KHONG DOC DUOC ket qua (exit {0}) -> {1}" -f $ts.Exit, $ts.Log) -ForegroundColor Red
            $tsErrors = [int]::MaxValue
            $script:Regressed = $true
        } else {
            $color = if ($tsErrors -eq 0) { 'Green' } else { 'Yellow' }
            Write-Host ("  tsc: {0} error -> {1}" -f $tsErrors, $ts.Log) -ForegroundColor $color
        }
        $results['tsc_errors'] = $tsErrors

        Section 'jest'
        $j = Invoke-Logged $frontDir 'npm.cmd' @('test', '--', '--ci') '_verify-jest.txt'
        # Jest: "Tests:       2 failed, 40 passed, 42 total"
        $line = [regex]::Match($j.Text, '(?m)^Tests:.*$').Value
        if (-not $line) {
            Write-Host ("  jest: KHONG DOC DUOC ket qua (exit {0}) -> {1}" -f $j.Exit, $j.Log) -ForegroundColor Red
            $results['jest_failed'] = [int]::MaxValue
            $script:Regressed = $true
        } else {
            $jFailed = Sum-Matches $line '(\d+) failed'
            # F-018: suite "failed to run" khong hien trong dong Tests: -> cong them tu dong Test Suites:
            $sLine = [regex]::Match($j.Text, '(?m)^Test Suites:.*$').Value
            $sFailed = Sum-Matches $sLine '(\d+) failed'
            if ($sFailed -gt 0) { Write-Host ("  jest: {0} suite khong chay duoc" -f $sFailed) -ForegroundColor Red }
            $jFailed += $sFailed
            $jPassed = Sum-Matches $line '(\d+) passed'
            $results['jest_failed'] = $jFailed
            $results['jest_passed'] = $jPassed
            $color = if ($jFailed -eq 0) { 'Green' } else { 'Yellow' }
            Write-Host ("  jest: {0} passed, {1} failed -> {2}" -f $jPassed, $jFailed, $j.Log) -ForegroundColor $color
        }
    }
}

# == BASELINE / SO SANH ==================================================
Write-Host ''
if ($Baseline) {
    if ($script:Regressed) {
        Write-Host 'KHONG ghi moc: co buoc khong doc duoc ket qua hoac build fail. Sua truoc roi chay lai.' -ForegroundColor Red
        exit 1
    }
    $json = $results | ConvertTo-Json
    [System.IO.File]::WriteAllText($stateFile, $json, $Utf8NoBom)
    Write-Host ("Da ghi moc baseline -> {0}" -f $stateFile) -ForegroundColor Cyan
    $results.GetEnumerator() | Sort-Object Name | ForEach-Object {
        Write-Host ("  {0,-14} = {1}" -f $_.Name, $_.Value)
    }
    Write-Host ''
    Write-Host 'Chep cac so nay vao phan "Moc hien trang" trong docs/fix-plan/PROGRESS.md' -ForegroundColor DarkGray
    exit 0
}

if (-not (Test-Path $stateFile)) {
    Write-Host 'Chua co moc baseline. Chay mot lan:  .\scripts\verify.ps1 -Baseline' -ForegroundColor Yellow
    if ($script:Regressed) { exit 1 } else { exit 0 }
}

$base = Get-Content $stateFile -Raw -Encoding UTF8 | ConvertFrom-Json
Write-Host '--- So voi baseline ---' -ForegroundColor Cyan

$checks = @(
    @{ Key = 'build_errors'; Label = 'Loi build';          Max = 0     },
    @{ Key = 'test_failed';  Label = 'Test backend fail';  Max = $null },
    @{ Key = 'tsc_errors';   Label = 'Loi tsc';            Max = $null },
    @{ Key = 'jest_failed';  Label = 'Test frontend fail'; Max = $null }
)

foreach ($c in $checks) {
    if (-not $results.ContainsKey($c.Key)) { continue }
    $now = [long]$results[$c.Key]
    $was = $null
    if ($base.PSObject.Properties.Name -contains $c.Key) { $was = [long]$base.($c.Key) }

    if ($null -ne $c.Max -and $now -gt $c.Max) {
        Write-Host ("  {0,-20} {1}  (phai = {2})" -f $c.Label, $now, $c.Max) -ForegroundColor Red
        $script:Regressed = $true
    } elseif ($null -eq $was) {
        Write-Host ("  {0,-20} {1}  (khong co trong baseline)" -f $c.Label, $now) -ForegroundColor DarkGray
    } elseif ($now -gt $was) {
        Write-Host ("  {0,-20} {1}  TANG tu {2}  <-- HOI QUY" -f $c.Label, $now, $was) -ForegroundColor Red
        $script:Regressed = $true
    } elseif ($now -lt $was) {
        Write-Host ("  {0,-20} {1}  giam tu {2}" -f $c.Label, $now, $was) -ForegroundColor Green
    } else {
        Write-Host ("  {0,-20} {1}  khong doi" -f $c.Label, $now) -ForegroundColor Gray
    }
}

Write-Host ''
if ($script:Regressed) {
    Write-Host 'KET QUA: HOI QUY hoac KHONG DOC DUOC ket qua - sua truoc khi commit.' -ForegroundColor Red
    exit 1
}
Write-Host 'KET QUA: dat cong kiem chung nen. Van phai chay muc "6. Kiem chung" rieng cua TASK.' -ForegroundColor Green
exit 0

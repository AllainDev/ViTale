#Requires -Version 5.1
<#
.SYNOPSIS
    ViTale - runner cho AI agent: chi chay lenh trong DANH SACH TRANG.
.DESCRIPTION
    Chay MOT lan trong PowerShell o thu muc goc repo va de do:
        powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\agent-runner.ps1
    Dung bang Ctrl+C.

    Agent tha file  docs\fix-plan\_runner\req-<id>.txt  (1 dong: <action> [tham so]).
    Runner chay lenh, ghi ket qua vao  res-<id>.log  (dong cuoi: EXIT=<ma>),
    roi doi ten request thanh  done-<id>.txt.

    Khong co Invoke-Expression; moi tham so duoc kiem bang regex.
    Lenh khong nam trong danh sach -> REJECTED, khong chay gi ca.

    Action hop le:
      verify [-Baseline] [-Backend] [-Frontend]
      check-env
      test-minimax [-AllRegions] [-FakeKey]   goi thang MiniMax API, khong in key
      app-smoke [set]              chay API (cong 5099), goi bo probe <set> (chat|task02...), tat app
      build                        dotnet build backend.slnx
      restore                      dotnet restore backend.slnx
      test <proj.csproj|backend.slnx> [filter]
      ef-add <MigrationName>       dotnet ef migrations add
      ef-list                      dotnet ef migrations list
      ef-pending                   dotnet ef migrations has-pending-model-changes
      ef-update                    dotnet ef database update (DB dev local)
      ef-remove                    dotnet ef migrations remove (migration CHUA apply)
      db-describe <table>          psql \\d <table> trong container vitale_db (chi doc)
      add-package <proj.csproj> <Package> <Version>
      tsc | npm-test | npm-build | npm-lint | playwright
      docker-ps
      docker-psa                   docker ps -a (ten, image, trang thai) - soat container sot lai
      db-stop | db-start           docker compose stop/start db (KHONG down, KHONG xoa volume)
#>

$ErrorActionPreference = 'Continue'
$repo    = Split-Path -Parent $PSScriptRoot
$backend = Join-Path $repo 'backend'
$front   = Join-Path $repo 'frontend'
$queue   = Join-Path $repo 'docs\fix-plan\_runner'
if (-not (Test-Path $queue)) { New-Item -ItemType Directory -Path $queue | Out-Null }

$env:DOTNET_CLI_UI_LANGUAGE      = 'en'
$env:DOTNET_NOLOGO               = '1'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:CI                          = 'true'
try { [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false) } catch { }
$Utf8NoBom = New-Object System.Text.UTF8Encoding($false)

$reProj    = '^[A-Za-z0-9_.\-]+(/[A-Za-z0-9_.\-]+)?\.csproj$|^backend\.slnx$'
$reName    = '^[A-Z][A-Za-z0-9]{1,79}$'
$rePkg     = '^[A-Za-z][A-Za-z0-9.\-]{1,99}$'
$reVer     = '^\d+\.\d+\.\d+(-[A-Za-z0-9.\-]+)?$'
$reFilter  = '^[A-Za-z0-9_.=~!&|()\-]{1,200}$'
$psExe     = Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'

function Get-Plan([string[]]$t) {
    $a = $t[0]; $r = @()
    if ($t.Count -gt 1) { $r = $t[1..($t.Count - 1)] }
    switch ($a) {
        'verify' {
            foreach ($x in $r) { if ($x -notin @('-Baseline', '-Backend', '-Frontend')) { return $null } }
            return @{ Dir = $repo; Exe = $psExe; Args = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', (Join-Path $repo 'scripts\verify.ps1')) + $r }
        }
        'check-env' {
            if ($r.Count) { return $null }
            return @{ Dir = $repo; Exe = $psExe; Args = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', (Join-Path $repo 'scripts\check-env.ps1')) }
        }
        'test-minimax' {
            foreach ($x in $r) { if ($x -notin @('-AllRegions', '-FakeKey')) { return $null } }
            return @{ Dir = $repo; Exe = $psExe; Args = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', (Join-Path $repo 'scripts\test-minimax.ps1')) + $r }
        }
        'app-smoke' {
            if ($r.Count -gt 1 -or ($r.Count -eq 1 -and $r[0] -notmatch '^[a-z0-9]{2,20}$')) { return $null }
            $extra = @(); if ($r.Count -eq 1) { $extra = @('-Set', $r[0]) }
            return @{ Dir = $repo; Exe = $psExe; Args = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', (Join-Path $repo 'scripts\app-smoke.ps1')) + $extra }
        }
        'build'   { if ($r.Count) { return $null }; return @{ Dir = $backend; Exe = 'dotnet'; Args = @('build', 'backend.slnx', '-tl:off', '-clp:Summary') } }
        'restore' { if ($r.Count) { return $null }; return @{ Dir = $backend; Exe = 'dotnet'; Args = @('restore', 'backend.slnx') } }
        'test' {
            if ($r.Count -lt 1 -or $r.Count -gt 2 -or $r[0] -notmatch $reProj) { return $null }
            $args2 = @('test', $r[0], '-tl:off')
            if ($r.Count -eq 2) { if ($r[1] -notmatch $reFilter) { return $null }; $args2 += @('--filter', $r[1]) }
            return @{ Dir = $backend; Exe = 'dotnet'; Args = $args2 }
        }
        'ef-add' {
            if ($r.Count -ne 1 -or $r[0] -cnotmatch $reName) { return $null }
            return @{ Dir = $backend; Exe = 'dotnet'; Args = @('ef', 'migrations', 'add', $r[0], '--project', 'Infrastructure', '--startup-project', 'WebApi') }
        }
        'ef-list'    { if ($r.Count) { return $null }; return @{ Dir = $backend; Exe = 'dotnet'; Args = @('ef', 'migrations', 'list', '--project', 'Infrastructure', '--startup-project', 'WebApi') } }
        'ef-pending' { if ($r.Count) { return $null }; return @{ Dir = $backend; Exe = 'dotnet'; Args = @('ef', 'migrations', 'has-pending-model-changes', '--project', 'Infrastructure', '--startup-project', 'WebApi') } }
        'ef-remove'  { if ($r.Count) { return $null }; return @{ Dir = $backend; Exe = 'dotnet'; Args = @('ef', 'migrations', 'remove', '--project', 'Infrastructure', '--startup-project', 'WebApi') } }
        'db-describe' {
            if ($r.Count -ne 1 -or $r[0] -cnotmatch '^[a-z_][a-z0-9_]{0,62}$') { return $null }
            return @{ Dir = $repo; Exe = 'docker'; Args = @('exec', 'vitale_db', 'psql', '-U', 'postgres', '-d', 'vitale_db', '-c', ('\d ' + $r[0])) }
        }
        'ef-update'  { if ($r.Count) { return $null }; return @{ Dir = $backend; Exe = 'dotnet'; Args = @('ef', 'database', 'update', '--project', 'Infrastructure', '--startup-project', 'WebApi') } }
        'add-package' {
            if ($r.Count -ne 3 -or $r[0] -notmatch $reProj -or $r[1] -notmatch $rePkg -or $r[2] -notmatch $reVer) { return $null }
            return @{ Dir = $backend; Exe = 'dotnet'; Args = @('add', $r[0], 'package', $r[1], '--version', $r[2]) }
        }
        'tsc'        { if ($r.Count) { return $null }; return @{ Dir = $front; Exe = 'npx.cmd'; Args = @('tsc', '--noEmit') } }
        'npm-test'   { if ($r.Count) { return $null }; return @{ Dir = $front; Exe = 'npm.cmd'; Args = @('test', '--', '--ci') } }
        'npm-build'  { if ($r.Count) { return $null }; return @{ Dir = $front; Exe = 'npm.cmd'; Args = @('run', 'build') } }
        'npm-lint'   { if ($r.Count) { return $null }; return @{ Dir = $front; Exe = 'npm.cmd'; Args = @('run', 'lint') } }
        'playwright' { if ($r.Count) { return $null }; return @{ Dir = $front; Exe = 'npx.cmd'; Args = @('playwright', 'test') } }
        'docker-ps'  { if ($r.Count) { return $null }; return @{ Dir = $repo; Exe = 'docker'; Args = @('compose', 'ps') } }
        'docker-psa' { if ($r.Count) { return $null }; return @{ Dir = $repo; Exe = 'docker'; Args = @('ps', '-a', '--format', '{{.Names}} | {{.Image}} | {{.Status}}') } }
        'db-stop'    { if ($r.Count) { return $null }; return @{ Dir = $repo; Exe = 'docker'; Args = @('compose', 'stop', 'db') } }
        'db-start'   { if ($r.Count) { return $null }; return @{ Dir = $repo; Exe = 'docker'; Args = @('compose', 'start', 'db') } }
    }
    return $null
}

Write-Host "agent-runner: dang cho yeu cau trong $queue  (Ctrl+C de dung)" -ForegroundColor Cyan

while ($true) {
    $reqs = Get-ChildItem -Path $queue -Filter 'req-*.txt' -File -ErrorAction SilentlyContinue | Sort-Object Name
    foreach ($req in $reqs) {
        $id   = $req.BaseName.Substring(4)
        $res  = Join-Path $queue ("res-$id.log")
        $line = ([System.IO.File]::ReadAllText($req.FullName)).Trim()
        $tok  = @($line -split '\s+' | Where-Object { $_ -ne '' })
        $plan = $null
        if ($tok.Count -gt 0) { $plan = Get-Plan $tok }

        $stamp = Get-Date -Format 'yyyy-MM-dd HH:mm:ss'
        if ($null -eq $plan) {
            Write-Host "[$stamp] REJECTED  $id : $line" -ForegroundColor Red
            [System.IO.File]::WriteAllText($res, "REJECTED: $line`nEXIT=REJECTED`n", $Utf8NoBom)
        } else {
            Write-Host "[$stamp] RUN  $id : $($plan.Exe) $($plan.Args -join ' ')" -ForegroundColor Yellow
            $sw = [System.Diagnostics.Stopwatch]::StartNew()
            Push-Location $plan.Dir
            try {
                $out  = & $plan.Exe @($plan.Args) 2>&1 | ForEach-Object { $s = "$_"; Write-Host $s; $s }
                $code = $LASTEXITCODE
            } catch {
                $out  = @("RUNNER ERROR: $($_.Exception.Message)")
                $code = -1
            } finally { Pop-Location }
            $sw.Stop()
            $text = "> $($plan.Exe) $($plan.Args -join ' ')`n" + (@($out) -join "`n") + "`nELAPSED=$([int]$sw.Elapsed.TotalSeconds)s`nEXIT=$code`n"
            [System.IO.File]::WriteAllText($res, $text, $Utf8NoBom)
            $color = 'Green'; if ($code -ne 0) { $color = 'Red' }
            Write-Host "[$(Get-Date -Format 'HH:mm:ss')] DONE $id  EXIT=$code" -ForegroundColor $color
        }
        Move-Item -LiteralPath $req.FullName -Destination (Join-Path $queue ("done-$id.txt")) -Force
    }
    Start-Sleep -Seconds 2
}

#Requires -Version 5.1
<#
.SYNOPSIS
    ViTale - chay API tu source hien tai va goi mot bo probe HTTP, roi tat app.
.DESCRIPTION
    .\scripts\app-smoke.ps1 -Set task02      # TASK-02 6.3: exception -> dung HTTP status
    .\scripts\app-smoke.ps1 -Set chat        # TASK-00 6.3/6.4: provider log + login + chat
    .\scripts\app-smoke.ps1 -Set task06      # TASK-06 6.2 (B1-B6) + 6.3: refresh rotation / reuse / logout

    - Chay tu backend\WebApi (DotNetEnv doc backend\WebApi\.env), --no-launch-profile,
      cong rieng (mac dinh 5099) de KHONG dung cong 5000 cua container vitale_api.
    - Khong in toan bo log app; log day du o docs\fix-plan\_runner\app-smoke-*.log (gitignore).
    - Luu y: app chay migration luc khoi dong vao DB dev (localhost:5432).
#>
param(
    [ValidateSet('chat', 'task02', 'task06', 'restorepw', 'webstack', 'task08', 'task08trusted', 'task09', 'task10', 'task11', 'apilogs', 'weblogs', 'snap12', 'task12', 'restartapi', 'task13', 'task14', 'task14old', 'dbstamps', 'migtest', 'task14b', 'task17db', 'task17clean', 'e2e', 'task21', 'task22', 'demo', 'f035', 'quota')]
    [string]$Set = 'chat',
    [int]$Port = 5099,
    [int]$StartupTimeoutSec = 150,
    [int]$KeepAliveMin = 20
)

$ErrorActionPreference = 'Continue'
$repo    = Split-Path -Parent $PSScriptRoot
$webApi  = Join-Path $repo 'backend\WebApi'
# task14old: chay CUNG kich ban tren ban code cu (git archive dc44652 -> _runner\old) de doi chieu
if ($Set -eq 'task14old') { $webApi = Join-Path $repo 'docs\fix-plan\_runner\old\backend\WebApi' }
$outDir  = Join-Path $repo 'docs\fix-plan\_runner'
$outLog  = Join-Path $outDir 'app-smoke-out.log'
$errLog  = Join-Path $outDir 'app-smoke-err.log'
$base    = "http://localhost:$Port"
$api     = "$base/api/v1"
$script:fail = $false
$psExe9 = Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'

if ($Set -eq 'weblogs') {
    Push-Location $repo
    ((& docker compose logs web --no-color --tail 60) 2>&1 | Out-String) -split "`n" | ForEach-Object { Write-Host $_ }
    Write-Host '--- env + config trong container ---'
    ((& docker exec vitale_web sh -c 'echo WATCHPACK_POLLING=$WATCHPACK_POLLING; grep -n pollInterval /app/next.config.ts; ls -la --time-style=+%T /app/src/app/page.tsx; date +%T') 2>&1 | Out-String) -split "`n" | ForEach-Object { Write-Host $_ }
    Pop-Location
    exit 0
}

# == TASK-12: chup response /api/v1/collections tu stack compose (cong 5000) ==
if ($Set -eq 'snap12') {
    $f = Join-Path $outDir ('collections-' + (Get-Date -Format 'HHmmss') + '.json')
    try {
        $r = Invoke-WebRequest -Uri 'http://localhost:5000/api/v1/collections' -UseBasicParsing -TimeoutSec 30
        [IO.File]::WriteAllBytes($f, $r.RawContentStream.ToArray())
        Write-Host ("HTTP {0} -> {1} ({2} bytes)" -f [int]$r.StatusCode, $f, $r.RawContentLength)
    } catch { Write-Host ("LOI: {0}" -f $_) }
    try { $x = Invoke-WebRequest -Uri 'http://localhost:5000/collections' -UseBasicParsing -TimeoutSec 15; Write-Host ("/collections -> {0}" -f [int]$x.StatusCode) }
    catch { $c = 0; if ($_.Exception.Response) { $c = [int]$_.Exception.Response.StatusCode }; Write-Host ("/collections -> {0}" -f $c) }
    exit 0
}

if ($Set -eq 'restartapi') {
    Push-Location $repo; ((& docker compose restart api) 2>&1 | Out-String) | Write-Host; Pop-Location
    $sw = [Diagnostics.Stopwatch]::StartNew(); $ok = $false
    while ($sw.Elapsed.TotalSeconds -lt 150) { try { if ((Invoke-WebRequest -Uri 'http://localhost:5000/health' -UseBasicParsing -TimeoutSec 3).StatusCode -eq 200) { $ok = $true; break } } catch { }; Start-Sleep -Seconds 3 }
    Write-Host ("api /health 200 = {0} sau {1}s" -f $ok, [int]$sw.Elapsed.TotalSeconds)
    if ($ok) { exit 0 } else { exit 1 }
}

# task17db: dem dong rac 'test_%' ma HanoiKnowledgeServiceTests de lai trong DB dev (chi doc)
# task17clean: xoa DUNG cac dong do (TASK-17 buoc 6.4), roi dem lai
if ($Set -eq 'task17db' -or $Set -eq 'task17clean') {
    $count = "SELECT 'test rows', count(*) FROM hanoi_knowledge WHERE category LIKE 'test\_%';"
    $sql = $count
    if ($Set -eq 'task17clean') { $sql = $count + " DELETE FROM hanoi_knowledge WHERE category LIKE 'test\_%'; " + $count }
    (($sql | & docker exec -i vitale_db psql -U postgres -d vitale_db -tA) 2>&1 | Out-String) | Write-Host
    exit 0
}

# task22: app phai TU CHOI khoi dong khi DOLL_TOKEN_HMAC_SECRET qua ngan / placeholder (fail-closed),
# va khoi dong duoc voi gia tri hop le. Bien moi truong cua tien trinh thang .env (NoClobber).
if ($Set -eq 'task22') {
    function Check22([string]$N, [bool]$Ok, [string]$D) { if ($Ok) { Write-Host "[PASS] $N" -ForegroundColor Green } else { Write-Host "[FAIL] $N" -ForegroundColor Red; $script:fail = $true }; Write-Host "       $D" }
    $cases = @(
        @{ Name = '6.3 qua ngan';    Val = 'too-short';                                                               Expect = 'at least 32' },
        @{ Name = '6.4 placeholder'; Val = 'CHANGE-ME-IN-PRODUCTION-this-must-be-at-least-32-bytes-long-random-string'; Expect = 'placeholder' },
        @{ Name = '6.5 hop le';      Val = 'env-var-wins-this-value-is-definitely-over-32-chars';                     Expect = $null }
    )
    $env:ASPNETCORE_ENVIRONMENT = 'Development'; $env:ASPNETCORE_URLS = $base; $env:RUN_MIGRATIONS_ON_STARTUP = $null
    foreach ($c in $cases) {
        $env:DOLL_TOKEN_HMAC_SECRET = $c.Val
        Remove-Item $outLog, $errLog -ErrorAction SilentlyContinue
        $pp = Start-Process -FilePath 'dotnet' -ArgumentList @('run', '--no-launch-profile') -WorkingDirectory $webApi `
                -RedirectStandardOutput $outLog -RedirectStandardError $errLog -NoNewWindow -PassThru
        $up = $false; $sw = [Diagnostics.Stopwatch]::StartNew()
        while ($sw.Elapsed.TotalSeconds -lt 120 -and -not $pp.HasExited) {
            try { if ((Invoke-WebRequest "$base/health" -UseBasicParsing -TimeoutSec 3).StatusCode -eq 200) { $up = $true; break } } catch { }
            Start-Sleep -Seconds 2
        }
        if (-not $pp.HasExited) { & taskkill.exe /PID $pp.Id /T /F | Out-Null }
        Start-Sleep -Seconds 1
        $log = ((Get-Content $outLog, $errLog -Raw -ErrorAction SilentlyContinue) -join "`n")
        if ($c.Expect) {
            $hit = $log -match [regex]::Escape($c.Expect)
            Check22 ($c.Name + ' -> app KHONG khoi dong') ((-not $up) -and $hit) ("up={0}; thong bao khop '{1}'={2}" -f $up, $c.Expect, $hit)
        } else {
            Check22 ($c.Name + ' -> app khoi dong, /health 200') $up ("up={0}" -f $up)
        }
    }
    $env:DOLL_TOKEN_HMAC_SECRET = $null
    exit $(if ($script:fail) { 1 } else { 0 })
}

# f035: dem QR token (chi doc) - token ky bang secret cu se khong con verify duoc
if ($Set -eq 'f035') {
    $sql = @"
SELECT 'tong', count(*) FROM doll_tokens;
SELECT 'dev (VID-DEV, khong qua HMAC)', count(*) FROM doll_tokens WHERE token LIKE 'VID-DEV-%';
SELECT 'chua claim (QR in ra se hong)', count(*) FROM doll_tokens WHERE token NOT LIKE 'VID-DEV-%' AND user_id IS NULL;
SELECT 'da claim (giu nguyen quyen so huu)', count(*) FROM doll_tokens WHERE token NOT LIKE 'VID-DEV-%' AND user_id IS NOT NULL;
"@
    (($sql | & docker exec -i vitale_db psql -U postgres -d vitale_db -tA) 2>&1 | Out-String) | Write-Host
    exit 0
}

# migtest: chay migration F-026 (Up roi Down) tren BAN SAO tam cua vitale_db, khong dung DB dev
if ($Set -eq 'migtest') {
    $OutputEncoding = [System.Text.Encoding]::UTF8
    $from = '20260923185928_AddRefreshTokens'
    $to   = '20260924102726_GamificationChildrenReferenceTravelerId'
    $upSql   = Join-Path $outDir 'migtest-up.sql'
    $downSql = Join-Path $outDir 'migtest-down.sql'
    Push-Location (Join-Path $repo 'backend')
    & dotnet ef migrations script $from $to --project Infrastructure --startup-project WebApi -o $upSql 2>&1 | Out-Null
    & dotnet ef migrations script $to $from --project Infrastructure --startup-project WebApi --no-build -o $downSql 2>&1 | Out-Null
    Pop-Location
    if (-not (Test-Path $upSql) -or -not (Test-Path $downSql)) { Write-Host 'FAIL: khong sinh duoc script'; exit 1 }
    function Psql([string]$db, [string]$sql) { (($sql | & docker exec -i vitale_db psql -U postgres -d $db -tA -v ON_ERROR_STOP=1) 2>&1 | Out-String) }
    $probe = @"
SELECT 'fk', conrelid::regclass, pg_get_constraintdef(oid) FROM pg_constraint WHERE conname LIKE 'FK_%_user_gamification_profiles_user_id' ORDER BY 2;
SELECT 'stamps', count(*), count(*) FILTER (WHERE user_id IN (SELECT id FROM user_gamification_profiles)), count(*) FILTER (WHERE user_id IN (SELECT user_id FROM user_gamification_profiles)) FROM user_stamps;
SELECT 'xp', count(*), count(*) FILTER (WHERE user_id IN (SELECT id FROM user_gamification_profiles)), count(*) FILTER (WHERE user_id IN (SELECT user_id FROM user_gamification_profiles)) FROM xp_transactions;
SELECT 'badges', count(*) FROM user_badges;
SELECT 'hash', md5(coalesce(string_agg(id::text || user_id::text, ',' ORDER BY id), '')) FROM user_stamps;
SELECT 'hashxp', md5(coalesce(string_agg(id::text || user_id::text, ',' ORDER BY id), '')) FROM xp_transactions;
"@
    Write-Host '=== DEV DB (chi doc) ==='; Write-Host (Psql 'vitale_db' $probe)
    Write-Host (Psql 'postgres' 'DROP DATABASE IF EXISTS vitale_migtest;')
    Write-Host (Psql 'postgres' 'CREATE DATABASE vitale_migtest;')
    ((& docker exec vitale_db sh -c 'pg_dump -U postgres vitale_db | psql -q -U postgres -d vitale_migtest -v ON_ERROR_STOP=1 >/dev/null && echo COPY_OK') 2>&1 | Out-String) | Write-Host
    Write-Host '=== UP ==='
    ((Get-Content $upSql -Raw -Encoding UTF8 | & docker exec -i vitale_db psql -U postgres -d vitale_migtest -q -v ON_ERROR_STOP=1) 2>&1 | Out-String) | Write-Host
    Write-Host "UP_EXIT=$LASTEXITCODE"
    Write-Host (Psql 'vitale_migtest' $probe)
    Write-Host '=== DOWN ==='
    ((Get-Content $downSql -Raw -Encoding UTF8 | & docker exec -i vitale_db psql -U postgres -d vitale_migtest -q -v ON_ERROR_STOP=1) 2>&1 | Out-String) | Write-Host
    Write-Host "DOWN_EXIT=$LASTEXITCODE"
    Write-Host (Psql 'vitale_migtest' $probe)
    Write-Host (Psql 'postgres' 'DROP DATABASE IF EXISTS vitale_migtest;')
    exit 0
}

if ($Set -eq 'dbstamps') {
    $sql = @"
SELECT conname, pg_get_constraintdef(oid) FROM pg_constraint WHERE conrelid IN ('user_stamps'::regclass, 'xp_transactions'::regclass) AND contype IN ('f','u');
SELECT 'stamps total', count(*) FROM user_stamps;
SELECT 'stamps user_id = profile.id', count(*) FROM user_stamps s JOIN user_gamification_profiles p ON p.id = s.user_id;
SELECT 'stamps user_id = traveler.id', count(*) FROM user_stamps s JOIN travelers t ON t.id = s.user_id;
SELECT 'profiles', count(*) FROM user_gamification_profiles;
SELECT 'checkin_records', count(*) FROM checkin_records;
SELECT 'xp_transactions', count(*) FROM xp_transactions;
"@
    (($sql | & docker exec -i vitale_db psql -U postgres -d vitale_db -tA) 2>&1 | Out-String) | Write-Host
    exit 0
}

# == chan doan: dong loi / khoi dong trong log container vitale_api (khong in SQL) ==
if ($Set -eq 'apilogs') {
    Push-Location $repo
    $l = ((& docker compose logs api --no-color --tail 400) 2>&1 | Out-String)
    Pop-Location
    $l -split "`n" | Where-Object { $_ -match 'Exception:|Failed to connect|refused|Host=|dotnet watch|starting|started|Error|FTL|ERR|\.env' -and $_ -notmatch '^\s*vitale_api\s*\|\s+at ' } | Select-Object -Last 40 | ForEach-Object { Write-Host (($_ -replace 'Password=[^;"]*', 'Password=***')) }
    Write-Host '--- exec ---'
    & docker exec vitale_api sh -c 'ls -la /src/WebApi/.env 2>&1; for p in /proc/[0-9]*; do c=$(readlink $p/cwd 2>/dev/null); n=$(tr "\0" " " < $p/cmdline 2>/dev/null | cut -c1-80); [ -n "$n" ] && echo "$c :: $n"; done | grep -i webapi | head -5; getent hosts db' 2>&1 | ForEach-Object { Write-Host $_ }
    exit 0
}

# == TASK-11: docker compose (stack dev hien tai) ==
if ($Set -eq 'task11') {
    $script:fail = $false
    function C11([string]$Name, [bool]$Ok, [string]$Detail) {
        if ($Ok) { Write-Host ("[PASS] {0}" -f $Name) -ForegroundColor Green } else { Write-Host ("[FAIL] {0}" -f $Name) -ForegroundColor Red; $script:fail = $true }
        if ($Detail) { Write-Host ("       {0}" -f $Detail) }
    }
    function DC([string[]]$A) { Push-Location $repo; try { return ((& docker compose @A) 2>&1 | Out-String) } finally { Pop-Location } }
    function Health([string]$c) { return ((& docker inspect $c --format '{{.State.Status}}/{{if .State.Health}}{{.State.Health.Status}}{{end}}') 2>&1 | Out-String).Trim() }
    function Http([string]$u) { try { return [int](Invoke-WebRequest -Uri $u -UseBasicParsing -TimeoutSec 15).StatusCode } catch { if ($_.Exception.Response) { return [int]$_.Exception.Response.StatusCode } else { return 0 } } }
    $hc = Join-Path $repo 'backend\WebApi\Controllers\HealthController.cs'
    $pg = Join-Path $repo 'frontend\src\app\page.tsx'
    $hcBak = [IO.File]::ReadAllBytes($hc); $pgBak = [IO.File]::ReadAllBytes($pg)
    try {
        # 6.1 - KHONG in cau hinh ra (chua secret), chi kiem tra
        $cfg = DC @('config')
        C11 '6.1 docker compose config hop le, khong con canh bao version' (($cfg -notmatch 'attribute `version` is obsolete') -and ($cfg -match 'services:')) ''
        $single = [regex]::Matches($cfg, 'GROQ_API_KEY(?!S)').Count
        C11 '6.1 chi con GROQ_API_KEYS (khong con GROQ_API_KEY so it)' ($single -eq 0 -and $cfg -match 'GROQ_API_KEYS') ("so lan GROQ_API_KEY so it = {0}" -f $single)
        C11 '6.1 bien moi co trong container api' ($cfg -match 'RUN_MIGRATIONS_ON_STARTUP' -and $cfg -match 'TRUSTED_PROXIES' -and $cfg -match 'DOLL_TOKEN_HMAC_SECRET' -and $cfg -match 'target: dev') ''

        # 6.2 - build + up
        $sw = [Diagnostics.Stopwatch]::StartNew()
        $b = DC @('build'); $be = $LASTEXITCODE
        C11 '6.2 docker compose build' ($be -eq 0) ("exit={0}; {1}s" -f $be, [int]$sw.Elapsed.TotalSeconds)
        if ($be -ne 0) { Write-Host (($b -split "`n" | Select-Object -Last 30) -join "`n"); throw 'build fail' }
        $u = DC @('up', '-d'); $ue = $LASTEXITCODE
        C11 '6.2 docker compose up -d' ($ue -eq 0) (($u -split "`n" | Where-Object { $_ -match 'Container|Error|error' } | Select-Object -Last 6) -join ' | ')
        $sw.Restart(); $all = $false
        while ($sw.Elapsed.TotalSeconds -lt 420) {
            $h = @('vitale_db', 'vitale_api', 'vitale_web') | ForEach-Object { Health $_ }
            if (($h | Where-Object { $_ -ne 'running/healthy' }).Count -eq 0) { $all = $true; break }
            Start-Sleep -Seconds 10
        }
        C11 '6.2 ca 3 service Up + healthy' $all ("{0}s: db={1} api={2} web={3}" -f [int]$sw.Elapsed.TotalSeconds, (Health 'vitale_db'), (Health 'vitale_api'), (Health 'vitale_web'))
        $logs = DC @('logs', 'api', '--no-color')
        C11 '6.2 log api: "ViTale API started", khong "No chat providers configured"' (($logs -match 'ViTale API started') -and ($logs -notmatch 'No chat providers configured')) ''
        if (-not $all) { Write-Host (($logs -split "`n" | Select-Object -Last 25) -join "`n"); Write-Host ((DC @('logs', 'web', '--no-color', '--tail', '25'))) }

        # 6.3
        $a = Http 'http://localhost:5000/health'; $w = Http 'http://localhost:3000'
        C11 '6.3 /health 200 va web 200' ($a -eq 200 -and $w -eq 200) ("api={0} web={1}" -f $a, $w)

        # 6.4 hot-reload backend: them comment tam vao HealthController
        $since = (Get-Date).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ')
        Start-Sleep -Seconds 2
        [IO.File]::WriteAllBytes($hc, $hcBak + [Text.Encoding]::UTF8.GetBytes("`r`n// TASK-11 hot-reload probe`r`n"))
        $seen = ''; $sw.Restart()
        while ($sw.Elapsed.TotalSeconds -lt 150) {
            Start-Sleep -Seconds 5
            $l = DC @('logs', 'api', '--no-color', '--since', $since)
            $m = [regex]::Matches($l, '(?im)^.*dotnet watch.*(changed|hot reload|building|build succeeded|restart|started|File updated).*$')
            if ($m.Count -gt 0) { $seen = ($m | Select-Object -First 3 | ForEach-Object { $_.Value.Trim() }) -join ' | '; break }
        }
        [IO.File]::WriteAllBytes($hc, $hcBak)
        C11 '6.4 dotnet watch phat hien thay doi backend (khong rebuild image)' ([bool]$seen) $seen
        $sw.Restart(); $back = 0
        while ($sw.Elapsed.TotalSeconds -lt 120) { $back = Http 'http://localhost:5000/health'; if ($back -eq 200) { break }; Start-Sleep -Seconds 5 }
        C11 '6.4 API van song sau khi reload' ($back -eq 200) ("health={0}" -f $back)

        # 6.5 hot-reload frontend: doi description trong metadata, doc lai HTML
        $pgText = [Text.Encoding]::UTF8.GetString($pgBak)
        $marker = 'HMRPROBE' + (Get-Random -Maximum 99999)
        $new = $pgText.Replace("description: 'Kh", "description: '" + $marker + " Kh")
        if ($new -eq $pgText) { throw 'khong tim thay description trong page.tsx' }
        [IO.File]::WriteAllBytes($pg, [Text.Encoding]::UTF8.GetBytes($new))
        $hit = $false; $sw.Restart()
        while ($sw.Elapsed.TotalSeconds -lt 120) {
            Start-Sleep -Seconds 5
            try { $html = (Invoke-WebRequest -Uri 'http://localhost:3000' -UseBasicParsing -TimeoutSec 30).Content; if ($html -match $marker) { $hit = $true; break } } catch { }
        }
        [IO.File]::WriteAllBytes($pg, $pgBak)
        C11 '6.5 Next.js tu cap nhat khi sua file tren Windows (polling)' $hit ("{0}s" -f [int]$sw.Elapsed.TotalSeconds)
    }
    catch { Write-Host ("LOI: {0}" -f $_) -ForegroundColor Red; $script:fail = $true }
    finally {
        [IO.File]::WriteAllBytes($hc, $hcBak); [IO.File]::WriteAllBytes($pg, $pgBak)
        Write-Host 'Da tra HealthController.cs va page.tsx ve nguyen trang. Stack dev de CHAY (khong down).'
    }
    if ($script:fail) { exit 1 } else { exit 0 }
}

# == TASK-10: build + chay image Docker (runtime non-root, dev) ==
if ($Set -eq 'task10') {
    $script:fail = $false
    function Check10([string]$Name, [bool]$Ok, [string]$Detail) {
        if ($Ok) { Write-Host ("[PASS] {0}" -f $Name) -ForegroundColor Green } else { Write-Host ("[FAIL] {0}" -f $Name) -ForegroundColor Red; $script:fail = $true }
        if ($Detail) { Write-Host ("       {0}" -f $Detail) }
    }
    function D([string[]]$A) { return ((& docker @A) 2>&1 | Out-String).Trim() }
    $backendDir = Join-Path $repo 'backend'
    $cname = 'vitale_api_verify10'
    try {
        # 6.1 build 2 stage
        $sw = [Diagnostics.Stopwatch]::StartNew()
        $b1 = (& docker build --target runtime -t vitale-api:verify $backendDir 2>&1 | Out-String); $e1 = $LASTEXITCODE
        Check10 '6.1 build --target runtime' ($e1 -eq 0) ("exit={0}; {1}s" -f $e1, [int]$sw.Elapsed.TotalSeconds)
        if ($e1 -ne 0) { Write-Host (($b1 -split "`n" | Select-Object -Last 25) -join "`n") }
        $sw.Restart()
        $b2 = (& docker build --target dev -t vitale-api:dev-verify $backendDir 2>&1 | Out-String); $e2 = $LASTEXITCODE
        Check10 '6.1 build --target dev' ($e2 -eq 0) ("exit={0}; {1}s" -f $e2, [int]$sw.Elapsed.TotalSeconds)
        if ($e2 -ne 0) { Write-Host (($b2 -split "`n" | Select-Object -Last 25) -join "`n") }
        if ($e1 -ne 0) { throw 'runtime image build failed' }

        # 6.2 non-root
        $id = D @('run', '--rm', '--entrypoint', 'id', 'vitale-api:verify')
        Check10 '6.2 container chay uid 1001 (appuser)' ($id -match 'uid=1001\(appuser\)' -and $id -match 'gid=1001\(appgroup\)') $id

        # 6.3 thu muc log ghi duoc
        $w = D @('run', '--rm', '--entrypoint', 'sh', 'vitale-api:verify', '-c', 'touch /var/log/vitale/probe.log && echo WRITABLE')
        Check10 '6.3 /var/log/vitale ghi duoc' ($w -match 'WRITABLE') $w

        # them: image runtime KHONG chua .env / *.db
        $leak = D @('run', '--rm', '--entrypoint', 'sh', 'vitale-api:verify', '-c', 'find / -xdev \( -name ".env" -o -name "*.db" \) 2>/dev/null | head -5; echo END')
        Check10 'them: image runtime khong chua .env / *.db' ($leak.Trim() -eq 'END') $leak

        # 6.4 app khoi dong that trong container non-root (mang cua vitale_db)
        $net = D @('inspect', 'vitale_db', '--format', '{{range $k, $v := .NetworkSettings.Networks}}{{$k}}{{end}}')
        D @('rm', '-f', $cname) | Out-Null
        $run = D @('run', '-d', '--name', $cname, '--network', $net,
            '-e', 'DB_CONNECTION_STRING=Host=vitale_db;Port=5432;Database=vitale_db;Username=postgres;Password=vitale_dev_password',
            '-e', 'JWT_SECRET=local-verify-secret-at-least-32-characters-long',
            '-e', 'ASPNETCORE_ENVIRONMENT=Development',
            '-e', 'GROQ_API_KEYS=dummy-key-for-startup',
            '-p', '5098:5000', 'vitale-api:verify')
        $up = $false; $sw.Restart()
        while ($sw.Elapsed.TotalSeconds -lt 90) {
            try { $h = Invoke-WebRequest -Uri 'http://localhost:5098/health' -UseBasicParsing -TimeoutSec 3; if ($h.StatusCode -eq 200) { $up = $true; break } } catch { }
            $state = D @('inspect', $cname, '--format', '{{.State.Status}}'); if ($state -ne 'running') { break }
            Start-Sleep -Seconds 2
        }
        $logs = D @('logs', $cname)
        $started = $logs -match 'ViTale API started'
        $uae = $logs -match 'UnauthorizedAccessException'
        Check10 '6.4 app len trong container non-root, /health 200' ($up -and $started -and -not $uae) ("net={0}; health={1}; started={2}; UnauthorizedAccessException={3}" -f $net, $up, $started, $uae)
        if (-not $up) { Write-Host (($logs -split "`n" | Select-Object -Last 30) -join "`n") }
        $logw = D @('exec', $cname, 'sh', '-c', 'ls -la /var/log/vitale | tail -3; id -u')
        Check10 '6.4 Serilog da ghi file log duoi user 1001' ($logw -match 'api-.*\.log' -and $logw -match '(?m)^1001$') (($logw -split "`n") -join ' | ')

        # 6.5 stage mo coi
        $orphan = Select-String -Path (Join-Path $backendDir 'Dockerfile') -Pattern 'AS migrations'
        Check10 '6.5 khong con stage migrations' ($null -eq $orphan) ''
    }
    catch { Write-Host ("LOI: {0}" -f $_) -ForegroundColor Red; $script:fail = $true }
    finally {
        # 6.6 don dep
        D @('rm', '-f', $cname) | Out-Null
        D @('rmi', 'vitale-api:verify', 'vitale-api:dev-verify') | Out-Null
        Write-Host ("don dep: container con = '{0}'; image con = '{1}'" -f (D @('ps', '-aq', '--filter', "name=$cname")), (D @('images', '-q', 'vitale-api:verify')))
    }
    if ($script:fail) { exit 1 } else { exit 0 }
}

# == TASK-09: kiem chung migration tren DATABASE TAM (khong dung vao vitale_db) ==
if ($Set -eq 'task09') {
    $script:fail = $false
    function Check9([string]$Name, [bool]$Ok, [string]$Detail) {
        if ($Ok) { Write-Host ("[PASS] {0}" -f $Name) -ForegroundColor Green } else { Write-Host ("[FAIL] {0}" -f $Name) -ForegroundColor Red; $script:fail = $true }
        if ($Detail) { Write-Host ("       {0}" -f $Detail) }
    }
    function Psql([string]$Db, [string]$Sql) {
        # SQL qua STDIN: PS 5.1 lam mat dau nhay kep khi truyen tham so cho lenh ngoai
        return (($Sql | & docker exec -i vitale_db psql -U postgres -d $Db -tA -v ON_ERROR_STOP=1) 2>&1 | Out-String).Trim()
    }
    $tmpDb = 'vitale_t09'
    # Mat khau mac dinh cua docker-compose dev (cung la fallback cua ApplicationDbContextFactory)
    $tmpConn = "Host=localhost;Port=5432;Database=$tmpDb;Username=postgres;Password=vitale_dev_password"
    $env:DOTNET_CLI_UI_LANGUAGE = 'en'

    function Start-Api9([string]$EnvName, [string]$RunMig, [string]$Tag) {
        $env:ASPNETCORE_ENVIRONMENT = $EnvName
        $env:ASPNETCORE_URLS = $base
        if ($RunMig) { $env:RUN_MIGRATIONS_ON_STARTUP = $RunMig } else { $env:RUN_MIGRATIONS_ON_STARTUP = $null }
        $o = Join-Path $outDir "task09-$Tag-out.log"; $e = Join-Path $outDir "task09-$Tag-err.log"
        # --DB_CONNECTION_STRING tren command line: uu tien cao nhat trong IConfiguration,
        # .env van duoc DotNetEnv nap nhu binh thuong (JWT_SECRET, provider...).
        $proc = Start-Process -FilePath 'dotnet' -ArgumentList @('run', '--no-launch-profile', '--', "--DB_CONNECTION_STRING=$tmpConn") `
                -WorkingDirectory $webApi -RedirectStandardOutput $o -RedirectStandardError $e -NoNewWindow -PassThru
        $up = $false; $sw = [Diagnostics.Stopwatch]::StartNew()
        while ($sw.Elapsed.TotalSeconds -lt $StartupTimeoutSec) {
            if ($proc.HasExited) { break }
            try { $h = Invoke-WebRequest -Uri "$base/health" -UseBasicParsing -TimeoutSec 3; if ($h.StatusCode -eq 200) { $up = $true; break } } catch { }
            Start-Sleep -Seconds 2
        }
        $text = ''
        foreach ($f in @($o, $e)) { if (Test-Path $f) { $text += (Get-Content $f -Raw -ErrorAction SilentlyContinue) } }
        if (-not $proc.HasExited) { & taskkill.exe /PID $proc.Id /T /F | Out-Null }
        Start-Sleep -Seconds 2
        return @{ Up = $up; Exited = $proc.HasExited; Log = $text }
    }
    function Grab([string]$Log, [string]$Pattern) {
        $m = [regex]::Match($Log, "[^\r\n]*$Pattern[^\r\n]*"); if ($m.Success) { return $m.Value.Trim() } else { return '' }
    }

    try {
        if (Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue) { throw "cong $Port dang bi chiem" }
        Psql 'postgres' "DROP DATABASE IF EXISTS $tmpDb;" | Out-Null
        Psql 'postgres' "CREATE DATABASE $tmpDb;" | Out-Null
        Check9 'chuan bi: tao DB tam vitale_t09' ((Psql 'postgres' "SELECT count(*) FROM pg_database WHERE datname='$tmpDb';") -eq '1') ''

        # 6.2 - Development, khong dat co => tu migrate + seed tren DB trong
        $r = Start-Api9 'Development' '' 'dev'
        $l1 = Grab $r.Log 'RUN_MIGRATIONS_ON_STARTUP is enabled'
        $l2 = Grab $r.Log 'Seed complete'
        Check9 '6.2 dev mac dinh: migrate + seed roi len' ($r.Up -and $l1 -and $l2) ("up={0}; {1} | {2}" -f $r.Up, $l1, $l2)
        $applied = Psql $tmpDb 'SELECT count(*) FROM "__EFMigrationsHistory";'
        $seeded = Psql $tmpDb "SELECT count(*) FROM passport_accounts WHERE email='dev@vitale.vn';"
        Check9 '6.2 DB tam co du migration + tai khoan dev seed' ([int]$applied -gt 0 -and $seeded -eq '1') ("migrations={0}; dev account={1}" -f $applied, $seeded)

        # 6.3 - ha 1 bac tren DB TAM (bo migration cuoi) roi chay Production/false
        $last = Psql $tmpDb 'SELECT "MigrationId" FROM "__EFMigrationsHistory" ORDER BY "MigrationId" DESC LIMIT 1;'
        Psql $tmpDb ('DROP TABLE IF EXISTS refresh_tokens; DELETE FROM "__EFMigrationsHistory" WHERE "MigrationId"=''' + $last + ''';') | Out-Null
        $r = Start-Api9 'Production' 'false' 'prod-pending'
        $l = Grab $r.Log 'Database schema is out of date'
        Check9 '6.3 prod + thieu migration -> TU CHOI khoi dong' ((-not $r.Up) -and $r.Exited -and $l -match '1 migration\(s\) pending' -and $l -match [regex]::Escape($last)) ("up={0}; exited={1}; {2}" -f $r.Up, $r.Exited, $l)

        # khoi phuc bang scripts/migrate.ps1 (dotnet ef dung DB_CONNECTION_STRING qua design-time factory)
        $env:DB_CONNECTION_STRING = $tmpConn
        $mig = (& $psExe9 -NoProfile -ExecutionPolicy Bypass -File (Join-Path $repo 'scripts\migrate.ps1') 2>&1 | Out-String)
        $env:DB_CONNECTION_STRING = $null
        Check9 '6.3 scripts/migrate.ps1 ap lai migration thieu' ($mig -match 'Migrations applied successfully' -and $mig -match [regex]::Escape($last)) (($mig -split "`n" | Where-Object { $_ -match 'Applying migration|successfully|error' }) -join ' | ')

        $r = Start-Api9 'Production' 'false' 'prod-ok'
        $l = Grab $r.Log 'Database schema is up to date'
        Check9 '6.3 prod sau khi migrate -> len binh thuong' ($r.Up -and $l) ("up={0}; {1}" -f $r.Up, $l)

        # 6.4 - script tren DB dev THAT nhung chi doc
        $lp = (& $psExe9 -NoProfile -ExecutionPolicy Bypass -File (Join-Path $repo 'scripts\migrate.ps1') -ListPending 2>&1 | Out-String)
        Check9 '6.4 migrate.ps1 -ListPending' ($lp -match 'AddRefreshTokens' -and $lp -notmatch '\(Pending\)') (($lp -split "`n" | Select-Object -Last 3) -join ' | ')
        $preview = Join-Path $repo 'backend\migration-preview.sql'
        $dr = (& $psExe9 -NoProfile -ExecutionPolicy Bypass -File (Join-Path $repo 'scripts\migrate.ps1') -DryRun 2>&1 | Out-String)
        $okDry = (Test-Path $preview) -and ((Get-Content $preview -Raw) -match 'refresh_tokens')
        Check9 '6.4 migrate.ps1 -DryRun sinh SQL, khong doi DB' ($okDry -and $dr -match 'Nothing was changed') ("preview ton tai={0}" -f (Test-Path $preview))
        if (Test-Path $preview) { Remove-Item $preview -Force }
    }
    catch { Write-Host ("LOI: {0}" -f $_) -ForegroundColor Red; $script:fail = $true }
    finally {
        $env:RUN_MIGRATIONS_ON_STARTUP = $null; $env:DB_CONNECTION_STRING = $null
        Psql 'postgres' "DROP DATABASE IF EXISTS $tmpDb WITH (FORCE);" | Out-Null
        Write-Host ("don dep: DB tam con ton tai = {0}" -f (Psql 'postgres' "SELECT count(*) FROM pg_database WHERE datname='$tmpDb';"))
    }
    if ($script:fail) { exit 1 } else { exit 0 }
}

if (Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue) {
    Write-Host "DUNG: cong $Port dang co process khac nghe." -ForegroundColor Red
    exit 2
}

$env:DOTNET_CLI_UI_LANGUAGE = 'en'
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ASPNETCORE_URLS        = $base
# TASK-08: TRUSTED_PROXIES chi bat cho task08trusted (loopback IPv4 + IPv6); con lai de TRONG
if ($Set -eq 'task08trusted') { $env:TRUSTED_PROXIES = '127.0.0.1,::1' } else { $env:TRUSTED_PROXIES = $null }
# TASK-20: frontend (next dev :3000) goi API nay -> CORS phai cho phep localhost:3000
if ($Set -eq 'e2e') { $env:CORS_ORIGINS = 'http://localhost:3000' }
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

# -- HTTP voi cookie quan ly THU CONG (TASK-06) --
# Dung HttpClient UseCookies=false de doc tung dong Set-Cookie rieng biet
# (Invoke-WebRequest tren PS 5.1 gop cac Set-Cookie lai, khong tach duoc).
Add-Type -AssemblyName System.Net.Http
$script:http = $null
function Get-Http {
    if (-not $script:http) {
        $h = New-Object System.Net.Http.HttpClientHandler
        $h.UseCookies = $false
        $h.AllowAutoRedirect = $false
        $script:http = New-Object System.Net.Http.HttpClient($h)
        $script:http.Timeout = [TimeSpan]::FromSeconds(60)
    }
    return $script:http
}

# $Jar: hashtable ten-cookie -> gia tri. Cap nhat theo Set-Cookie cua response.
function Send-Jar {
    param([string]$Method, [string]$Path, [string]$Body, [hashtable]$Jar)
    $req = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::new($Method), "$api/$Path")
    if ($Jar -and $Jar.Count -gt 0) {
        $req.Headers.TryAddWithoutValidation('Cookie', (($Jar.GetEnumerator() | ForEach-Object { "$($_.Key)=$($_.Value)" }) -join '; ')) | Out-Null
    }
    if (-not [string]::IsNullOrEmpty($Body)) { $req.Content = New-Object System.Net.Http.StringContent($Body, [Text.Encoding]::UTF8, 'application/json') }
    $resp = (Get-Http).SendAsync($req).GetAwaiter().GetResult()
    $text = $resp.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    $sets = @()
    $vals = $null
    if ($resp.Headers.TryGetValues('Set-Cookie', [ref]$vals)) { $sets = @($vals) }
    if ($Jar) {
        foreach ($sc in $sets) {
            $first = ($sc -split ';')[0]
            $i = $first.IndexOf('=')
            $name = $first.Substring(0, $i).Trim(); $val = $first.Substring($i + 1)
            if ($val -eq '' -or $sc -match 'expires=Thu, 01 Jan 1970') { $Jar.Remove($name) } else { $Jar[$name] = $val }
        }
    }
    return @{ Status = [int]$resp.StatusCode; Body = $text; SetCookies = $sets }
}

function Check([string]$Name, [bool]$Ok, [string]$Detail) {
    if ($Ok) { Write-Host ("[PASS] {0}" -f $Name) -ForegroundColor Green }
    else { Write-Host ("[FAIL] {0}" -f $Name) -ForegroundColor Red; $script:fail = $true }
    if ($Detail) { Write-Host ("       {0}" -f $Detail) }
}

function Find-SetCookie($Resp, [string]$Name) {
    return @($Resp.SetCookies | Where-Object { $_ -like "$Name=*" }) | Select-Object -First 1
}

function New-LoginRequest([string]$Xff) {
    # 127.0.0.1 co dinh: "localhost" co ca IPv4 lan IPv6, request song song co the di 2 dia chi = 2 partition
    $req = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Post, "http://127.0.0.1:$Port/api/v1/auth/login")
    $req.Content = New-Object System.Net.Http.StringContent('{"email":"nobody@example.com","password":"wrong-password-1"}', [Text.Encoding]::UTF8, 'application/json')
    if ($Xff) { $req.Headers.TryAddWithoutValidation('X-Forwarded-For', $Xff) | Out-Null }
    return $req
}
function Send-Login([string]$Xff) {
    $resp = (Get-Http).SendAsync((New-LoginRequest $Xff)).GetAwaiter().GetResult()
    return $resp
}
function Wait-Window([int]$Sec = 62) {
    Write-Host ("  ... cho {0}s cho cua so rate limit reset" -f $Sec) -ForegroundColor DarkGray
    Start-Sleep -Seconds $Sec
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
        'demo' {
            # F-033: tai khoan demo dev@vitale.vn phai dang nhap duoc VA co san bup be (mo khoa chat 3D)
            $jd = @{}
            $r = Send-Jar 'POST' 'auth/login' '{"email":"dev@vitale.vn","password":"DevPass123!"}' $jd
            Check 'demo: dev dang nhap duoc' ($r.Status -eq 200) ("HTTP {0}" -f $r.Status)
            $r = Send-Jar 'GET' 'gamification/status' $null $jd
            $o = $r.Body | ConvertFrom-Json
            $n = @($o.ownedDolls).Count
            Check 'demo: co san bup be (ownedDolls >= 1) -> chat 3D mo khoa' ($r.Status -eq 200 -and $n -ge 1) ("HTTP {0}; ownedDolls={1}; {2}" -f $r.Status, $n, (($o.ownedDolls | ConvertTo-Json -Compress -Depth 3)))
            # F-034: hash cua tai khoan demo phai la Argon2id sau lan dang nhap (chi in TIEN TO, khong in hash)
            $pre = (('SELECT substring(password_hash from 1 for 10) FROM passport_accounts WHERE email = ''dev@vitale.vn'';' | & docker exec -i vitale_db psql -U postgres -d vitale_db -tA) 2>&1 | Out-String).Trim()
            Check 'demo: hash mat khau da la Argon2id' ($pre -eq '$argon2id$') ("tien to: {0}" -f $pre)
        }
        'quota' {
            # TASK-A/B smoke: GET /quota/status returns expected fields; tier limits resolve correctly.
            # (Full burn-the-quota probes need MiniMax running; out of scope for this set.)

            # Anonymous tier: GET /quota/status returns limit=3
            $ja = @{}
            $r = Send-Jar 'GET' 'quota/status' $null $ja
            Check 'quota: anonymous tier (limit=3)' ($r.Status -eq 200 -and ($r.Body | ConvertFrom-Json).limit -eq 3) ("HTTP {0}; body={1}" -f $r.Status, $r.Body)

            # Registered tier: login as dev, GET /quota/status returns limit=10
            $jd = @{}
            Send-Jar 'POST' 'auth/login' '{"email":"dev@vitale.vn","password":"DevPass123!"}' $jd | Out-Null
            $r = Send-Jar 'GET' 'quota/status' $null $jd
            Check 'quota: registered tier (limit=10)' ($r.Status -eq 200 -and ($r.Body | ConvertFrom-Json).limit -eq 10) ("HTTP {0}; body={1}" -f $r.Status, $r.Body)

            # Subscription status initially null (no sub yet)
            $r = Send-Jar 'GET' 'subscription/status' $null $jd
            Check 'quota: subscription status tra ve null khi chua co' ($r.Status -eq 200 -and $r.Body -eq 'null') ("HTTP {0}; body={1}" -f $r.Status, $r.Body)

            # Admin grant premium -> limit becomes 50
            # (requires admin login; F-038: admin mac dinh 'admin/123456' seeder)
            $admLogin = '{"username":"admin","password":"123456"}'
            $jaAdmin = @{}
            Send-Jar 'POST' 'admin/login' $admLogin $jaAdmin | Out-Null
            # Lay travelerId tu /auth/profile (tra ve {id, email, isRegistered})
            $r = Send-Jar 'GET' 'auth/profile' $null $jd
            $tid = ($r.Body | ConvertFrom-Json).id
            $r = Send-Jar 'POST' ('admin/users/' + $tid + '/premium-toggle') '{"plan":"monthly","action":"grant"}' $jaAdmin
            Check 'quota: admin grant monthly thanh cong' ($r.Status -eq 200) ("HTTP {0}; body={1}" -f $r.Status, $r.Body)

            # Verify limit = 50
            $r = Send-Jar 'GET' 'quota/status' $null $jd
            Check 'quota: premium tier (limit=50, isPremium=true)' ($r.Status -eq 200 -and ($r.Body | ConvertFrom-Json).limit -eq 50 -and ($r.Body | ConvertFrom-Json).isPremium) ("HTTP {0}; body={1}" -f $r.Status, $r.Body)

            # Admin revoke -> back to 10
            $r = Send-Jar 'POST' ('admin/users/' + $tid + '/premium-toggle') '{"plan":"monthly","action":"revoke"}' $jaAdmin
            Check 'quota: admin revoke thanh cong' ($r.Status -eq 200) ("HTTP {0}" -f $r.Status)
            $r = Send-Jar 'GET' 'quota/status' $null $jd
            Check 'quota: revoke xong tro ve registered (limit=10)' ($r.Status -eq 200 -and ($r.Body | ConvertFrom-Json).limit -eq 10) ("HTTP {0}; body={1}" -f $r.Status, $r.Body)
        }
        'task21' {
            # TASK-21 6.3 / 6.5: chinh sach mat khau qua HTTP that
            $sfx = [guid]::NewGuid().ToString('N').Substring(0, 8)
            $r = Probe '6.3 thieu ky tu dac biet -> 400' 'POST' 'auth/register' ('{"email":"t21a-' + $sfx + '@example.com","password":"SecurePass123","fullName":"Test User"}') 400 'special character'
            $r = Invoke-Http 'POST' "$api/auth/register" ('{"email":"t21b-' + $sfx + '@example.com","password":"Con meo ngoi tren tham 2026!","fullName":"Test User"}') $null
            Check '6.3 passphrase co dau cach KHONG bi tu choi vi mat khau' (-not ($r.Body -match 'Password')) ("HTTP {0}; {1}" -f $r.Status, $r.Body)
            Probe '6.5 tai khoan cu (dev) van dang nhap duoc' 'POST' 'auth/login' '{"email":"dev@vitale.vn","password":"DevPass123!"}' 200 '' | Out-Null
            # don tai khoan test vua tao (chi dung dong khop email t21b-<sfx>)
            $del = "DELETE FROM travelers WHERE linked_account_id IN (SELECT id FROM passport_accounts WHERE email='t21b-$sfx@example.com'); DELETE FROM passport_accounts WHERE email='t21b-$sfx@example.com';"
            Write-Host ((($del | & docker exec -i vitale_db psql -U postgres -d vitale_db -tA) 2>&1 | Out-String).Trim())
        }
        'e2e' {
            # TASK-20: Playwright (chromium) tren next dev :3000, API la app vua chay o cong $Port
            $front = Join-Path $repo 'frontend'
            $env:NEXT_PUBLIC_API_URL = $api
            Push-Location $front
            try {
                $pwOut = (& npx.cmd playwright test --project=chromium --reporter=list) 2>&1 | Out-String
                $pwCode = $LASTEXITCODE
            } finally { Pop-Location; $env:NEXT_PUBLIC_API_URL = $null }
            ($pwOut -split "`n") | Select-Object -Last 60 | ForEach-Object { Write-Host ("  " + $_.TrimEnd()) }
            $arts = @(Get-ChildItem -Path (Join-Path $front 'test-results') -Recurse -File -ErrorAction SilentlyContinue | ForEach-Object { $_.Name })
            Write-Host ("artifacts: " + ($arts -join ', '))
            Check 'playwright chromium exit 0' ($pwCode -eq 0) ("exit {0}" -f $pwCode)
        }
        'task02' {
            Probe '6.3 ValidationException -> 400' 'POST' 'chat/message' '{"message":""}' 400 '"errorCode":"VALIDATION_ERROR"' | Out-Null
            Probe '6.3 UnauthorizedException -> 401' 'POST' 'auth/refresh' $null 401 '"errorCode":"UNAUTHORIZED"' | Out-Null
        }
        'webstack' {
            # Giu backend (cong $Port) + frontend dev (cong 3000, API -> $Port) de kiem tra tren trinh duyet.
            # Dung: tao file docs\fix-plan\_runner\stop-webstack  (hoac het $KeepAliveMin phut).
            $stopFile = Join-Path $outDir 'stop-webstack'
            if (Test-Path $stopFile) { Remove-Item $stopFile -Force }
            if (Get-NetTCPConnection -LocalPort 3000 -State Listen -ErrorAction SilentlyContinue) {
                Write-Host 'DUNG: cong 3000 dang bi chiem (frontend dev dang chay?).' -ForegroundColor Red
                $script:fail = $true
                throw 'SMOKE_ABORT'
            }
            $env:NEXT_PUBLIC_API_URL = "$base/api/v1"
            $feOut = Join-Path $outDir 'webstack-fe-out.log'; $feErr = Join-Path $outDir 'webstack-fe-err.log'
            $fe = Start-Process -FilePath 'npm.cmd' -ArgumentList @('run', 'dev') -WorkingDirectory (Join-Path $repo 'frontend') `
                    -RedirectStandardOutput $feOut -RedirectStandardError $feErr -NoNewWindow -PassThru
            $ok = $false; $sw2 = [Diagnostics.Stopwatch]::StartNew()
            while ($sw2.Elapsed.TotalSeconds -lt 180) {
                try { $h = Invoke-WebRequest -Uri 'http://localhost:3000' -UseBasicParsing -TimeoutSec 30; if ($h.StatusCode -eq 200) { $ok = $true; break } } catch { }
                Start-Sleep -Seconds 3
            }
            Check 'webstack: frontend http://localhost:3000 len' $ok ("sau {0}s; NEXT_PUBLIC_API_URL={1}" -f [int]$sw2.Elapsed.TotalSeconds, $env:NEXT_PUBLIC_API_URL)
            if ($ok) {
                Write-Host ("WEBSTACK READY - giu toi da {0} phut, tao file {1} de dung" -f $KeepAliveMin, $stopFile) -ForegroundColor Cyan
                $sw3 = [Diagnostics.Stopwatch]::StartNew()
                while ($sw3.Elapsed.TotalMinutes -lt $KeepAliveMin -and -not (Test-Path $stopFile)) { Start-Sleep -Seconds 2 }
                Write-Host ("webstack dung sau {0} phut" -f [Math]::Round($sw3.Elapsed.TotalMinutes, 1))
            }
            if (-not $fe.HasExited) { & taskkill.exe /PID $fe.Id /T /F | Out-Null; Write-Host "Da tat frontend (PID $($fe.Id))" }
            if (Test-Path $stopFile) { Remove-Item $stopFile -Force }
        }
        'task08' {
            # 6.2 - 8 lan login sai: 5 lan dau 401, tu lan 6 la 429
            $codes = 1..8 | ForEach-Object { [int](Send-Login $null).StatusCode }
            Check '6.2 login sai x8 -> 401 x5 roi 429' (($codes[0..4] | Where-Object { $_ -ne 401 }).Count -eq 0 -and ($codes[5..7] | Where-Object { $_ -ne 429 }).Count -eq 0) ("codes: {0}" -f ($codes -join ','))

            # 6.4 - dinh dang 429
            $resp = Send-Login $null
            $body = $resp.Content.ReadAsStringAsync().GetAwaiter().GetResult()
            $ra = $null; $vals = $null
            if ($resp.Headers.TryGetValues('Retry-After', [ref]$vals)) { $ra = @($vals)[0] }
            $shapeOk = $body -match '"error":"Rate limit exceeded, please try again in \d+ seconds"' -and $body -match '"errorCode":"RATE_LIMIT_EXCEEDED"' -and $body -match '"retryAfterSeconds":\d+'
            Check '6.4 429 + Retry-After + JSON dung shape' ([int]$resp.StatusCode -eq 429 -and $ra -and $shapeOk) ("HTTP {0}; Retry-After={1}; body={2}" -f [int]$resp.StatusCode, $ra, $body)

            Wait-Window
            # 6.3 - doi X-Forwarded-For moi lan: van bi chan tu lan 6 (header KHONG duoc tin)
            $codes = 1..8 | ForEach-Object { [int](Send-Login ("1.2.3.{0}" -f $_)).StatusCode }
            Check '6.3 XFF gia moi lan -> van 429 tu lan 6' (($codes[5..7] | Where-Object { $_ -ne 429 }).Count -eq 0 -and ($codes[0..4] | Where-Object { $_ -ne 401 }).Count -eq 0) ("codes: {0}" -f ($codes -join ','))

            Wait-Window
            # 6.5 - 20 request SONG SONG: toi da 5 lot
            $tasks = 1..20 | ForEach-Object { (Get-Http).SendAsync((New-LoginRequest $null)) }
            [System.Threading.Tasks.Task]::WaitAll([System.Threading.Tasks.Task[]]$tasks)
            $par = $tasks | ForEach-Object { [int]$_.Result.StatusCode }
            $n429 = ($par | Where-Object { $_ -eq 429 }).Count
            $n401 = ($par | Where-Object { $_ -eq 401 }).Count
            Check '6.5 20 request song song -> >=15 bi 429, <=5 lot' ($n429 -ge 15 -and $n401 -le 5 -and ($n429 + $n401) -eq 20) ("429={0}, 401={1}, codes: {2}" -f $n429, $n401, ($par -join ','))
        }
        'task08trusted' {
            # 6.6 - TRUSTED_PROXIES=127.0.0.1,::1 : moi IP gia co quota rieng
            $codes = 1..8 | ForEach-Object { [int](Send-Login ("1.2.4.{0}" -f $_)).StatusCode }
            Check '6.6a proxy tin cay + XFF khac nhau -> ca 8 deu 401' (($codes | Where-Object { $_ -ne 401 }).Count -eq 0) ("codes: {0}" -f ($codes -join ','))
            # Chieu nguoc lai: cung MOT IP gia -> van bi chan tu lan 6 (limiter dung IP tu XFF)
            $codes = 1..8 | ForEach-Object { [int](Send-Login '1.2.5.9').StatusCode }
            Check '6.6b cung 1 XFF -> 401 x5 roi 429' (($codes[0..4] | Where-Object { $_ -ne 401 }).Count -eq 0 -and ($codes[5..7] | Where-Object { $_ -ne 429 }).Count -eq 0) ("codes: {0}" -f ($codes -join ','))
            $trustLog = Select-String -Path $outLog -Pattern 'ForwardedHeaders: trusting' -ErrorAction SilentlyContinue | Select-Object -First 1
            Check '6.6c log "ForwardedHeaders: trusting N proxy entries"' ($null -ne $trustLog) $(if ($trustLog) { $trustLog.Line.Trim() } else { '' })
        }
        'task12' {
            $before = Get-ChildItem (Join-Path $outDir 'collections-*.json') | Sort-Object Name | Select-Object -First 1
            $r = Invoke-WebRequest -Uri "$api/collections" -UseBasicParsing -TimeoutSec 30
            $afterBytes = $r.RawContentStream.ToArray()
            [IO.File]::WriteAllBytes((Join-Path $outDir 'collections-after.json'), $afterBytes)
            $beforeBytes = [IO.File]::ReadAllBytes($before.FullName)
            # WriteIndented dung Environment.NewLine: container Linux = LF, process Windows = CRLF => chuan hoa truoc khi so
            $norm = { param($x) [Text.Encoding]::UTF8.GetString($x).Replace("`r`n", "`n") }
            $same = (& $norm $beforeBytes) -ceq (& $norm $afterBytes)
            Check '6.2 response GIONG HET ban cu (sau khi chuan hoa CRLF/LF)' ([int]$r.StatusCode -eq 200 -and $same) ("HTTP {0}; before={1} ({2}B) after={3}B" -f [int]$r.StatusCode, $before.Name, $beforeBytes.Length, $afterBytes.Length)
            $keys = (([Text.Encoding]::UTF8.GetString($afterBytes) | ConvertFrom-Json) | Select-Object -First 1).PSObject.Properties.Name -join ','
            Check '6.2 dung 11 key' ($keys -eq 'id,title,vietnameseTitle,price,legacyPrice,region,material,image,desc,badge,productType') $keys
            $c = 0; try { $c = [int](Invoke-WebRequest -Uri "$base/collections" -UseBasicParsing -TimeoutSec 15).StatusCode } catch { if ($_.Exception.Response) { $c = [int]$_.Exception.Response.StatusCode } }
            Check '6.3 /collections (sai URL) -> 404' ($c -eq 404) ("HTTP {0}" -f $c)
        }
        'task13' {
            # Hanh vi gamification end-to-end tren 1 traveler an danh MOI. Ghi ket qua da chuan hoa
            # (bo thoi gian + GUID ngau nhien) ra task13-<HHmmss>.txt de so truoc/sau refactor.
            $j = @{}
            $lines = New-Object System.Collections.Generic.List[string]
            $cpId = ''
            $norm = {
                param($t)
                $t = $t -replace '\s+', ' '
                $t = $t -replace '\d{4}-\d{2}-\d{2}T[0-9:.]+Z?', '<ts>'
                if ($cpId) { $t = $t.Replace($cpId, '<cp>') }
                $t = $t -replace '[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}', '<guid>'
                return $t
            }
            $r = Send-Jar 'GET' 'gamification/status' $null $j
            $lines.Add("status0 " + $r.Status + " " + (& $norm $r.Body))
            $r = Send-Jar 'GET' 'gamification/all-checkpoints' $null $j
            $cps = ($r.Body | ConvertFrom-Json).checkpoints | Sort-Object Name
            $cp = $cps | Select-Object -First 1
            $cpId = "$($cp.id)"
            Write-Host ("checkpoint: {0} ({1},{2}) - tong {3}" -f $cp.name, $cp.latitude, $cp.longitude, $cps.Count)
            $body = '{"latitude":' + $cp.latitude + ',"longitude":' + $cp.longitude + ',"accuracyMeters":5,"checkpointId":"' + $cpId + '"}'
            $r = Send-Jar 'POST' 'gamification/checkin' $body $j
            $lines.Add("checkin1 " + $r.Status + " " + (& $norm $r.Body))
            $r = Send-Jar 'GET' 'gamification/status' $null $j
            $lines.Add("status1 " + $r.Status + " " + (& $norm $r.Body))
            $r = Send-Jar 'POST' 'gamification/checkin' $body $j
            $lines.Add("checkin2 " + $r.Status + " " + (& $norm $r.Body))
            $r = Send-Jar 'GET' 'gamification/status' $null $j
            $lines.Add("status2 " + $r.Status + " " + (& $norm $r.Body))
            $out = Join-Path $outDir ('task13-' + (Get-Date -Format 'HHmmss') + '.txt')
            [IO.File]::WriteAllLines($out, $lines)
            $lines | ForEach-Object { Write-Host ("  " + $(if ($_.Length -gt 400) { $_.Substring(0, 400) + '...' } else { $_ })) }
            Check 'task13 luong status -> checkin -> status chay het' ($lines.Count -eq 5 -and ($lines | Where-Object { $_ -match '^\w+ (5\d\d|0) ' }).Count -eq 0) $out
        }
        { $_ -eq 'task14' -or $_ -eq 'task14old' } {
            $login = '{"email":"dev@vitale.vn","password":"DevPass123!"}'
            $j = @{}
            $r = Send-Jar 'POST' 'auth/login' $login $j
            Check 'dieu kien: login dev' ($r.Status -eq 200) ("HTTP {0}" -f $r.Status)
            $devId = ($r.Body | ConvertFrom-Json).user.id
            function Q([string]$sql) { return (($sql | & docker exec -i vitale_db psql -U postgres -d vitale_db -tA) 2>&1 | Out-String).Trim() }
            $xp0 = Q "SELECT coalesce(max(total_xp),0) FROM user_gamification_profiles WHERE user_id='$devId';"
            $rec0 = Q "SELECT count(*) FROM checkin_records WHERE traveler_id='$devId';"
            $r = Send-Jar 'GET' 'gamification/all-checkpoints' $null $j
            $free = @((($r.Body | ConvertFrom-Json).checkpoints) | Where-Object { -not $_.isVisited } | Sort-Object name)
            Check 'dieu kien: con >= 2 checkpoint dev chua ghe' ($free.Count -ge 2) ("con {0}; xp truoc={1}; checkin_records truoc={2}" -f $free.Count, $xp0, $rec0)
            if ($free.Count -lt 2) { throw 'SMOKE_ABORT' }
            $a = $free[0]; $b = $free[1]
            $bodyA = '{"latitude":' + $a.latitude + ',"longitude":' + $a.longitude + ',"accuracyMeters":10}'
            $bodyB = '{"latitude":' + $b.latitude + ',"longitude":' + $b.longitude + ',"accuracyMeters":10}'

            # 6.3
            $r = Send-Jar 'POST' 'gamification/checkin' $bodyA $j
            $o = $r.Body | ConvertFrom-Json
            Check ('6.3 check-in lan dau tai ' + $a.name) ($r.Status -eq 200 -and $o.success -and ($o.xpAwarded -eq 50 -or $o.xpAwarded -eq 150) -and $o.isNewStamp) ("HTTP {0}; xpAwarded={1}; isNewStamp={2}; totalXp={3}" -f $r.Status, $o.xpAwarded, $o.isNewStamp, $o.totalXp)
            $xpA = $o.xpAwarded
            $r = Send-Jar 'POST' 'gamification/checkin' $bodyA $j
            $o = $r.Body | ConvertFrom-Json
            Check '6.3 check-in lai ngay -> ALREADY_COMPLETED/NO_XP_AVAILABLE' ($r.Status -eq 409 -and ($o.errorCode -in 'ALREADY_COMPLETED', 'NO_XP_AVAILABLE')) ("HTTP {0}; {1}" -f $r.Status, $o.errorCode)
            $r = Send-Jar 'POST' 'gamification/checkin' '{"latitude":10.7769,"longitude":106.7009,"accuracyMeters":10}' $j
            $o = $r.Body | ConvertFrom-Json
            Check '6.3 ngoai vung -> OUT_OF_RANGE + khoang cach' ($r.Status -eq 404 -and $o.errorCode -eq 'OUT_OF_RANGE' -and $o.errorMessage -match '\d+m from the nearest') ("HTTP {0}; {1}" -f $r.Status, $o.errorMessage)

            # 6.4
            $rec1 = Q "SELECT count(*) FROM checkin_records WHERE traveler_id='$devId';"
            $last = Q "SELECT checkpoint_id || ' xp=' || xp_awarded FROM checkin_records WHERE traveler_id='$devId' ORDER BY checkin_at DESC LIMIT 1;"
            Check '6.4 checkin_records co dong moi dung checkpoint' ([int]$rec1 -eq [int]$rec0 + 1 -and $last -eq ("{0} xp={1}" -f $a.id, $xpA)) ("truoc={0} sau={1}; moi nhat: {2}" -f $rec0, $rec1, $last)

            # 6.5 - 10 request song song tai checkpoint B (sau khi cua so rate limit reset)
            Wait-Window
            $xpBefore = Q "SELECT total_xp FROM user_gamification_profiles WHERE user_id='$devId';"
            $cookie = (($j.GetEnumerator() | ForEach-Object { "$($_.Key)=$($_.Value)" }) -join '; ')
            $tasks = 1..10 | ForEach-Object {
                $req = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Post, "$api/gamification/checkin")
                $req.Headers.TryAddWithoutValidation('Cookie', $cookie) | Out-Null
                $req.Content = New-Object System.Net.Http.StringContent($bodyB, [Text.Encoding]::UTF8, 'application/json')
                (Get-Http).SendAsync($req)
            }
            [System.Threading.Tasks.Task]::WaitAll([System.Threading.Tasks.Task[]]$tasks)
            $codes = $tasks | ForEach-Object { [int]$_.Result.StatusCode }
            $bodies = $tasks | ForEach-Object { $_.Result.Content.ReadAsStringAsync().GetAwaiter().GetResult() }
            $ok = ($codes | Where-Object { $_ -eq 200 }).Count
            $e500 = ($codes | Where-Object { $_ -ge 500 }).Count
            $xpAfter = Q "SELECT total_xp FROM user_gamification_profiles WHERE user_id='$devId';"
            $stampsB = Q "SELECT count(*) FROM user_stamps WHERE user_id='$devId' AND checkpoint_id='$($b.id)';"
            $recB = Q "SELECT count(*) FROM checkin_records WHERE traveler_id='$devId' AND checkpoint_id='$($b.id)';"
            $codesTxt = ($codes -join ',')
            $errTxt = (($bodies | ForEach-Object { if ($_ -match '"errorCode":"([A-Z_]+)"') { $Matches[1] } }) | Group-Object | ForEach-Object { "$($_.Name)x$($_.Count)" }) -join ' '
            Check '6.5 10 request song song -> DUNG 1 thanh cong, khong 500' ($ok -eq 1 -and $e500 -eq 0) ("codes: {0}; loi: {1}" -f $codesTxt, $errTxt)
            Check '6.5 XP chi tang MOT lan, 1 tem, 1 checkin_record' (([int]$xpAfter - [int]$xpBefore) -in 50, 150 -and $stampsB -eq '1' -and $recB -eq '1') ("xp {0} -> {1}; tem B={2}; record B={3}" -f $xpBefore, $xpAfter, $stampsB, $recB)
        }
        'task14b' {
            # F-026: tem cua phien an danh phai chuyen sang traveler cua tai khoan khi dang nhap
            function Q([string]$sql) { return (($sql | & docker exec -i vitale_db psql -U postgres -d vitale_db -tA) 2>&1 | Out-String).Trim() }
            $login = '{"email":"dev@vitale.vn","password":"DevPass123!"}'
            $jd = @{}
            $r = Send-Jar 'POST' 'auth/login' $login $jd
            Check 'dieu kien: login dev' ($r.Status -eq 200) ("HTTP {0}" -f $r.Status)
            $devId = ($r.Body | ConvertFrom-Json).user.id
            $r = Send-Jar 'GET' 'gamification/all-checkpoints' $null $jd
            $all = @(($r.Body | ConvertFrom-Json).checkpoints)
            $free = @($all | Where-Object { -not $_.isVisited } | Sort-Object name)
            $seen = @($all | Where-Object { $_.isVisited } | Sort-Object name)
            Check 'dieu kien: dev co >=1 checkpoint da ghe va >=1 chua ghe' ($free.Count -ge 1 -and $seen.Count -ge 1) ("chua ghe {0}, da ghe {1}" -f $free.Count, $seen.Count)
            if ($free.Count -lt 1 -or $seen.Count -lt 1) { throw 'SMOKE_ABORT' }
            $n = $free[0]; $d = $seen[0]
            $st0 = Q "SELECT stamps_unlocked FROM user_gamification_profiles WHERE user_id='$devId';"

            $j = @{}
            foreach ($cp in @($n, $d)) {
                $body = '{"latitude":' + $cp.latitude + ',"longitude":' + $cp.longitude + ',"accuracyMeters":5,"checkpointId":"' + $cp.id + '"}'
                $r = Send-Jar 'POST' 'gamification/checkin' $body $j
                Check ('an danh check-in tai ' + $cp.name) ($r.Status -eq 200) ("HTTP {0}" -f $r.Status)
            }
            $anonId = Q "SELECT user_id FROM user_stamps WHERE checkpoint_id='$($d.id)' AND user_id <> '$devId' ORDER BY unlocked_at DESC LIMIT 1;"

            $r = Send-Jar 'POST' 'auth/login' $login $j
            Check 'login tu phien an danh -> 200 (khong 500 vi FK)' ($r.Status -eq 200) ("HTTP {0}" -f $r.Status)
            $newMoved = Q "SELECT count(*) FROM user_stamps WHERE user_id='$devId' AND checkpoint_id='$($n.id)';"
            $st1 = Q "SELECT stamps_unlocked FROM user_gamification_profiles WHERE user_id='$devId';"
            Check 'tem moi chuyen sang dev, stamps_unlocked +1' ($newMoved -eq '1' -and [int]$st1 -eq [int]$st0 + 1) ("tem={0}; stamps_unlocked {1} -> {2}" -f $newMoved, $st0, $st1)
            $dupDev = Q "SELECT count(*) FROM user_stamps WHERE user_id='$devId' AND checkpoint_id='$($d.id)';"
            $dupAnon = Q "SELECT count(*) FROM user_stamps WHERE user_id='$anonId' AND checkpoint_id='$($d.id)';"
            Check 'tem trung checkpoint KHONG chuyen (giu o an danh)' ($dupDev -eq '1' -and $dupAnon -eq '1') ("dev={0}; an danh={1}" -f $dupDev, $dupAnon)
        }
        'restorepw' {
            # Khoi phuc mat khau dev@vitale.vn ve DevPass123! neu B7 cua task06 bo do giua chung
            $jR = @{}
            $r = Send-Jar 'POST' 'auth/login' '{"email":"dev@vitale.vn","password":"DevPass123!Tmp7"}' $jR
            Write-Host ("login bang mat khau tam: HTTP {0}; {1}; cookies: {2}" -f $r.Status, (($r.Body -replace '\s+',' ') -replace '"(token|jwt)":\s*"[^"]+"','"$1":"<an>"').Substring(0, [Math]::Min(200, $r.Body.Length)), ($jR.Keys -join ','))
            if ($r.Status -eq 200) {
                $r = Send-Jar 'POST' 'auth/change-password' '{"currentPassword":"DevPass123!Tmp7","newPassword":"DevPass123!"}' $jR
                Check 'restore: doi ve DevPass123!' ($r.Status -eq 200) ("HTTP {0}; {1}" -f $r.Status, ($r.Body -replace '\s+',' '))
            }
            $jV = @{}
            $r = Send-Jar 'POST' 'auth/login' '{"email":"dev@vitale.vn","password":"DevPass123!"}' $jV
            Check 'restore: login bang DevPass123!' ($r.Status -eq 200) ("HTTP {0}" -f $r.Status)
        }
        'task06' {
            $login = '{"email":"dev@vitale.vn","password":"DevPass123!"}'
            $short = { param($t) $t = ($t -replace '\s+', ' '); if ($t.Length -gt 160) { $t.Substring(0, 160) + '...' } else { $t } }

            # B1 - dang nhap
            $j1 = @{}
            $r = Send-Jar 'POST' 'auth/login' $login $j1
            $cj = Find-SetCookie $r 'vitale_jwt'
            $cr = Find-SetCookie $r 'vitale_refresh_token'
            Check 'B1 login 200 + 2 cookie dung Path' ($r.Status -eq 200 -and $cj -match '(?i)path=/(;|$)' -and $cr -match '(?i)path=/api/v1/auth(;|$)') ("HTTP {0}; refresh cookie attrs: {1}" -f $r.Status, (($cr -split ';' | Select-Object -Skip 1) -join ';'))
            $rt1 = $j1['vitale_refresh_token']
            $r0 = Send-Jar 'GET' 'auth/profile' $null $j1
            Write-Host ("       (doi chieu) /auth/profile ngay sau login: HTTP {0}; {1}" -f $r0.Status, (& $short $r0.Body))
            $allRaw = @($rt1)

            # B2 - refresh lan 1: 200 + refresh token MOI
            $r = Send-Jar 'POST' 'auth/refresh' $null $j1
            $rt2 = $j1['vitale_refresh_token']; $allRaw += $rt2
            Check 'B2 refresh #1 -> 200, refresh token doi' ($r.Status -eq 200 -and $rt2 -and $rt2 -ne $rt1) ("HTTP {0}" -f $r.Status)

            # access token moi dung duoc
            $r = Send-Jar 'GET' 'auth/profile' $null $j1
            Check 'B2b access token moi -> /auth/profile isRegistered=true' ($r.Status -eq 200 -and $r.Body -match '"isRegistered"\s*:\s*true') ("HTTP {0}; {1}" -f $r.Status, (& $short $r.Body))

            # B3 - refresh lan 2
            $r = Send-Jar 'POST' 'auth/refresh' $null $j1
            $allRaw += $j1['vitale_refresh_token']
            Check 'B3 refresh #2 -> 200' ($r.Status -eq 200) ("HTTP {0}" -f $r.Status)

            # B4 - token reuse
            $j2 = @{}
            Send-Jar 'POST' 'auth/login' $login $j2 | Out-Null
            $old = @{} + $j2
            $allRaw += $j2['vitale_refresh_token']
            $r = Send-Jar 'POST' 'auth/refresh' $null $j2
            $allRaw += $j2['vitale_refresh_token']
            Check 'B4a xoay vong -> 200' ($r.Status -eq 200) ("HTTP {0}" -f $r.Status)
            $r = Send-Jar 'POST' 'auth/refresh' $null $old
            Check 'B4b gui lai token CU -> 401 + Session revoked' ($r.Status -eq 401 -and $r.Body -match 'Session revoked for security reasons') ("HTTP {0}; {1}" -f $r.Status, (& $short $r.Body))
            $r = Send-Jar 'POST' 'auth/refresh' $null $j2
            Check 'B4c token MOI cung bi thu hoi -> 401' ($r.Status -eq 401) ("HTTP {0}" -f $r.Status)

            # B5 - logout thu hoi o server
            $j3 = @{}
            Send-Jar 'POST' 'auth/login' $login $j3 | Out-Null
            $before = @{} + $j3
            $allRaw += $j3['vitale_refresh_token']
            $r = Send-Jar 'POST' 'auth/logout' $null $j3
            $del = Find-SetCookie $r 'vitale_refresh_token'
            Check 'B5a logout 200 + xoa cookie refresh dung Path' ($r.Status -eq 200 -and $del -match 'expires=Thu, 01 Jan 1970' -and $del -match '(?i)path=/api/v1/auth(;|$)') ("HTTP {0}; {1}" -f $r.Status, $del)
            $r = Send-Jar 'POST' 'auth/refresh' $null $before
            Check 'B5b token truoc logout -> 401 (revoke trong DB)' ($r.Status -eq 401) ("HTTP {0}; {1}" -f $r.Status, (& $short $r.Body))

            # B6 - khong cookie
            $r = Send-Jar 'POST' 'auth/refresh' $null @{}
            Check 'B6 khong cookie -> 401 UNAUTHORIZED' ($r.Status -eq 401 -and $r.Body -match '"errorCode":"UNAUTHORIZED"') ("HTTP {0}" -f $r.Status)

            # B7 - doi mat khau => thu hoi moi phien cu, thiet bi hien tai van dang nhap (Buoc 3.8)
            # Tong so lan login trong task06 = 5 (B1, B4, B5, B7 x2) - dung bang gioi han 5/60s
            $jA = @{}; $rA = Send-Jar 'POST' 'auth/login' $login $jA
            $jB = @{}; $rB = Send-Jar 'POST' 'auth/login' $login $jB
            Check 'B7 dieu kien: 2 lan login -> 200' ($rA.Status -eq 200 -and $rB.Status -eq 200) ("HTTP {0} / {1}" -f $rA.Status, $rB.Status)
            $tmpPw = 'DevPass123!Tmp7'
            $r = Send-Jar 'POST' 'auth/change-password' ('{"currentPassword":"DevPass123!","newPassword":"' + $tmpPw + '"}') $jB
            Check 'B7a doi mat khau -> 200' ($r.Status -eq 200) ("HTTP {0}; {1}" -f $r.Status, (& $short $r.Body))
            if ($r.Status -eq 200) {
                $r = Send-Jar 'POST' 'auth/refresh' $null $jB
                Check 'B7b thiet bi vua doi mat khau van refresh duoc -> 200' ($r.Status -eq 200) ("HTTP {0}" -f $r.Status)
                $r = Send-Jar 'POST' 'auth/refresh' $null $jA
                Check 'B7c phien cu tren thiet bi khac -> 401' ($r.Status -eq 401) ("HTTP {0}; {1}" -f $r.Status, (& $short $r.Body))
                # tra mat khau ve cu bang CHINH phien B (khong login them: /auth/login gioi han 5 lan/60s)
                $r = Send-Jar 'POST' 'auth/change-password' ('{"currentPassword":"' + $tmpPw + '","newPassword":"DevPass123!"}') $jB
                Check 'B7d tra mat khau dev ve DevPass123!' ($r.Status -eq 200) ("HTTP {0}; {1}" -f $r.Status, (& $short $r.Body))
                if ($r.Status -ne 200) { Write-Host "  !!! MAT KHAU dev@vitale.vn DANG LA $tmpPw - DOI LAI TAY !!!" -ForegroundColor Red }
            }

            # 6.3 - DB
            Write-Host '--- 6.3 DB refresh_tokens (10 dong moi nhat) ---' -ForegroundColor Cyan
            $sql = "SELECT left(token_hash,12) AS hash, length(token_hash) AS len, created_at, revoked_at IS NOT NULL AS revoked, replaced_by_token_id IS NOT NULL AS has_successor FROM refresh_tokens ORDER BY created_at DESC LIMIT 10;"
            & docker exec vitale_db psql -U postgres -d vitale_db -c $sql | ForEach-Object { Write-Host "  $_" }
            $dup = (& docker exec vitale_db psql -U postgres -d vitale_db -tAc "SELECT count(*) FROM (SELECT token_hash FROM refresh_tokens GROUP BY token_hash HAVING count(*) > 1) d;").Trim()
            Check '6.3 khong co token_hash trung' ($dup -eq '0') "so nhom trung = $dup"
            $bad = (& docker exec vitale_db psql -U postgres -d vitale_db -tAc "SELECT count(*) FROM refresh_tokens WHERE token_hash !~ '^[0-9A-F]{64}$';").Trim()
            Check '6.3 moi token_hash la 64 hex in hoa' ($bad -eq '0') "so dong sai dinh dang = $bad"
            $inList = ($allRaw | Where-Object { $_ } | ForEach-Object { "'" + ($_ -replace "'", "''") + "'" }) -join ','
            $raw = (& docker exec vitale_db psql -U postgres -d vitale_db -tAc "SELECT count(*) FROM refresh_tokens WHERE token_hash IN ($inList);").Trim()
            Check '6.3 DB KHONG chua gia tri cookie tho' ($raw -eq '0') "so dong trung gia tri cookie = $raw"
            $chain = (& docker exec vitale_db psql -U postgres -d vitale_db -tAc "SELECT count(*) FROM refresh_tokens WHERE revoked_at IS NOT NULL AND replaced_by_token_id IS NOT NULL AND created_at > now() - interval '10 minutes';").Trim()
            Check '6.3 co dong cu revoked + has_successor (rotation)' ([int]$chain -ge 3) "so dong = $chain (ky vong >= 3: B2, B3, B4a)"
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

#Requires -Version 5.1
<#
.SYNOPSIS
    ViTale - kiem tra moi truong truoc khi chay docs/fix-plan.
.DESCRIPTION
    Chay:  .\scripts\check-env.ps1
    Khong cai gi, khong sua gi - chi bao cao.
#>

$ErrorActionPreference = 'Continue'
$repo = Split-Path -Parent $PSScriptRoot

$script:Fail = 0
$script:Warn = 0

function Report {
    param([string]$Name, [string]$Status, [string]$Detail, [string]$Fix = '')
    switch ($Status) {
        'OK'   { $c = 'Green';  $m = '  OK  ' }
        'WARN' { $c = 'Yellow'; $m = ' WARN '; $script:Warn++ }
        'FAIL' { $c = 'Red';    $m = ' FAIL '; $script:Fail++ }
    }
    Write-Host ("[{0}] {1,-22} {2}" -f $m, $Name, $Detail) -ForegroundColor $c
    if ($Fix -and $Status -ne 'OK') {
        Write-Host ("         -> {0}" -f $Fix) -ForegroundColor DarkGray
    }
}

function Get-Ver {
    param([string]$Exe, [string[]]$VerArgs)
    if (-not (Get-Command $Exe -ErrorAction SilentlyContinue)) { return $null }
    try { return (& $Exe @VerArgs 2>&1 | Out-String).Trim() } catch { return $null }
}

Write-Host ''
Write-Host '=== ViTale - kiem tra moi truong ===' -ForegroundColor Cyan
Write-Host ("Repo: {0}" -f $repo)
Write-Host ''

# -- .NET SDK ------------------------------------------------------------
$sdks = Get-Ver 'dotnet' @('--list-sdks')
if (-not $sdks) {
    Report '.NET SDK' 'FAIL' 'khong tim thay lenh dotnet' `
        'Cai .NET 10 SDK: https://dotnet.microsoft.com/download/dotnet/10.0'
} elseif ($sdks -match '(?m)^10\.') {
    $v = ([regex]::Match($sdks, '(?m)^(10\.\S+)')).Groups[1].Value
    Report '.NET SDK' 'OK' "$v"
} else {
    $have = ($sdks -split "`n" | ForEach-Object { ($_ -split ' ')[0] }) -join ', '
    Report '.NET SDK' 'FAIL' "can 10.x, dang co: $have" `
        'WebApi.csproj la net10.0 va repo khong co global.json'
}

# -- dotnet-ef -----------------------------------------------------------
$ef = Get-Ver 'dotnet' @('ef', '--version')
if (-not $ef -or $ef -match 'not (a recognized|found)|could not be found') {
    Report 'dotnet-ef' 'FAIL' 'chua cai' `
        'dotnet tool install --global dotnet-ef --version 9.0.6'
} else {
    $efv = ([regex]::Match($ef, '(\d+\.\d+\.\d+)')).Groups[1].Value
    if ($efv -like '9.0.*') {
        Report 'dotnet-ef' 'OK' $efv
    } else {
        Report 'dotnet-ef' 'WARN' "$efv (khuyen nghi 9.0.6)" `
            'dotnet tool update --global dotnet-ef --version 9.0.6'
    }
}

# -- Docker --------------------------------------------------------------
if (-not (Get-Command 'docker' -ErrorAction SilentlyContinue)) {
    Report 'Docker' 'FAIL' 'khong tim thay lenh docker' `
        'Cai Docker Desktop: https://www.docker.com/products/docker-desktop'
} else {
    $null = docker info 2>&1
    if ($LASTEXITCODE -eq 0) {
        $dv = (docker version --format '{{.Server.Version}}' 2>&1 | Out-String).Trim()
        Report 'Docker' 'OK' "daemon dang chay (server $dv)"
    } else {
        Report 'Docker' 'FAIL' 'da cai nhung daemon KHONG chay' `
            'Mo Docker Desktop va cho den khi bao Running'
    }
}

# -- Node / npm ----------------------------------------------------------
$node = Get-Ver 'node' @('--version')
if (-not $node) {
    Report 'Node.js' 'FAIL' 'khong tim thay' 'Cai Node 22 LTS: https://nodejs.org'
} else {
    $major = [int](($node -replace '^v','') -split '\.')[0]
    if ($major -ge 22)     { Report 'Node.js' 'OK'   $node }
    elseif ($major -ge 20) { Report 'Node.js' 'WARN' "$node (khuyen nghi 22 LTS)" '' }
    else                   { Report 'Node.js' 'FAIL' "$node qua cu, can >= 20" 'Cai Node 22 LTS' }
}

$npm = Get-Ver 'npm' @('--version')
if ($npm) { Report 'npm' 'OK' $npm } else { Report 'npm' 'FAIL' 'khong tim thay' 'Cai kem Node.js' }

# -- Git -----------------------------------------------------------------
$git = Get-Ver 'git' @('--version')
if ($git) { Report 'Git' 'OK' $git } else { Report 'Git' 'FAIL' 'khong tim thay' '' }

# -- PowerShell 7 (tuy chon) ---------------------------------------------
if (Get-Command 'pwsh' -ErrorAction SilentlyContinue) {
    Report 'PowerShell 7' 'OK' ((Get-Ver 'pwsh' @('--version')))
} else {
    Report 'PowerShell 7' 'WARN' "dang dung $($PSVersionTable.PSVersion) - TASK-09 can pwsh" `
        'winget install Microsoft.PowerShell'
}

# -- git-filter-repo (chi TASK-01) ---------------------------------------
$gfr = Get-Ver 'git-filter-repo' @('--version')
if ($gfr) {
    Report 'git-filter-repo' 'OK' $gfr
} else {
    Report 'git-filter-repo' 'WARN' 'chua cai (chi can cho TASK-01)' `
        'pip install git-filter-repo'
}

# -- node_modules --------------------------------------------------------
if (Test-Path (Join-Path $repo 'frontend\node_modules')) {
    Report 'frontend deps' 'OK' 'node_modules da co'
} else {
    Report 'frontend deps' 'WARN' 'chua cai' 'cd frontend; npm install'
}

# -- Playwright browsers (chi TASK-20) -----------------------------------
$pwCache = Join-Path $env:LOCALAPPDATA 'ms-playwright'
if (Test-Path $pwCache) {
    $n = (Get-ChildItem $pwCache -Directory -ErrorAction SilentlyContinue).Count
    Report 'Playwright browsers' 'OK' "$n trinh duyet trong cache"
} else {
    Report 'Playwright browsers' 'WARN' 'chua tai (chi can cho TASK-20)' `
        'cd frontend; npx playwright install'
}

# -- .env ----------------------------------------------------------------
$envPath = Join-Path $repo '.env'
if (-not (Test-Path $envPath)) {
    Report '.env' 'FAIL' 'khong ton tai' 'Copy .env.example thanh .env roi dien gia tri that'
} else {
    $envText = Get-Content $envPath -Raw

    foreach ($key in @('DB_CONNECTION_STRING', 'JWT_SECRET')) {
        $m = [regex]::Match($envText, "(?m)^\s*$key\s*=\s*(.*)$")
        if (-not $m.Success -or [string]::IsNullOrWhiteSpace($m.Groups[1].Value)) {
            Report ".env $key" 'FAIL' 'thieu hoac rong' "Them $key vao .env"
        } else {
            $val = $m.Groups[1].Value.Trim()
            if ($val -match '^(CHANGE|your_|<)' ) {
                Report ".env $key" 'FAIL' 'con la placeholder' 'Dien gia tri that'
            } elseif ($key -eq 'JWT_SECRET' -and $val.Length -lt 32) {
                Report ".env $key" 'FAIL' "chi $($val.Length) ky tu, can >= 32" `
                    '[Convert]::ToBase64String((1..48 | % { Get-Random -Max 256 }))'
            } else {
                Report ".env $key" 'OK' "co gia tri ($($val.Length) ky tu)"
            }
        }
    }

    # -- Nha cung cap AI: can IT NHAT MOT --------------------------------
    function Get-EnvVal([string]$t, [string]$k) {
        $m = [regex]::Match($t, "(?m)^\s*$k\s*=\s*(.*)$")
        if (-not $m.Success) { return $null }
        $v = $m.Groups[1].Value.Trim()
        if ([string]::IsNullOrWhiteSpace($v)) { return $null }
        if ($v -match '^(CHANGE|your_|<)') { return $null }
        return $v
    }

    $groq    = Get-EnvVal $envText 'GROQ_API_KEYS'
    $minimax = Get-EnvVal $envText 'MINIMAX_API_KEY'

    if (-not $groq -and -not $minimax) {
        Report 'AI provider' 'FAIL' 'khong co GROQ_API_KEYS lan MINIMAX_API_KEY' `
            'API se nem "No chat providers configured" khi khoi dong'
    } else {
        $which = @()
        if ($minimax) { $which += 'MiniMax' }
        if ($groq)    { $which += 'Groq' }
        Report 'AI provider' 'OK' ($which -join ' + ')
    }

    if ($minimax) {
        $mbase = Get-EnvVal $envText 'MINIMAX_BASE_URL'
        if (-not $mbase) {
            Report 'MINIMAX_BASE_URL' 'WARN' 'chua dat - se dung mac dinh trong code' `
                'Dat MINIMAX_BASE_URL=https://api.minimax.io/v1'
        } elseif ($mbase -match 'minimax\.chat') {
            Report 'MINIMAX_BASE_URL' 'FAIL' "host cu: $mbase" `
                'Doi thanh https://api.minimax.io/v1'
        } elseif ($mbase -notmatch '/v1/?$') {
            Report 'MINIMAX_BASE_URL' 'FAIL' "phai ket thuc bang /v1 - dang la: $mbase" `
                'Vi du dung: https://api.minimax.io/v1'
        } else {
            Report 'MINIMAX_BASE_URL' 'OK' $mbase
        }

        $mmodel = Get-EnvVal $envText 'MINIMAX_MODEL'
        if ($mmodel -and $mmodel -match 'Text-01') {
            Report 'MINIMAX_MODEL' 'FAIL' "$mmodel da ngung ho tro" `
                'Dung MiniMax-M2.5 (hoac M2 / M2.1 / M2.7 / M3)'
        } elseif ($mmodel) {
            Report 'MINIMAX_MODEL' 'OK' $mmodel
        } else {
            Report 'MINIMAX_MODEL' 'WARN' 'chua dat - se dung mac dinh trong code' ''
        }

        # Loi lap /v1 trong MiniMaxChatProvider - TASK-00
        $provider = Join-Path $repo 'backend\Infrastructure\Services\Providers\MiniMaxChatProvider.cs'
        if (Test-Path $provider) {
            if ((Get-Content $provider -Raw) -match 'PostAsync\("v1/chat/completions"') {
                Report 'TASK-00 (MiniMax)' 'FAIL' 'provider con loi lap /v1 -> moi request se 404' `
                    'Lam docs/fix-plan/TASK-00-minimax-provider.md truoc khi test chat'
            } else {
                Report 'TASK-00 (MiniMax)' 'OK' 'duong dan da duoc sua'
            }
        }
    }

    $hmac = [regex]::Match($envText, '(?m)^\s*DOLL_TOKEN_HMAC_SECRET\s*=\s*(.*)$')
    if (-not $hmac.Success -or [string]::IsNullOrWhiteSpace($hmac.Groups[1].Value)) {
        Report '.env DOLL_TOKEN_HMAC' 'WARN' 'chua co (TASK-22 se bat buoc)' `
            'Them DOLL_TOKEN_HMAC_SECRET >= 32 ky tu'
    } else {
        Report '.env DOLL_TOKEN_HMAC' 'OK' 'co gia tri'
    }

    # Canh bao secret da lo cong khai
    if ($envText -match 'gsk_2KQKNCMHMgsQlRbYWeB0WGdyb3FY') {
        Report 'SECRET DA LO' 'FAIL' 'GROQ key cu (da cong khai tren GitHub) van trong .env' `
            'Lam TASK-01: revoke key cu, thay bang key moi'
    }
    if ($envText -match 'qtroxjwm') {
        Report 'SECRET DA LO' 'FAIL' 'SMTP password cu (da cong khai) van trong .env' `
            'Lam TASK-01: thu hoi App Password, tao cai moi'
    }
}

# -- backend\WebApi\.env - file `dotnet run` THAT SU nap -----------------
# Program.cs goi DotNetEnv.Env.Load() -> doc .env o THU MUC HIEN TAI cua app
# (backend\WebApi khi chay `dotnet run --project WebApi`). File .env o goc repo
# chi duoc docker-compose dung.
$appEnv = Join-Path $repo 'backend\WebApi\.env'
if (-not (Test-Path $appEnv)) {
    Report 'WebApi\.env' 'WARN' 'khong ton tai - dotnet run se thieu bien moi truong' `
        'Tao backend\WebApi\.env (cung dinh dang .env.example)'
} else {
    $appText = Get-Content $appEnv -Raw
    function Get-AppVal([string]$k) {
        $m = [regex]::Match($appText, "(?m)^\s*$k\s*=\s*(.*)$")
        if (-not $m.Success) { return $null }
        $v = $m.Groups[1].Value.Trim()
        if ([string]::IsNullOrWhiteSpace($v) -or $v -match '^(CHANGE|your_|<)') { return $null }
        return $v
    }
    $aGroq = Get-AppVal 'GROQ_API_KEYS'
    $aMini = Get-AppVal 'MINIMAX_API_KEY'

    if (-not $aGroq -and -not $aMini) {
        Report 'WebApi\.env AI' 'FAIL' 'khong co provider nao' 'Them MINIMAX_API_KEY'
    } elseif ($aGroq -and $aMini) {
        Report 'WebApi\.env AI' 'WARN' 'co CA Groq lan MiniMax - Groq duoc thu TRUOC, MiniMax chi du phong' `
            'Muon dung MiniMax: comment 3 dong GROQ_* trong backend\WebApi\.env'
    } elseif ($aMini) {
        Report 'WebApi\.env AI' 'OK' 'chi MiniMax'
    } else {
        Report 'WebApi\.env AI' 'OK' 'chi Groq'
    }

    $aBase = Get-AppVal 'MINIMAX_BASE_URL'
    if ($aMini -and $aBase -and ($aBase -match 'minimax\.chat' -or $aBase -notmatch '/v1/?$')) {
        Report 'WebApi\.env URL' 'FAIL' "MINIMAX_BASE_URL sai: $aBase" 'Dung https://api.minimax.io/v1'
    }
    $aModel = Get-AppVal 'MINIMAX_MODEL'
    if ($aMini -and $aModel -and $aModel -match 'Text-01') {
        Report 'WebApi\.env model' 'FAIL' "$aModel da ngung" 'Dung MiniMax-M2.5'
    }
    if (-not (Get-AppVal 'DOLL_TOKEN_HMAC_SECRET')) {
        Report 'WebApi\.env HMAC' 'WARN' 'thieu DOLL_TOKEN_HMAC_SECRET (TASK-22 se bat buoc)' ''
    }
    if ($appText -match 'gsk_2KQKNCMHMgsQlRbYWeB0WGdyb3FY') {
        Report 'SECRET DA LO' 'FAIL' 'GROQ key cu (cong khai tren GitHub) van nam trong backend\WebApi\.env' `
            'Revoke o console Groq (TASK-01), roi xoa/comment dong nay'
    }
    if ($appText -match 'qtroxjwm') {
        Report 'SECRET DA LO' 'FAIL' 'SMTP password cu van nam trong backend\WebApi\.env' `
            'Thu hoi App Password (TASK-01), thay bang cai moi'
    }
}

# -- .env khong duoc track boi git ---------------------------------------
Push-Location $repo
$tracked = git ls-files .env 2>&1 | Out-String
Pop-Location
if ($tracked.Trim()) {
    Report '.env trong git' 'FAIL' '.env DANG bi git track' 'git rm --cached .env'
} else {
    Report '.env trong git' 'OK' 'khong bi track'
}

# -- Tong ket ------------------------------------------------------------
Write-Host ''
if ($script:Fail -gt 0) {
    Write-Host ("KET QUA: {0} loi, {1} canh bao - xu ly cac muc FAIL truoc khi bat dau." -f $script:Fail, $script:Warn) -ForegroundColor Red
    exit 1
} elseif ($script:Warn -gt 0) {
    Write-Host ("KET QUA: 0 loi, {0} canh bao - co the bat dau; xem lai cac muc WARN khi toi TASK lien quan." -f $script:Warn) -ForegroundColor Yellow
    exit 0
} else {
    Write-Host 'KET QUA: moi thu san sang.' -ForegroundColor Green
    exit 0
}

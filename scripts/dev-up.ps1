#Requires -Version 5.1
<#
.SYNOPSIS
    ViTale - dung moi truong dev.
.DESCRIPTION
    .\scripts\dev-up.ps1          # chi database (khuyen nghi: chay api/web o cua so rieng)
    .\scripts\dev-up.ps1 -All     # database + api + web bang docker compose
    .\scripts\dev-up.ps1 -Down    # dung tat ca
    .\scripts\dev-up.ps1 -Reset   # XOA SACH volume DB roi dung lai
#>

param(
    [switch]$All,
    [switch]$Down,
    [switch]$Reset
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
Push-Location $repo

try {
    $null = docker info 2>&1
    if ($LASTEXITCODE -ne 0) {
        Write-Host 'Docker daemon khong chay. Mo Docker Desktop truoc.' -ForegroundColor Red
        exit 1
    }

    if ($Down) {
        docker compose down
        Write-Host 'Da dung.' -ForegroundColor Green
        exit 0
    }

    if ($Reset) {
        Write-Host 'CANH BAO: se XOA toan bo du lieu trong volume DB.' -ForegroundColor Yellow
        $ans = Read-Host 'Go "xoa" de xac nhan'
        if ($ans -ne 'xoa') { Write-Host 'Huy.' ; exit 0 }
        docker compose down -v
    }

    if ($All) {
        docker compose up -d
    } else {
        docker compose up -d db
    }

    Write-Host 'Cho database healthy...' -NoNewline
    $ok = $false
    for ($i = 0; $i -lt 40; $i++) {
        Start-Sleep -Seconds 2
        $state = (docker inspect --format '{{.State.Health.Status}}' vitale_db 2>&1 | Out-String).Trim()
        if ($state -eq 'healthy') { $ok = $true; break }
        Write-Host '.' -NoNewline
    }
    Write-Host ''

    if (-not $ok) {
        Write-Host 'Database KHONG healthy sau 80s. Xem: docker compose logs db' -ForegroundColor Red
        exit 1
    }
    Write-Host 'Database: healthy' -ForegroundColor Green

    if ($All) {
        docker compose ps
        Write-Host ''
        Write-Host 'API : http://localhost:5000/health'
        Write-Host 'Web : http://localhost:3000'
    } else {
        Write-Host ''
        Write-Host 'Tiep theo, moi cai o mot cua so rieng:' -ForegroundColor Cyan
        Write-Host '  cd backend;  dotnet run --project WebApi'
        Write-Host '  cd frontend; npm run dev'
    }
}
finally { Pop-Location }

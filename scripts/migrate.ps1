#!/usr/bin/env pwsh
# ViTale - ap dung EF Core migration nhu MOT BUOC RIENG, khong nam trong app startup.
#
# Dung:
#   .\scripts\migrate.ps1                 # ap dung migration
#   .\scripts\migrate.ps1 -DryRun         # chi in SQL, khong chay
#   .\scripts\migrate.ps1 -ListPending    # liet ke migration con thieu

param(
    [switch]$DryRun,
    [switch]$ListPending
)

$ErrorActionPreference = "Stop"
$backend = (Resolve-Path (Join-Path $PSScriptRoot "..\backend")).Path

Push-Location $backend
try {
    if (-not (Get-Command dotnet-ef -ErrorAction SilentlyContinue)) {
        Write-Host "Installing dotnet-ef 9.0.6..." -ForegroundColor Yellow
        dotnet tool install --global dotnet-ef --version 9.0.6
    }

    if ($ListPending) {
        dotnet ef migrations list --project Infrastructure --startup-project WebApi
        exit 0
    }

    if ($DryRun) {
        $out = Join-Path $backend "migration-preview.sql"
        Write-Host "Generating idempotent SQL to $out ..." -ForegroundColor Cyan
        dotnet ef migrations script --idempotent `
            --project Infrastructure --startup-project WebApi -o $out
        Write-Host "Review the file before applying. Nothing was changed." -ForegroundColor Green
        exit 0
    }

    Write-Host "Applying EF Core migrations..." -ForegroundColor Cyan
    dotnet ef database update --project Infrastructure --startup-project WebApi
    Write-Host "Migrations applied successfully." -ForegroundColor Green
}
finally {
    Pop-Location
}

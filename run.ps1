#!/usr/bin/env pwsh
# Single command to start the entire FitX stack.
# Builds the solution and runs FitX.Api, which hosts the Blazor UI, API, and DB context.

$ErrorActionPreference = "Stop"

Push-Location $PSScriptRoot
try {
    Write-Host "[FitX] Building..." -ForegroundColor Cyan
    dotnet build -c Debug -nologo --verbosity quiet
    if ($LASTEXITCODE -ne 0) { throw "Build failed" }

    Write-Host "[FitX] Starting API + Blazor on https://localhost:7100 ..." -ForegroundColor Green
    dotnet run --project src/FitX.Api --no-build --launch-profile FitX.Api
}
finally {
    Pop-Location
}

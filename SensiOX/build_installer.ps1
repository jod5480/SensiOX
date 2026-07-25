# ==========================================
# SensiOX Package & Installer Script
# ==========================================

Param(
    [string]$OutputDir = ".\BuildOutput"
)

Write-Host "⚡ Packaging SensiOX Solution..." -ForegroundColor Green

If (-Not (Test-Path $OutputDir)) {
    New-Item -ItemType Directory -Path $OutputDir | Out-Null
}

If (Test-Path ".\SensiOX.exe") {
    Copy-Item ".\SensiOX.exe" $OutputDir -Force
    Write-Host "Copied SensiOX.exe to $OutputDir" -ForegroundColor Cyan
}

If (Test-Path ".\SensiOXEngine.dll") {
    Copy-Item ".\SensiOXEngine.dll" $OutputDir -Force
    Write-Host "Copied SensiOXEngine.dll to $OutputDir" -ForegroundColor Cyan
}

Write-Host "Package completed! Target output directory: $OutputDir" -ForegroundColor Green

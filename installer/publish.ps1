# Script PowerShell de publication autonome pour Windows
# Usage: ./publish.ps1

$ErrorActionPreference = "Stop"

Write-Host "Publication de Parc Auto Manager (self-contained win-x64)..." -ForegroundColor Green

cd ..\ParcAutoManager.Web

dotnet publish -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=false `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -o ..\publish

if ($LASTEXITCODE -eq 0) {
    Write-Host "Publication réussie ! Dossier: ..\publish" -ForegroundColor Green
    Write-Host "Pour créer l'installateur .exe, compilez installer/ParcAutoManager.iss avec Inno Setup." -ForegroundColor Cyan
} else {
    Write-Host "Erreur lors de la publication." -ForegroundColor Red
    exit $LASTEXITCODE
}

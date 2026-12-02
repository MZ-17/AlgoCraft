<#
  publier-application.ps1 — fabrique l'archive téléchargeable d'AlgoCraft
  ---------------------------------------------------------------------------
  À lancer depuis le dossier de la solution (là où se trouve « AlgoCraft version 2.0.sln ») :
      powershell -ExecutionPolicy Bypass -File .\publier-application.ps1

  1. Publie l'application en version autonome Windows 64 bits (.NET 8 inclus, aucun prérequis).
  2. Compresse le résultat en AlgoCraft-<version>-win-x64.zip.
  3. Copie l'archive dans site-web\telechargements\ (le site la propose au téléchargement).
#>
param(
    [string]$Version = "5.0",
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"
$racine  = Split-Path -Parent $MyInvocation.MyCommand.Path
$projet  = Join-Path $racine "AlgoCraft version 2.0\algocraft.csproj"
$sortie  = Join-Path $racine "publication\AlgoCraft-$Version"
$archive = Join-Path $racine "publication\AlgoCraft-$Version-win-x64.zip"
$site    = Join-Path $racine "site-web\telechargements"

if (-not (Test-Path $projet)) { throw "Projet introuvable : $projet" }

Write-Host "▶ Publication de AlgoCraft $Version ($Configuration, win-x64, autonome)…" -ForegroundColor Cyan
if (Test-Path $sortie) { Remove-Item $sortie -Recurse -Force }
dotnet publish $projet -c $Configuration -r win-x64 --self-contained true `
    -p:PublishSingleFile=false -p:DebugType=None -p:Version=$Version -o $sortie
if ($LASTEXITCODE -ne 0) { throw "dotnet publish a échoué (code $LASTEXITCODE)." }

if (-not (Test-Path (Join-Path $sortie "Docs\manuel.html"))) {
    Write-Warning "Le manuel (Docs\manuel.html) n'a pas été copié : vérifiez algocraft.csproj."
}

Write-Host "▶ Compression…" -ForegroundColor Cyan
if (Test-Path $archive) { Remove-Item $archive -Force }
Compress-Archive -Path (Join-Path $sortie "*") -DestinationPath $archive -CompressionLevel Optimal

if (Test-Path (Split-Path $site -Parent)) {
    New-Item -ItemType Directory -Force -Path $site | Out-Null
    Copy-Item $archive $site -Force
    Write-Host "✓ Archive copiée dans site-web\telechargements\" -ForegroundColor Green
}

$taille = "{0:N1} Mo" -f ((Get-Item $archive).Length / 1MB)
$hash = (Get-FileHash $archive -Algorithm SHA256).Hash
Write-Host ""
Write-Host "✓ Terminé : $archive ($taille)" -ForegroundColor Green
Write-Host "  SHA-256 : $hash"
if ((Get-Item $archive).Length -gt 100MB) {
    Write-Warning "Archive volumineuse : préférez une « Release » GitHub et mettez son lien dans site-web\js\config.js."
}

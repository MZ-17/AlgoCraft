# AlgoCraft — application de la migration .NET 8 (étape 2)
# Usage : clic droit > « Exécuter avec PowerShell », ou dans un terminal :
#   powershell -ExecutionPolicy Bypass -File ".\_migration_net8\appliquer-migration-net8.ps1"
# Fermez Visual Studio avant de lancer ce script.

$ErrorActionPreference = 'Stop'
$migration = Split-Path -Parent $MyInvocation.MyCommand.Path
$racine    = Split-Path -Parent $migration
Set-Location $racine
Write-Host "Dossier du projet : $racine" -ForegroundColor Cyan

if (Get-Process devenv -ErrorAction SilentlyContinue) {
    Write-Host "Visual Studio est ouvert : fermez-le puis relancez le script." -ForegroundColor Red
    exit 1
}

# 1. Filet de sécurité : commit Git de l'état actuel AVANT toute modification
$git = Get-Command git -ErrorAction SilentlyContinue
if ($git) {
    git add -A
    git commit -m "Etat d'origine avant migration .NET 8 (sauvegarde)" --allow-empty | Out-Host
    Write-Host "OK  Sauvegarde Git créée (git log pour la voir)." -ForegroundColor Green
} else {
    $zip = Join-Path $racine ("_sauvegarde_avant_net8_" + (Get-Date -Format 'yyyyMMdd_HHmm') + ".zip")
    $aSauver = Get-ChildItem $racine -Recurse -File -Include *.csproj,*.sln,*.config,*.cs |
               Where-Object { $_.FullName -notmatch '\\(bin|obj|packages|\.vs|_migration_net8)\\' }
    Compress-Archive -Path $aSauver.FullName -DestinationPath $zip
    Write-Host "Git introuvable : sauvegarde des fichiers modifiés dans $zip" -ForegroundColor Yellow
}

# 2. Copie des fichiers migrés (projets SDK, solution, sources corrigées)
Get-ChildItem $migration -Recurse -File |
  Where-Object { $_.Name -notin @('appliquer-migration-net8.ps1') } |
  ForEach-Object {
    $relatif = $_.FullName.Substring($migration.Length + 1)
    $cible   = Join-Path $racine $relatif
    New-Item -ItemType Directory -Force -Path (Split-Path $cible) | Out-Null
    Copy-Item $_.FullName $cible -Force
    Write-Host "  copié  $relatif"
  }

# 3. Nettoyage de ce qui appartient à l'ancien format
$projets = 'AlgoCraft version 2.0','A_propos','AST','BaseInterpreter','BLL','Compilation','DAL',
           'DatabaseInstaller','Models','Regles','services','AlgoCraft.Uninstaller','Test_algocraft'
foreach ($p in $projets) {
    foreach ($f in 'packages.config', 'bin', 'obj', '.vs') {
        $chemin = Join-Path (Join-Path $racine $p) $f
        if (Test-Path $chemin) { Remove-Item $chemin -Recurse -Force; Write-Host "  supprimé $p\$f" }
    }
}
foreach ($f in 'packages', '.vs', 'UpgradeLog.htm', 'UpgradeLog2.htm', 'Backup') {
    $chemin = Join-Path $racine $f
    if (Test-Path $chemin) { Remove-Item $chemin -Recurse -Force; Write-Host "  supprimé $f" }
}

# 4. Commit de la migration
if ($git) {
    git add -A
    git commit -m "Etape 2 : migration vers .NET 8 (projets SDK, PackageReference, Microsoft.Data.SqlClient, MSTest v3)" | Out-Host
}

Write-Host ""
Write-Host "Migration appliquée. Ouvrez « AlgoCraft version 2.0.sln » dans Visual Studio 2022 (17.8 ou plus récent)." -ForegroundColor Green
Write-Host "Vous pouvez supprimer le dossier _migration_net8 une fois la compilation vérifiée."

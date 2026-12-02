# AlgoCraft — étape 5 : suppression du code mort de l'application.
# Ces fichiers ne sont plus compilés (voir <Compile Remove> dans algocraft.csproj) : l'application fonctionne sans eux.
# Le script les liste, demande confirmation, puis les supprime. Git permet de les récupérer (git checkout -- <fichier>).
# Utilisation : clic droit > Exécuter avec PowerShell, ou depuis la racine de la solution :
#   powershell -ExecutionPolicy Bypass -File .\supprimer-code-mort.ps1

$racine = Join-Path $PSScriptRoot "AlgoCraft version 2.0"
$fichiers = @(
    "EvaluateurExpression.cs",   # évaluateur d'expressions de l'ancien interpréteur v2 (remplacé par AlgoCraft.Core)
    "Variable.cs",               # modèle de variable de l'ancien interpréteur
    "Fonction.cs",               # modèle de fonction de l'ancien interpréteur
    "Procedure.cs",              # modèle de procédure de l'ancien interpréteur
    "Structure.cs",              # modèle de structure de l'ancien interpréteur
    "ExecutionContext.cs",       # contexte d'exécution de l'ancien interpréteur
    "SyntaxException.cs",        # exception de l'ancien interpréteur (remplacée par ErreurAlgo)
    "AlgoCraftException.cs",     # exception de l'ancien interpréteur (remplacée par ErreurAlgo / ErreurExecution)
    "Algo.cs",                   # classe vide
    "IInputReader.cs",           # interfaces d'E/S jamais implémentées (remplacées par IEntreeSortie du cœur)
    "IOutputWriter.cs",
    "IErrorWriter.cs",
    "FormIntro.cs",              # fenêtre jamais ouverte (l'écran d'accueil est SplashForm)
    "FormIntro.Designer.cs",
    "FormIntro.resx",
    "Storage.cs"                 # doublon jamais compilé de algocraft_DAL\Storage.cs
)

$presents = $fichiers | ForEach-Object { Join-Path $racine $_ } | Where-Object { Test-Path $_ }
if ($presents.Count -eq 0) { Write-Host "Rien à supprimer : le code mort a déjà été retiré." -ForegroundColor Green; exit 0 }

Write-Host "Fichiers qui vont être supprimés :" -ForegroundColor Cyan
$presents | ForEach-Object { Write-Host "  - $_" }
$reponse = Read-Host "Confirmer la suppression ? (o/N)"
if ($reponse -notmatch '^[oOyY]') { Write-Host "Annulé, aucun fichier supprimé."; exit 0 }

$presents | ForEach-Object { Remove-Item $_ -Force; Write-Host "Supprimé : $_" -ForegroundColor Yellow }
Write-Host "Terminé. Recompilez la solution (Ctrl+Maj+B) pour vérifier." -ForegroundColor Green

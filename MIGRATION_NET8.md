# AlgoCraft — Étape 2 : migration vers .NET 8 (Visual Studio 2022)

Décisions validées le 3 novembre 2026 : **.NET 8 + VS 2022**, **réécriture du cœur sur un AST** (étape 3), **LocalDB conservée** pour les suggestions, **Scintilla5.NET** pour l'éditeur (étape 4).

> ⚠️ **.NET 8 n'est plus supporté par Microsoft à partir du 10 novembre 2026.** Le passage ultérieur à .NET 10 se fera presque sans effort, car les projets sont maintenant au format SDK : il suffira de remplacer `net8.0` par `net10.0` dans les `.csproj`, puis d'ouvrir la solution avec Visual Studio 2026.

> ⚠️ **Code non compilé de mon côté** : mon environnement n'a pas de SDK .NET. Si VS signale des erreurs, copie-moi la liste depuis la fenêtre *Liste d'erreurs* et je les corrige.

## 1. Appliquer la migration

1. Ferme Visual Studio.
2. Dans l'Explorateur Windows, ouvre `D:\AlgoCraft version 2.19\_migration_net8\`.
3. Fais un clic droit sur `appliquer-migration-net8.ps1`, puis **Exécuter avec PowerShell**.
   Si Windows bloque le script, lance-le depuis un terminal ouvert dans le dossier du projet :
   ```powershell
   powershell -ExecutionPolicy Bypass -File ".\_migration_net8\appliquer-migration-net8.ps1"
   ```
   Le script :
   - **commence par un commit Git de l'état actuel** (ou crée un `.zip` de sauvegarde si Git n'est pas installé) ;
   - copie les nouveaux fichiers ;
   - supprime les `packages.config`, `packages\`, `bin\`, `obj\`, `.vs\` et `UpgradeLog*.htm` ;
   - fait un second commit « Étape 2 ».

   Pour revenir en arrière : `git reset --hard HEAD~1`.

## 2. Ouvrir, compiler, lancer dans VS 2022

Prérequis : **Visual Studio 2022 17.8 ou plus récent** avec la charge de travail **« Développement .NET Desktop »**. Elle installe le SDK .NET 8 et **SQL Server Express LocalDB**.

1. Ouvre `AlgoCraft version 2.0.sln`.
2. Attends la fin de la restauration NuGet (barre d'état en bas). Elle est automatique.
3. Fais un clic droit sur le projet **algocraft**, puis **Définir comme projet de démarrage**.
4. **Générer > Régénérer la solution** (Ctrl+Maj+B).
5. **F5** pour lancer.
6. Pour les tests : **Test > Explorateur de tests > Exécuter tout**.

En ligne de commande, si tu préfères :
```powershell
dotnet build "AlgoCraft version 2.0.sln"
dotnet test  "Test_algocraft\Test_algocraft.csproj"
dotnet run --project "AlgoCraft version 2.0\algocraft.csproj"
```

Pour l'installateur MSI : ouvre `AlgoCraft.Installateur.sln`, après avoir installé l'extension **Microsoft Visual Studio Installer Projects 2022** (menu *Extensions > Gérer les extensions*). Ce projet n'est plus dans la solution principale, ce qui était la cause du message d'erreur à l'ouverture.

## 3. Fichiers modifiés et pourquoi

| Fichier | Modification | Raison |
|---|---|---|
| `AlgoCraft version 2.0.sln` | Format VS 2022 ; **`AlgoCraftSetup.vdproj` retiré** (le fichier reste sur le disque) | C'était la cause de l'erreur à l'ouverture (projet *Installer* sans extension) |
| `AlgoCraft.Installateur.sln` (**nouveau**) | Solution complète **+** le `.vdproj` | Garder la possibilité de produire le MSI |
| `Directory.Build.props` (**nouveau**) | Réglages communs : C# récent, `GenerateAssemblyInfo=false`, `RestoreProjectStyle=PackageReference` | Évite de dupliquer les réglages et garde les `AssemblyInfo.cs` existants |
| Les 13 `.csproj` | Format SDK, `net8.0` ou `net8.0-windows`, `PackageReference` | L'ancien format (ToolsVersion 14, `packages.config`) n'est pas pris en charge par .NET 8 |
| — | **Imports `NUnit.props` et cibles `EnsureNuGetPackageBuildImports` supprimés** dans 11 projets | Ils faisaient échouer la compilation sans dossier `packages\` ; NUnit n'était utilisé nulle part |
| — | ClickOnce, *bootstrapper* 4.5.2, chemins `C:\Users\ALPHA Z\…` et `\\MasterZ17\…` supprimés de `algocraft.csproj` | Spécifiques à une machine, sans objet en .NET 8 |
| — | `Storage.cs` (doublon) et `Compilation\PseudoCode\*` explicitement exclus de la compilation | Le format SDK compile tout le dossier ; ces fichiers n'étaient pas compilés avant |
| `Test_algocraft.csproj` | MSTest v1 (GAC) + NUnit → **MSTest v3** (NuGet), cible `net8.0-windows` au lieu de 4.8.1 | Le code des tests est écrit en MSTest ; la référence GAC n'existe pas dans VS 2022 |
| `AlgoCraft.Uninstaller.csproj` | `Exe` → `WinExe` | Supprime la console noire affichée derrière la fenêtre |
| `DAL/SuggestionDAL.cs`, `DatabaseInstaller/Program.cs` | `System.Data.SqlClient` → `Microsoft.Data.SqlClient` 5.2.2 | `System.Data.SqlClient` n'est plus inclus dans .NET ; l'API est identique |
| `AlgoCraft version 2.0/App.config` | `Encrypt=False` dans la chaîne LocalDB ; `providerName` mis à jour ; sections `<startup>` et `<runtime>` retirées | Microsoft.Data.SqlClient chiffre par défaut (erreur de certificat en local) ; ces sections sont propres à .NET Framework |
| Autres `App.config` | Sections `<startup>`/`<runtime>` retirées | Même raison |
| `AlgoCraft version 2.0/MainForm.cs` | Suppression du champ `SqlConnection cnx` et de `using System.Data.SqlClient` | Champ jamais utilisé, qui pouvait **faire planter la création de la fenêtre** si la chaîne de connexion manquait |
| `AlgoCraft version 2.0/FormPartage.cs` | `Process.Start(url)` → `OuvrirDansNavigateur(url)` (`UseShellExecute = true`) | En .NET 8, `Process.Start(url)` ne lance plus le navigateur : WhatsApp, Telegram et Gmail ne s'ouvraient plus |
| `AlgoCraft version 2.0/Program.cs` | `Application.SetDefaultFont(Microsoft Sans Serif 8,25)` ; nouveau chemin de recherche `..\..\..\..\DAL` | La police par défaut a changé en .NET (risque de débordement des fenêtres) ; le dossier de sortie a gagné un niveau (`bin\Debug\net8.0-windows`) |

**Aucune fonctionnalité n'a été supprimée.** Aucun fichier source n'a été effacé : seuls les fichiers liés à l'ancien format de projet le sont (`packages.config`, `packages\`, `bin\`, `obj\`, `.vs\`, `UpgradeLog*.htm`).

## 4. Points à surveiller à la première compilation

- **iTextSharp 5.5.13.5** n'existe qu'en version .NET Framework : un avertissement `NU1701` est attendu (il est masqué) et l'export PDF doit fonctionner. **À tester : Fichier > Exporter en PDF.** S'il échoue, le remplacement par PdfSharp (licence MIT) est prévu de toute façon (licence AGPL, point M9 de l'audit).
- **Ressources** : les fenêtres contiennent des images sérialisées. Le paquet `System.Resources.Extensions` est ajouté pour que la compilation fonctionne aussi bien dans VS qu'avec `dotnet build`.
- **Concepteur WinForms** : en .NET 8, il s'exécute dans un processus séparé et le premier affichage d'une fenêtre est plus lent. C'est normal.
- **LocalDB** : si l'autocomplétion ne propose rien, vérifie en ligne de commande avec `sqllocaldb info` que l'instance `MSSQLLocalDB` existe.
- **Projet MSI** : l'extension Installer Projects gère .NET 8 différemment (sortie de *publication*). Le `.vdproj` devra être ajusté, ou remplacé par Inno Setup (point E de l'audit).

## 5. Suite : étape 3

Dès que tu me confirmes que la solution compile (ou que tu m'envoies les erreurs), j'attaque le nouveau cœur `AlgoCraft.Core` : lexer → parser → AST → interpréteur, puis les générateurs Python, C, C#, Java et JavaScript, et enfin les tests de référence.

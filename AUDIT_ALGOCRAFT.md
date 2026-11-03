# AlgoCraft 2.19 — Rapport d'audit (étape 1)

*Audit réalisé le 3 novembre 2026, avant toute modification. Aucun fichier du projet n'a été modifié.*

Périmètre lu : la solution, les 16 `.csproj`, les `packages.config`, `App.config`, les journaux de migration (`UpgradeLog*.htm`), `Corrections apportées.txt` et les 120 fichiers `.cs` (≈ 23 700 lignes). Les `.resx`, images et vidéos ont seulement été inventoriés.

> **Limite à connaître :** mon environnement de travail n'a ni SDK .NET ni accès à NuGet, et je n'ai pas de terminal sur ton PC. Je ne peux donc **ni compiler ni exécuter** le projet moi-même. Les constats ci-dessous viennent de la lecture du code et des journaux produits par Visual Studio. Pour les étapes 2 à 5, je livrerai du code relu mais non compilé : tu le compileras dans VS, et tu me renverras la liste d'erreurs de VS pour que je la corrige.

---

## 1. Architecture actuelle

### 1.1 Projets de la solution `AlgoCraft version 2.0.sln`

| Projet | Rôle réel | État |
|---|---|---|
| **algocraft** (`AlgoCraft version 2.0/`) | Exécutable WinForms : **toute** l'interface **et** l'interpréteur (`Interpreteur`, `EvaluateurExpression`, `Variable`, `Fonction`, `Procedure`, `Structure`) | Actif, cœur du produit |
| **Compilation** | 6 traducteurs (C, C++, C#, Java, Python, JavaScript), `GestionnaireTraduction`, `TraductionComplete` | Actif, basé sur des regex |
| **Services** | `AutoCompletionService` (actif) ; `GestionnaireTraductionHybride`, `TraducteurLocalIntelligent`, `CacheTraduction`, `AITraducteurService` | En grande partie mort |
| **BLL** / **DAL** / **Models** | Suggestions d'autocomplétion lues depuis SQL Server LocalDB (`SuggestionDB.mdf`) | Actif, dépendance lourde |
| **Regles** | Règles de traduction (`RegleTraduction`…) | Utilisé seulement par `TraducteurLocalIntelligent`, lui-même mort |
| **A_propos** | Fenêtre « À propos » (projet WinExe séparé) | Actif |
| **AST** | `Class1` vide | Coquille vide |
| **BaseInterpreter** | Classe abstraite + *stubs* qui dupliquent `Variable`, `IOutputWriter`… | Non référencé |
| **DatabaseInstaller** | Console qui crée la base sur `(local)\SQLEXPRESS` | Utilitaire d'installation |
| **AlgoCraft.Uninstaller** | Désinstalleur WinForms | Utilitaire |
| **AlgoCraftSetup** (`.vdproj`) | Projet d'installation MSI | **Ne s'ouvre pas dans VS sans extension** (voir §3) |
| **Test_algocraft** | Tests MSTest v1 sur l'interpréteur | Références incohérentes |

Ces dossiers sont **présents sur le disque mais hors solution** : `algocraft_BLL` (classe `Interpreteur` vide), `algocraft_DAL`, `SuggestionDAL`, `FormCodeTraduit.Designer.cs` (un *dossier-projet* qui porte le nom d'un fichier `.cs`), et `Compilation/PseudoCode/` (voir §1.3).

### 1.2 Flux réel aujourd'hui

```
                 ┌──────────────────── MainForm (3 263 lignes) ────────────────────┐
 RichTextBox ──► │ btnTester_Click ──► Interpreteur.Executer(code)   [thread UI]   │
 rtbCode         │                     │                                            │
                 │                     ├─ découpe en lignes, retire les vides      │
                 │                     ├─ pré-scan Fonction/Procedure (regex)      │
                 │                     └─ ExecuterLigne() : ~900 lignes de regex   │
                 │                          ligne par ligne, ré-analysées à        │
                 │                          chaque tour de boucle ;                │
                 │                          expressions → EvaluateurExpression     │
                 │                          (+ restes DataTable.Compute)           │
                 │                                                                 │
                 │ menu Traduire ──► TraductionComplete.Traduire(code, langage)    │
                 │                     └─ GestionnaireTraduction                   │
                 │                          └─ CTraducteur / PythonTraducteur / …  │
                 │                             regex ligne à ligne, + post-        │
                 │                             traitement + ré-indentation         │
                 └─────────────────────────────────────────────────────────────────┘
```

**Il n'existe ni lexer ni AST dans le chemin d'exécution réel.** L'interpréteur et chaque traducteur relisent le texte source avec leurs propres regex. Le pseudo-code est donc analysé **7 fois, de 7 façons différentes**, ce qui explique l'essentiel des incohérences entre l'exécution et les traductions.

### 1.3 Une ébauche d'AST oubliée

`Compilation/PseudoCode/` contient un vrai début d'architecture : `ModelePseudoCode.cs` (arbre : `Programme`, `Routine`, `Si`, `Pour`, `TantQue`, `Repeter`, `BinaireExpr`…), `AnalyseurPseudoCode.cs` (analyseur, erreurs avec numéro de ligne) et `GenerateurCode.cs` (générateur abstrait). Ces fichiers datent du 27 octobre 2026, mais ils **ne figurent pas dans `Compilation.csproj`** : ils ne sont jamais compilés, et aucun générateur concret n'existe. C'est une bonne base pour l'étape 3.

### 1.4 Grammaire réellement acceptée (déduite du code et des exemples `.agc`)

```
Algorithme Nom
Variables
    n : entier            (types : entier, reel, chaine, booleen, caractere?)
    t : tableau[5] de entier      / tableau[3,4] / tableau[2,2,2]
Structure Point  x : reel  y : reel  FinStructure
Fonction f(a : entier) : entier ... Retourne expr FinFonction
Procedure p(a : entier) ... FinProcedure
Debut
    x <- expr          (aussi ← et :=)
    Ecrire(a, " ", b)   Lire(x)   Lire(t[i])
    Si c Alors ... SinonSi ... Sinon ... FinSi
    Pour i allant de 1 à N [pas k] Faire ... FinPour   (aussi « Pour i <- 1 à N »)
    TantQue c Faire ... FinTantQue   (aussi « Tant que »)
    Repeter ... Jusqua c
Fin
```
Opérateurs : `+ - * / div mod ^`, `= <> < > <= >=`, `ET OU NON`. Fonctions intégrées : `Absolu, Racine, Cos, Sin, Tan, Maximum, Minimum, Puissance, Arrondi, Logarithme, Exponentielle, Alea, Modulo`. Il existe aussi un mode **mots-clés anglais** (`Begin`, `If`, `While`…), traduit vers le français par simple remplacement de texte.

Ce qui reste flou dans le code actuel : passage de paramètres par référence, tableaux de structures (refusés explicitement), portée des variables globales dans les fonctions, fonctions déclarées à l'intérieur de `Debut…Fin` (acceptées par le pré-scan) et plusieurs `Algorithme` dans un même fichier `.agc` (présents dans `ExempleTableau1D.agc`).

---

## 2. Bugs, incohérences et parties incomplètes

### 🔴 Bloquant

| # | Où | Problème |
|---|---|---|
| B1 | `AlgoCraft version 2.0.sln` → `AlgoCraftSetup.vdproj` | Projet *Installer* qui exige l'extension « Microsoft Visual Studio Installer Projects ». VS l'a refusé et l'a consigné dans `UpgradeLog.htm` / `UpgradeLog2.htm` : *« L'application sur laquelle est basé ce type de projet est introuvable »* (voir §3). |
| B2 | `Test_algocraft.csproj` | Le code utilise **MSTest v1** (`Microsoft.VisualStudio.TestTools.UnitTesting`, référence GAC `QualityTools.UnitTestFramework`), mais le projet référence les paquets **NUnit 4.5**. Il cible aussi **.NET Framework 4.8.1**, dont le pack de ciblage n'est pas toujours installé avec VS 2022. Selon l'installation de VS, le projet ne se charge pas ou ne compile pas. |
| B3 | 11 `.csproj` | `NUnit.props` est importé dans **tous** les projets (WinForms, DAL, Models…), avec une cible `EnsureNuGetPackageBuildImports` qui **fait échouer la compilation** si le dossier `packages\` est absent. C'est le cas, par exemple, sur une copie du dépôt sans `packages\` (le `.gitignore` standard l'exclut). |
| B4 | `DAL/SuggestionDAL.cs` + `App.config` | L'autocomplétion dépend de **SQL Server LocalDB** et d'un `.mdf` de 8 Mo recherché par tâtonnement (`Program.SetupDataDirectory`). Sans LocalDB, on tombe sur un repli « en mémoire ». Le fichier SQL de création et l'installateur ciblent un **autre** serveur (`SQLEXPRESS`). |
| B5 | `MainForm.btnTester_Click` | `Interpreteur.Executer` tourne **sur le thread de l'interface** : l'application est gelée pendant toute l'exécution, jusqu'à 20 s (`DureeMaxSecondes`) sur une boucle infinie. `Lire` ouvre une `InputBox` VB6 modale. |
| B6 | `Interpreteur.Executer` | Les lignes vides sont **supprimées avant l'indexation**, donc le numéro de ligne d'erreur (`LigneEnErreur`) ne correspond plus à celui de l'éditeur dès qu'il y a une ligne vide. Dans une fonction, l'index est relatif au **corps de la fonction**. Le surlignage d'erreur tombe donc sur une mauvaise ligne. |

### 🟠 Majeur

| # | Où | Problème |
|---|---|---|
| M1 | `Compilation/*Traducteur.cs` (≈ 4 600 lignes) | Chaque traducteur embarque **son propre analyseur** (`AnalyseurPython`, `AnalyseurJava`, `AnalyseurJs`, `ContexteCompilation`…), fondé sur des regex ligne à ligne. Il n'y a pas d'arbre commun, donc pas d'imbrication fiable des blocs, pas de typage des expressions et pas de gestion de la précédence. C'est la cause du problème n°3 (« traducteurs non fonctionnels »). |
| M2 | `GestionnaireTraduction` | Un traitement spécial différent par langage (C par instruction, Python par bloc, C++ par bloc + ré-injection des variables, JavaScript à part). Il détecte `TraduireInstruction` **par réflexion** alors que l'interface `ILangageTraducteur` ne la déclare pas. |
| M3 | `TraductionComplete` + `FunctionMapper` | Plusieurs passes de **post-traitement textuel** (ajout de `return 0`, ré-indentation par comptage d'accolades) qui masquent les erreurs de génération au lieu de les corriger. |
| M4 | `Interpreteur.cs` (2 788 lignes) | Interprétation par chaînes : chaque tour de boucle **ré-analyse** le texte avec des regex, d'où une lenteur sur les boucles longues. Il reste trois appels à `DataTable.Compute` (évaluation non typée, sensible à la culture `,`/`.`) à côté du nouvel `EvaluateurExpression`. Le contexte est copié à chaque appel de fonction (`new Dictionary(variables)`), donc les globales modifiées dans une fonction sont perdues. |
| M5 | `Interpreteur` | `Retourne` est implémenté par **exception** (`RetourException`) : c'est lent, et des `catch { }` vides, notamment dans le pré-scan, avalent les vraies erreurs de syntaxe. |
| M6 | `Interpreteur` | Écriture console par **réflexion** (`GetMethod("AppendText")`…) au lieu des interfaces `IOutputWriter`/`IErrorWriter`, qui existent pourtant dans le projet. |
| M7 | `MainForm.cs` | Classe « Dieu » de 3 263 lignes : interface, coloration, export PDF/LaTeX/HTML, langue, fichiers et thèmes au même endroit. On y trouve du code de debug livré : `btnTestIcon` (MessageBox « Debug Icône »), `TestDirectCTraducteur`, `DebuguerClésManquantes`, `OpenProject` qui affiche seulement une boîte « Ouverture du projet ». |
| M8 | Coloration syntaxique | Faite avec `RichTextBox.Select` + `SelectionColor` sur **tout le texte** à chaque frappe : scintillement, perte de la sélection, lenteur sur les gros fichiers. |
| M9 | `iTextSharp 5.5.13.5` | Licence **AGPL v3** : elle impose de publier le code source de l'application si on la distribue. iTextSharp 5 n'est plus maintenu et entraîne BouncyCastle. |
| M10 | Mode anglais | La traduction anglais → français se fait par remplacement de mots (`\bFor\b` → `Pour`…), y compris dans les identifiants de l'utilisateur : une variable nommée `End` ou `Read` casse le programme. |
| M11 | `services/` | `GestionnaireTraductionHybride` est instancié **deux fois** dans `MainForm` mais n'est jamais utilisé pour traduire. `TraducteurLocalIntelligent` et le projet `Regles` sont du code mort. `AITraducteurService` est une classe vide. La clé `OpenAIKey` dans `App.config` n'est lue nulle part d'utile. |

### 🟡 Mineur

- Projets hors solution et doublons : `algocraft_BLL`, `algocraft_DAL`, `SuggestionDAL`, `FormCodeTraduit.Designer.cs/`, `AST` (vide), `BaseInterpreter` (*stubs* en double). Deux classes `Storage` identiques. `Algo.cs` et `FormIntro` ne sont jamais utilisés.
- Deux exceptions de syntaxe concurrentes : `SyntaxException` (dans `AlgoCraftException.cs`, jamais levée) et `AlgoSyntaxException`. La hiérarchie `AlgoCraftException` est entièrement inutilisée.
- `Algocraft.en.Designer.cs` : fichier de **0 octet** généré par `ResXFileCodeGenerator`.
- Ressources : `intro.mp4` (42 Mo) présent **deux fois** (`Resources/` et `Videos/`) alors que le lecteur WMP a été retiré. On compte aussi 4 copies de la même icône, des captures d'écran et des images WhatsApp/Figma dans `Resources/`, et un `.pfx` de signature ClickOnce versionné.
- `algocraft.csproj` : propriétés ClickOnce pointant vers `C:\Users\ALPHA Z\OneDrive\...` et `\\MasterZ17\...`, plus un *bootstrapper* .NET 4.5.2 incohérent avec la cible 4.8.
- `A_propos` est un projet **WinExe** référencé comme une bibliothèque. Il référence NUnit sans raison.
- `DatabaseInstaller` : `sa` et le serveur sont codés en dur ; c'est une application console qui appelle `Application.EnableVisualStyles()`.
- Plus de 20 `catch { }` vides dans l'interpréteur et `TraductionComplete`.
- Git : le dépôt contient **un seul commit** et presque aucun fichier suivi. Il n'y a aucun historique sur lequel s'appuyer pour revenir en arrière.
- Le dossier `.vs/` contient des états VS 2015 (`v14`), VS 2022 (`v17`) **et** VS 2026 (`v18`) ainsi que des index Copilot (≈ 20 Mo). Un `.suo` d'une version plus récente peut perturber l'ouverture dans une version plus ancienne.
- Nommage incohérent : un espace de noms `AlgoCraft_version_2._0`, un nom d'assembly avec des espaces, un mélange français/anglais (`AppendConsole`, `TrouverVariable`, `GetEtatVariables`).

---

## 3. Pourquoi la solution ne s'ouvre pas correctement dans VS 2022

**Cause attestée par les journaux de VS.** `UpgradeLog.htm` et `UpgradeLog2.htm`, générés par VS à l'ouverture, ne signalent qu'**une seule erreur** : le projet `AlgoCraftSetup.vdproj`, dont « l'application sur laquelle est basé ce type de projet est introuvable ». Les projets `.vdproj` ne sont pas pris en charge nativement par VS 2022 : il faut installer l'extension **Microsoft Visual Studio Installer Projects 2022**. Sans elle, VS ouvre l'assistant de migration à chaque ouverture et laisse ce projet *non chargé*.

**Causes secondaires probables**, qui dépendent de ton installation et que je ne peux pas reproduire sans accès à ta machine :
1. `Test_algocraft` cible **.NET Framework 4.8.1** et la référence GAC MSTest v1. Si le pack de ciblage 4.8.1 n'est pas installé, VS propose de « redéfinir la cible » ; si tu refuses, le projet reste déchargé.
2. Le `.suo` de VS 2026 (`.vs/.../v18`) et les index Copilot présents dans `.vs/` : à supprimer par précaution, VS les recrée.
3. Si le dossier `packages\` n'est pas présent ou pas restauré, **la compilation** échoue sur `EnsureNuGetPackageBuildImports` (B3). L'ouverture, elle, n'est pas bloquée.

Les fichiers `.sln` et `.csproj` sont du XML valide, et VS indique lui-même que « le fichier solution ne requiert pas de migration ». Le format n'est donc pas corrompu. **Si VS 2022 t'affiche un autre message**, envoie-moi son texte exact (ou une capture) : il trancherait.

**Correctif prévu à l'étape 2 :** retirer le `.vdproj` de la solution principale (fichier conservé, ou remplacé par un installateur moderne, au choix), passer les projets au format SDK, corriger le projet de tests, supprimer les imports NUnit parasites et vider `.vs/`.

---

## 4. Plan de remise en état (estimé)

Les estimations sont en jours de travail effectif, compilation et vérification sur ta machine comprises.

| Étape | Contenu | Estimation |
|---|---|---|
| **0. Filet de sécurité** | Commit Git de l'état actuel (*baseline*) avant toute modification, et `.gitignore` propre (`bin/`, `obj/`, `.vs/`, `packages/`) | 0,5 h |
| **2. Remise en route** | Format SDK pour tous les projets et `PackageReference` (fin de `packages.config`), retrait du `.vdproj` de la solution, nouvelle cible (choix A ci-dessous), suppression des imports NUnit, correction des erreurs de compilation, retrait des projets morts (**liste soumise à ton accord**) | 1 – 1,5 j |
| **3a. Cœur : langage** | Nouveau projet `AlgoCraft.Core` (sans WinForms) : `Lexer` → `Parser` → AST (en reprenant et en complétant `Compilation/PseudoCode`) → analyse sémantique (types, portée, déclarations) → interpréteur qui parcourt l'arbre. Grammaire formelle documentée (EBNF). Erreurs `ligne:colonne` en français clair, avec suggestion « Vouliez-vous dire… ». Les classes `Interpreteur`, `Variable`, `Fonction`, `Procedure` et `Structure` **gardent leur nom** (l'interpréteur devient une façade publique stable). | 4 – 6 j |
| **3b. Traducteurs** | Interface `IGenerateurCode` et un générateur par langage qui parcourt l'AST : Python, C, C#, Java, JavaScript (+ C++, qui existe aujourd'hui). Les anciens noms `PythonTraducteur`, `CTraducteur`… sont conservés pour le rapport UML. | 3 – 4 j |
| **3c. Tests** | Projet de tests unitaires sur `AlgoCraft.Core` : ~15 algorithmes de référence (somme, factorielle itérative et récursive, PGCD, tri à bulles, tri par sélection, recherche linéaire et dichotomique, tableaux 2D, structures, `Repeter`, erreurs attendues). Pour chacun : sortie d'exécution attendue, et vérification que les traductions sont générées et, au minimum, syntaxiquement plausibles. | 2 j |
| **4. Interface** | Thème clair/sombre, nouvelle mise en page (éditeur, console, code traduit, erreurs), éditeur avec coloration, numéros de ligne, indentation automatique et surlignage d'erreur (choix D), exemples intégrés, copie et enregistrement du code traduit, choix du langage cible | 4 – 5 j |
| **5. Qualité** | Exécution en arrière-plan avec bouton **Arrêter**, console d'entrée intégrée à la place de l'`InputBox`, découpage de `MainForm`, suppression du code de debug, conventions de nommage, gestion centralisée des exceptions et journalisation | 2 – 3 j |
| **Total** | | **≈ 17 – 22 jours** |

Je livrerai étape par étape, pour que tu puisses compiler et me renvoyer les erreurs de VS entre deux étapes.

### Fonctionnalités existantes que je compte **conserver**

Exécution, pas-à-pas (`FormPasAPas`), visualisation des tableaux, algorigramme, partage, nouveau projet, crédits, À propos, export PDF/LaTeX/HTML/texte, mode mots-clés anglais, autocomplétion, association de fichiers `.agc`, splash screen, thèmes.

### Suppressions que je propose (**rien ne sera supprimé sans ton accord**)

Projets et dossiers morts : `AST` (remplacé), `BaseInterpreter`, `algocraft_BLL`, `algocraft_DAL`, `SuggestionDAL`, `FormCodeTraduit.Designer.cs/`, `Regles`, plus `GestionnaireTraductionHybride`, `TraducteurLocalIntelligent`, `AITraducteurService` et `CacheTraduction`. Fichiers inutiles : `Algo.cs`, `FormIntro`, la copie en double de `intro.mp4`, les images personnelles de `Resources/`, et le code de debug de `MainForm`.

---

## 5. Choix structurants à valider

**A. Framework cible.**
- **.NET 10 (LTS jusqu'en novembre 2028)** : recommandé, mais il **exige Visual Studio 2026** (VS 2022 ne sait pas cibler .NET 10). Ton dossier `.vs` montre que VS 2026 a déjà été utilisé sur ce projet.
- **.NET 8** : s'ouvre dans VS 2022, mais son support se termine le **10 novembre 2026**, c'est-à-dire dans une semaine. Une migration vers .NET 8 serait obsolète dès sa livraison.
- **Rester en .NET Framework 4.8** (format SDK) : compatible VS 2022 et VS 2026, supporté avec Windows. On ne gagne cependant ni les performances ni les API modernes.

**B. Cœur du langage.** Réécriture complète sur un AST (recommandé : c'est la seule façon d'avoir une exécution et des traductions cohérentes), ou réparation du code existant à base de regex.

**C. Suggestions d'autocomplétion.** Remplacer SQL Server LocalDB par un fichier JSON embarqué (recommandé : plus d'installation de base de données, et `DAL`/`BLL`/`DatabaseInstaller` deviennent inutiles), ou garder LocalDB.

**D. Éditeur de code.** Contrôle **Scintilla5.NET** (NuGet ; vraie coloration incrémentale, numéros de ligne, repli de code, indicateurs d'erreur), ou `RichTextBox` amélioré (sans dépendance, mais limité et plus lent).

**E. Autres points.** Remplacer iTextSharp (AGPL) par une bibliothèque PDF sous licence permissive (PdfSharp, MIT). Remplacer l'installateur `.vdproj` par un script Inno Setup, ou le garder hors solution.

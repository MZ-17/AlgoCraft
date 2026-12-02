# AlgoCraft — Étape 3 : nouveau cœur du langage

## Ce qui a été fait

Un nouveau projet **`AlgoCraft.Core`** (bibliothèque .NET 8, sans WinForms) remplace l'interpréteur et les six traducteurs, qui fonctionnaient à coups d'expressions régulières :

```
pseudo-code ─► AnalyseurLexical ─► AnalyseurSyntaxique ─► arbre (Ast.cs) ─► AnalyseurSemantique
               (jetons, positions)  (descente récursive)                       (types, noms, portées)
                                                                                     │
                                         ┌───────────────────────────────────────────┼───────────────────────┐
                                         ▼                                           ▼                       ▼
                                  MoteurExecution                     GenerateurPython, GenerateurC,     Diagnostics
                                  (interpréteur sur l'arbre)          GenerateurCpp, GenerateurCSharp,   (ligne, colonne,
                                                                      GenerateurJava, GenerateurJavaScript  explication)
```

- **Une seule analyse** pour l'exécution et pour les six traductions, d'où un comportement identique partout.
- **Grammaire documentée** : `GRAMMAIRE.md`.
- **Erreurs** : ligne et colonne exactes, explication en français, suggestion « Vouliez-vous dire… ? ». Toutes les erreurs de sens sont listées en une fois.
- **Interpréteur** :
  - variables à emplacements fixes, sans recherche par nom ;
  - 1 million de tours de boucle en environ 0,4 s ;
  - arrêt possible à tout moment (jeton d'annulation), pas-à-pas, durée maximale ;
  - protection contre la récursivité sans fin et contre les dépassements d'entier.
- **Traducteurs** : une classe par langage, dérivée de `GenerateurCode` (ou `GenerateurAccolades` pour les langages à accolades). Ajouter un langage revient à écrire une classe et à l'enregistrer dans `Traducteur.cs`.

## Vérification

`AlgoCraft.Core.Tests` contient **20 algorithmes de référence**, chacun avec ses saisies et sa sortie attendue vérifiée à la main : somme, factorielle itérative et récursive, PGCD, tri à bulles, tri par sélection, recherches linéaire et dichotomique, matrices 2D et 3D, structures, chaînes, Fibonacci, nombres premiers, moyenne avec tableau de taille variable, globales et constantes, Répéter, mots-clés anglais, cas difficiles, paramètres par référence.

- **Interpréteur** : 20 sur 20.
- **Traductions** : chaque algorithme est traduit, **compilé et exécuté** (python3, gcc, g++, dotnet, javac/java, node), et la sortie est comparée à celle de l'interpréteur : **120 sur 120 identiques**. Le C compile sans aucun avertissement avec `-Wall -Wextra -pedantic`.
- **71 tests au total** : erreurs (positions, messages), règles du langage, performance, annulation, compatibilité de l'ancienne API.
- **Anciens tests** (`Test_algocraft`) : réécrits avec une syntaxe valide (l'ancienne utilisait `Type…FinType`, `Essai…FinEssai` et des variables non déclarées, que l'ancien interpréteur refusait déjà). Les 6 tests d'origine gardent leur nom et leur intention ; 2 tests sont ajoutés. Ils passent tous les 8.
- Les 10 exemples intégrés à l'application et les exemples `.agc` s'exécutent.

> Dans Visual Studio, les tests « Traductions exécutées » sont marqués **non concluants** si le compilateur du langage n'est pas installé (Python, Node.js, gcc/g++ de MinGW, JDK). Le test C# utilise dotnet, toujours présent.

## Fichiers modifiés

| Fichier | Modification |
|---|---|
| `AlgoCraft.Core\**` (**nouveau**) | Le cœur : lexer, parser, arbre, sémantique, interpréteur, 6 générateurs |
| `AlgoCraft.Core.Tests\**` (**nouveau**) | Tests MSTest + `Algorithmes\*.agc / .entrees / .attendu` |
| `GRAMMAIRE.md` (**nouveau**) | Grammaire et règles du langage |
| `AlgoCraft version 2.0.sln`, `AlgoCraft.Installateur.sln` | Ajout des deux nouveaux projets |
| `AlgoCraft version 2.0\algocraft.csproj` | Référence à `AlgoCraft.Core` |
| `AlgoCraft version 2.0\Interpreteur.cs` | **Façade** : même classe, même API publique (événements, pas-à-pas, `LecteurEntree`, `TraduireVersAnglais`…), qui délègue au cœur. `MainForm` et `FormPasAPas` n'ont rien à changer |
| `Compilation\PythonTraducteur.cs`, `CTraducteur.cs`, `CppTraducteur.cs`, `CSharpTraducteur.cs`, `JavaTraducteur.cs`, `JavaScriptTraducteur.cs` | Mêmes classes, même interface `ILangageTraducteur`, délèguent aux générateurs |
| `Compilation\GestionnaireTraduction.cs`, `TraductionComplete.cs` | Même API ; une traduction impossible renvoie un commentaire listant les erreurs |
| `Compilation\Compilation.csproj` | Référence à `AlgoCraft.Core` |
| `Test_algocraft\UnitTest1.cs` | Tests remis en syntaxe valide (voir plus haut) |
| `AlgoCraft version 2.0\Examples\*.agc` | Un algorithme par fichier (6 nouveaux fichiers) ; `SortirPour` (jamais pris en charge) remplacé par un `TantQue` ; texte parasite « kjjjj… » retiré ; `pas -1` ajouté à la boucle à rebours |

**Conservés mais devenus inutilisés** (à supprimer à l'étape 5 si tu es d'accord) :
- dans `AlgoCraft version 2.0` : `EvaluateurExpression.cs`, `Variable.cs`, `Fonction.cs`, `Procedure.cs`, `Structure.cs`, `ExecutionContext.cs`, `SyntaxException.cs`, `AlgoCraftException.cs` ;
- dans `Compilation` : `FunctionMapper.cs`, `TranslationUtils.cs`, `CodePostProcessor.cs` et le dossier `PseudoCode\` (ancienne ébauche, remplacée par le cœur).

L'ancien code reste consultable dans Git (commit « État d'origine avant migration .NET 8 »), par exemple pour le rapport UML de rétro-ingénierie.

## Changements de comportement (détaillés dans GRAMMAIRE.md §8)

1. **Pour sans « pas »** : on compte vers le haut. Ce n'est plus l'exécution qui choisit le sens selon les bornes, et `Pour i de 1 à n` avec n = 0 ne s'exécute plus. `Pour i de 10 à 1`, écrit en dur, compte toujours à rebours. Un avertissement propose `pas -1` quand la boucle ressemble à un compte à rebours.
2. **Variables** : toute variable doit être déclarée, sauf le compteur d'un Pour (déclaré automatiquement, avec un avertissement).
3. **Un seul algorithme par fichier.**
4. **`Resultat <- x`** n'est plus un retour de fonction (`resultat` est un nom de variable courant). `Retourne`, `Retourner`, `Renvoyer` et `Retour <- x` restent valables.
5. **Paramètres modifiés par une procédure** : ils étaient déjà recopiés vers l'appelant pour une variable simple. C'est maintenant aussi le cas pour une case de tableau ou un champ, y compris dans les traductions.

## Commandes

```powershell
dotnet build "AlgoCraft version 2.0.sln"
dotnet test  "AlgoCraft.Core.Tests\AlgoCraft.Core.Tests.csproj"
dotnet test  "Test_algocraft\Test_algocraft.csproj"
```

Dans VS 2022 : **Test > Explorateur de tests > Exécuter tout**.

## Limites connues (reste à faire)

- Pas de `Selon … Cas` (switch), de `Sortir` (break) ni de fichiers.
- Les champs de structure sont scalaires (pas de tableau dans une structure) ; les tableaux de tableaux passent par des tableaux à plusieurs dimensions.
- En C, un paramètre tableau à plusieurs dimensions doit avoir ses tailles écrites (`tableau[10, 10] de entier`) ou recevoir un tableau de taille fixe.
- En C/C++, `Majuscule` et `Minuscule` ne transforment pas les lettres accentuées (é reste é).
- En Python, une boucle `for … in range` laisse le compteur sur la dernière valeur. Le générateur passe automatiquement à une boucle `while` quand le compteur est relu après la boucle.
- L'éditeur, la console intégrée et l'exécution en arrière-plan avec bouton Arrêter viendront aux étapes 4 et 5. Pour l'instant, `Lire` utilise toujours la boîte de saisie, et l'exécution normale se fait sur le fil de l'interface, avec un arrêt automatique après 20 s de calcul.

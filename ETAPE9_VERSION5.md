# AlgoCraft 5.0 — refonte suite aux retours du professeur

Retours traités :

| Retour | Ce qui a été fait |
|---|---|
| « On ne fait pas réellement le passage de paramètres par valeur, seulement par référence » | Vrai passage par valeur par défaut, modes explicites **E / S / E/S**, vraie référence (alias), avertissement + correction rapide. Voir §1. |
| « Les boutons ne s'affichent pas sur certains écrans » | Icônes embarquées (Codicons), barre d'outils adaptative, fuite de ressources GDI de la palette corrigée, mise à l'échelle « système » par défaut. Voir §2. |
| « Gros bugs d'affichage sur certaines machines lors de la création du projet » | Rendu GDI de l'éditeur par défaut (DirectWrite optionnel), mode sans échec. Voir §2. |
| « Avoir une version pour Mac » | Nouvelle application **AlgoCraft.Mac** (Avalonia) qui partage le même cœur, packaging `.app`, compilation automatique sur GitHub. Voir §4. |
| Visuel (palette de gauche, look VS Code) | Palette réécrite façon explorateur VS Code, icônes officielles de VS Code partout. Voir §3. |

---

## 1. Passage des paramètres (cœur du langage)

**Avant :** une procédure qui modifiait un paramètre le transformait *automatiquement* en paramètre par
référence (copie-retour à la fin de l'appel). Le passage par valeur n'existait donc jamais vraiment, et
la « référence » n'était pas un vrai alias (une variable globale passée en paramètre ne changeait qu'à la fin).

**Maintenant :**

| Mode | Écriture | Passage | Effet sur l'appelant |
|---|---|---|---|
| Entrée | *(rien)*, `E`, `entree`, `in`, `valeur` | **par valeur** — copie complète, *y compris tableaux et structures* | jamais modifié |
| Sortie | `S`, `sortie`, `out`, `resultat` | **par référence** | reçoit le résultat |
| Entrée/Sortie | `E/S`, `var`, `ref`, `inout`, `modifie` | **par référence** (vrai alias) | modifié immédiatement |

- **Avertissement pédagogique** quand une procédure modifie un paramètre passé par valeur (la modification
  serait perdue) + correction en un clic « Passer « x » en Entrée/Sortie (E/S) ». Écrire `E x` explicitement
  indique que la copie est voulue → pas d'avertissement. Les fonctions peuvent modifier leur copie locale.
- **Vraie référence** dans l'interpréteur (`ReferenceValeur`) : sur une variable, une case `t[i]` ou un champ `p.x` ;
  `Deux(a, a)` et la lecture d'une globale pendant l'appel donnent le résultat attendu.
- **Copie profonde** des tableaux et structures passés par valeur (les structures imbriquées étaient partagées
  par erreur avec l'ancienne copie superficielle).
- Le pas-à-pas affiche « (par valeur) » ou « (par référence → t[3]) » à côté de chaque paramètre.
- **Traductions cohérentes** dans les 6 langages : `ref` (C#), `&` (C++), pointeurs (C), valeurs rendues
  (Python / Java / JavaScript) ; tableau par valeur modifié → `copy.deepcopy`, `structuredClone`, `clone()` /
  `Arrays.stream…`, `Array.ConvertAll` / `Clone()`, `vector` passé par copie, `memcpy` en C.
- Fichiers : `Syntaxe/Ast.cs` (enum `ModePassage`), `Syntaxe/AnalyseurSyntaxique.cs`, `Semantique/AnalyseurSemantique.cs`,
  `Execution/MoteurExecution.cs`, `Execution/Valeurs.cs`, `Generation/*.cs`, `Diagnostics/TraductionMessages.cs`.

**Tests :** 126 tests passent (dont les traductions réellement compilées et exécutées en Python, C, C++, C#,
Java, JavaScript). Nouveaux : `28_passage_par_valeur.agc` (valeur/référence/sortie, scalaires, tableaux,
structures, cases), `TestsLangage` (alias, modes, avertissements), `TestsExemplesLivres` (modèles de projet).
Les algorithmes 05, 10, 20 et les exemples intégrés utilisent désormais `E/S` explicitement.

⚠ **Compatibilité :** un ancien fichier qui comptait sur la référence implicite (ex. `Echanger(a, b)` sans `E/S`)
affiche maintenant un avertissement sur la procédure ; un clic sur l'ampoule ajoute `E/S`.

## 2. Affichage fiable sur toutes les machines (Windows)

- **Icônes embarquées** : police *Codicons* de VS Code (© Microsoft, CC BY 4.0, `Resources/Codicons`) incluse dans
  l'exécutable. Avant, sans « Segoe Fluent Icons / Segoe MDL2 Assets », les boutons-icônes n'étaient qu'un point.
- **Barre d'outils adaptative** : quand la place manque (portable 1366×768 à 125-150 %), les boutons passent en
  icône seule, « Traduire en » se masque, la liste rétrécit ; le bouton de débordement » est enfin visible.
- **Fuite GDI corrigée** : la palette créait un bouton + une police par élément à chaque frappe ; `BoutonModerne`
  créait une police par instance. Après un moment, les contrôles cessaient de se dessiner.
- **Éditeur en rendu GDI par défaut** : DirectWrite (Scintilla) causait zones noires / texte corrompu sur certains
  GPU, VM et bureau à distance — notamment dans l'aperçu de « Nouveau projet ». Option : Affichage › Compatibilité
  d'affichage › Rendu accéléré.
- **Mise à l'échelle « système » par défaut** (au lieu de PerMonitorV2) ; option « Mise à l'échelle par écran ».
- **Mode sans échec** : `AlgoCraft.exe --sans-echec` (ou variable `ALGOCRAFT_SANS_ECHEC=1`) — aucune mise à l'échelle, rendu GDI.
- Icônes et pastilles des boutons à l'échelle du zoom Windows.

## 3. Visuel

- **Palette d'insertion réécrite** (`Interface/PaletteInsertion.cs`) dans l'esprit de l'explorateur VS Code :
  un seul contrôle dessiné, catégories repliables avec chevrons et compteur, pastilles d'icônes colorées,
  signature des fonctions à droite, survol, défilement fluide avec barre fine, navigation clavier
  (↑ ↓ Entrée ← → Début Fin Page), recherche instantanée sans pagination (↓ pour passer dans la liste).
- Icônes VS Code dans toute l'application (barre d'outils, menus, onglets, modèles de projet).
- Nouvelles entrées de palette « Procédure (E/S) » et « Modes E / S / E/S » ; signatures et info-bulles
  de l'autocomplétion avec le mode de passage.

## 4. Version macOS — `AlgoCraft.Mac`

Application Avalonia 11 + AvaloniaEdit qui réutilise **AlgoCraft.Core** (même langage, mêmes messages, mêmes
traductions) et les exemples intégrés de la version Windows. Contenu : éditeur avec coloration (Light+/Dark+),
soulignés d'erreurs en direct, panneau Problèmes, console avec saisie (Lire), Pause, onglet Graphique,
traduction en direct (6 langages, copie, export), palette d'insertion, modèles, exemples, fichiers récents,
thème clair/sombre, français/anglais, raccourcis ⌘.

- Lancer : `dotnet run --project AlgoCraft.Mac` (macOS, Linux ou Windows, SDK .NET 8).
- Application `.app` : `./AlgoCraft.Mac/macOS/publier-mac.sh` sur un Mac → `AlgoCraft.Mac/bin/mac/AlgoCraft-5.0.0-osx-arm64.zip` (et x64).
- **Sans Mac** : pousser sur GitHub ; le workflow `.github/workflows/algocraft.yml` compile les tests, la version
  Windows et l'application macOS, téléchargeable dans *Actions › run › Artifacts*.
- Premier lancement sur Mac (application non notariée) : clic droit › Ouvrir.

## 5. Documentation

`GRAMMAIRE.md` (§4) et le manuel intégré (`Docs/manuel.html`) décrivent les modes de passage.

---

# Version 5 — deuxième vague (pédagogie, langage, exercices, site)

## 6. Langage
- **Listes, piles, files** : `liste de T`, `pile de T`, `file de T` (aussi `list/stack/queue of T`) ; fonctions
  `Ajouter, Inserer, Supprimer, Vider, Empiler, Depiler, Sommet, Enfiler, Defiler, Tete, EstVide, IndiceDe`.
  Traduites en Python, JavaScript, Java, C#, C++ ; le C refuse avec une explication (`*.langages-exclus` dans les tests).
- **Fichiers texte** : `LireFichier, LignesFichier, EcrireFichier, AjouterFichier, FichierExiste`, limités au dossier
  de l'algorithme (extensions .txt .csv .dat .json .md .log, pas de `..` ni de chemin absolu, tailles plafonnées).
- **Importer "fichier.agc"** : structures, constantes et routines d'un autre fichier ; importations circulaires détectées.
- Mots-clés traduits FR ↔ EN (`Importer/Import`, `pile de/stack of`, `Enfiler/Enqueue`…).

## 7. Pas-à-pas pédagogique (`FormPasAPas`)
- Onglets **Mémoire** (cadres de la pile, « copie » / « → original »), **Tableaux** (cases lues en bleu, écrites en
  orange), **Appels** (arbre des appels récursifs). API dans `AlgoCraft.Core/Execution/Observation.cs`.
- **Retour en arrière** (Maj+F10) par rejeu déterministe (mêmes saisies, même graine du hasard) ; désactivé si
  l'algorithme écrit dans des fichiers.

## 8. Exercices (`.agcexo`)
- Format texte (Titre, Enonce, Indice, Exige, Test, Test cache, Modele) — `AlgoCraft.Core/Outils/Exercices.cs`.
- Correcteur : tests isolés avec délai, comparaison numérique tolérante, exigences (Fonction, ParReference,
  Recursivite…), note sur 20, tests cachés jamais révélés. Fenêtre **Fichier › Exercices…** avec indices
  progressifs et compte rendu PDF. Trois exercices livrés (`Exercices/`).

## 9. Éditeur
- Recherche **flottante façon VS Code** (Ctrl+F / Ctrl+H) : casse, mot entier, expression régulière, « 3 sur 12 ».
- **Maj+F12** références, **minimap**, **Formater en enregistrant**, palette « Listes, piles et files » et
  « Fichiers texte », double-clic sur l'algorigramme → ligne du code.
- **Signaler un problème** : ticket GitHub pré-rempli (après une erreur ou depuis le menu Aide).

## 10. Icônes de fichiers et extension VS Code
- `Resources/FileIcons/agc.ico` et `agcexo.ico` (16 → 256 px) ; association Windows corrigée
  (`Environment.ProcessPath` au lieu du `.dll`, réparation automatique) ; installateur 5.0 avec les associations.
- `vscode-algocraft/` : grammaire TextMate, extraits, icônes de langage ; paquet `algocraft-5.0.0.vsix`.

## 11. Exemples (`Examples/V5_*.agc`, très commentés)
Piles/files/listes, fichiers (carnet de notes), Importer + bibliothèque, Hanoï récursif, tri à bulles animé,
passage de paramètres en mémoire. Les exemples livrés sont copiés dans *Documents\AlgoCraft\Exemples* à l'ouverture
(dossier modifiable, Importer fonctionne).

## 12. Site web
SEO (meta, Open Graph, JSON-LD, sitemap, robots, manifeste), W3C valide (HTML et CSS, validateur Nu), responsive
(typographie fluide, ≤ 380 px, paysage, ≥ 1600 px, tactile, impression), onglets accessibles au clavier, section
Nouveautés, deux nouveaux exemples, lien du manuel corrigé (pointait vers un autre site).

## 13. Bogues corrigés au passage
- Importation circulaire → débordement de pile (plantage).
- Association `.agc` inopérante (chemin du `.dll`) et jamais réparée une fois créée.
- Correctif « Déclarer » proposait toujours `entier` : le type est déduit de la valeur affectée.
- Version de l'installateur (4.11) et dossier publié incohérents avec `publier-application.ps1`.

Tests : 156 réussis (dont 37 nouveaux : version 5, observation, exercices, exemples livrés).

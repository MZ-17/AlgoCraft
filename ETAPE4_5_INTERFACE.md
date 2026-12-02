# AlgoCraft 3 — Étapes 4 et 5 : nouvelle interface et qualité du code

## En bref

La fenêtre principale a été entièrement reconstruite. La classe garde son nom (`MainForm`) et ses méthodes publiques.

- **Éditeur de code professionnel (Scintilla).** Il offre :
  - la coloration syntaxique du pseudo-code, en français comme en anglais ;
  - les numéros de ligne et le surlignage de la ligne courante ;
  - le repli des blocs (Si, Pour, Fonction…) et les guides d'indentation ;
  - l'indentation automatique ;
  - les erreurs soulignées en vague à la ligne et à la colonne exactes, avec leur message sous la ligne ;
  - l'autocomplétion et l'aide au survol ;
  - la recherche et le remplacement ;
  - le zoom.
- **Mise en page en panneaux.** Les panneaux sont redimensionnables et masquables :
  - à gauche, le projet et la palette d'insertion ;
  - au centre, l'éditeur avec des onglets de fichiers ;
  - à droite, la traduction en direct ;
  - en bas, la console et les problèmes.
- **Trois thèmes complets.** Clair, Sombre et Nuit bleue s'appliquent à la fenêtre, aux menus, à l'éditeur, à la coloration et à la barre de titre Windows.
- **L'exécution ne gèle plus l'interface.** Elle tourne sur un thread séparé et le bouton **Arrêter** est disponible. `Lire` se fait directement dans la console : il n'y a plus de boîte de dialogue.
- **Vérification pendant la frappe.** Les erreurs apparaissent au fil de l'écriture. La touche **F7** vérifie sans exécuter.
- **Qualité (étape 5) :**
  - les services sont sortis de `MainForm` ;
  - un journal unique remplace les `catch {}` muets ;
  - les préférences sont mémorisées ;
  - le code mort est retiré de la compilation.

> ⚠️ **À vérifier dans Visual Studio 2022.** Ce code n'a pas pu être compilé ici avec .NET 8 WinForms ni avec le vrai paquet Scintilla, car ils sont absents de mon environnement. Voici ce qui a été vérifié, détaillé plus bas :
> - compilation complète de l'interface contre les assemblages de référence WinForms .NET Framework 4.8, avec une copie fidèle de l'API Scintilla 7.1.1 : 0 erreur ;
> - 21 scénarios automatisés exécutés sous Mono : tous réussis ;
> - captures d'écran de contrôle.
>
> S'il reste des erreurs de compilation, envoyez-moi la **Liste d'erreurs** : je les corrigerai.

---

## 1. Ce qui change à l'écran

```
┌ Fichier  Édition  Exécution  Traduction  Affichage  Outils  Langue  Aide ──────────────────────┐
│ [Nouveau][Ouvrir][Enregistrer] │ [Annuler][Rétablir] │ [▶ Exécuter][■ Arrêter][Pas-à-pas][✓] │ Traduire en [Python▾][</>] │ [Algorigramme][Tableaux]      [FR][Thème] │
├───────────────┬──────────────────────────────────────────┬─────────────────────────────────────┤
│ PROJET        │ ● lecture.agc   ● Sans titre.agc          │ TRADUCTION        [copier][⤓][⧉][×] │
│  lecture.agc  │  1  Algorithme Moyenne                   │ (Python)(C)(C++)(C#)(Java)(JS)      │
│               │  2  Variables                            │  # Traduit depuis l'algorithme…     │
│ INSERTION     │  3      n, i : entier                    │  n = 0 …                            │
│ [Ecrire][Lire]│  ⊟5 Debut                                │                                     │
│ [Si…FinSi]…   │  6      Ecrire("Combien de notes ?")     │ ✓ Traduction à jour                 │
│ BOUCLES       ├──────────────────────────────────────────┴─────────────────────────────────────┤
│ [Pour…]…      │ Console │ Problèmes (2)                                      [effacer][×]      │
│ FONCTIONS     │ ▶ Exécution de « lecture.agc » · 14:02:11                                       │
│ [Absolu]…     │ ▸ Valeur de n : [__________________]   Entrée : valider · Échap : annuler       │
├───────────────┴─────────────────────────────────────────────────────────────────────────────────┤
│ ● En attente d'une saisie…              ✖ 0 erreur  ⚠ 0 avertissement   Ln 6, Col 9   Français  100 %  UTF-8 │
└─────────────────────────────────────────────────────────────────────────────────────────────────┘
```

- **Barre d'outils :**
  - icônes vectorielles Segoe Fluent / MDL2, nettes à tous les zooms et recolorées selon le thème ;
  - **Exécuter** est le bouton principal, en couleur d'accent.
- **Barre d'état :**
  - elle affiche l'état, le nombre d'erreurs et d'avertissements (cliquer pour ouvrir Problèmes), la position du curseur, la langue et le zoom ;
  - elle devient orange pendant une exécution.
- **Messages de confirmation.** Les messages « Fichier enregistré ! » et « Langue changée » ne sont plus des boîtes de dialogue bloquantes. Ils s'affichent quelques secondes dans la barre d'état.
- **Préférences mémorisées** (`%APPDATA%\AlgoCraft\preferences.json`) :
  - thème, langue et taille du texte ;
  - langage de traduction et panneaux affichés ;
  - taille de la fenêtre et 10 fichiers récents.

### Raccourcis clavier (aussi dans Aide › Raccourcis clavier)

| Action | Touche |
|---|---|
| Exécuter / Arrêter / Pas-à-pas / Vérifier | F5 / Maj+F5 / F10 / F7 |
| Nouveau fichier / Nouveau projet / Ouvrir / Enregistrer / Enregistrer sous | Ctrl+N / Ctrl+Maj+N / Ctrl+O / Ctrl+S / Ctrl+Maj+S |
| Fermer le fichier / Fichier suivant | Ctrl+W / Ctrl+Tab |
| Rechercher / Remplacer / Aller à la ligne | Ctrl+F / Ctrl+H / Ctrl+G |
| Commenter / Dupliquer / Supprimer la ligne | Ctrl+K (ou Ctrl+/) / Ctrl+D / Ctrl+Maj+K |
| Suggestions / Réindenter | Ctrl+Espace / Ctrl+Maj+F |
| Copier / couper la ligne entière | Ctrl+C / Ctrl+X **sans sélection** |
| Panneau latéral / Traduction / Console | Ctrl+B / Ctrl+T / Ctrl+J |
| Taille du texte | Ctrl+molette, Ctrl+plus / Ctrl+moins, Ctrl+0 |

---

## 2. Toutes les fonctionnalités existantes : où les trouver

Aucune fonctionnalité n'a été supprimée. Ce qui a changé de place ou de comportement est signalé par **⚑** et détaillé au §3.

| Fonctionnalité (version 2) | Version 3 |
|---|---|
| Éditeur `rtbCode` (RichTextBox), numéros `pnlNbLignes`, coloration par regex | `editeur` (classe **EditeurCode**, sur Scintilla) |
| Liste de suggestions `lstSuggestion` + `AutoCompletionService` | Autocomplétion de l'éditeur, avec les **mêmes données** (base LocalDB `SuggestionBLL`, squelettes de code compris) plus les variables et routines du programme ⚑ |
| Aide contextuelle au survol des mots-clés | Conservée (bulle Scintilla), plus la signature des fonctions intégrées quand on tape « ( » |
| Surlignage de la ligne en erreur + étiquette de correction | Vague sous le mot exact, point rouge dans la marge, message et conseil **sous la ligne**, liste **Problèmes** (double-clic pour aller à l'erreur) |
| Console `rtbConsole`, erreurs `rtbErreur` | Panneau du bas : **Console** (sortie, erreurs en rouge, saisie) et **Problèmes** |
| Bouton Tester | **Exécuter** (F5) + **Arrêter** (Maj+F5) ⚑ |
| Lire : boîte InputBox | Saisie dans la console ⚑ |
| Boutons d'insertion (Ecrire, Lire, Affectation, Si, Si/Sinon, Commentaire, Pour, Tant que, Répéter, Procédure, Fonction, Absolu, Racine, Cos, Sin, Tan, Max, Min, Puissance) | Palette « Insertion rapide », mêmes noms de boutons et de méthodes ⚑ |
| Onglets Boucles / Proc-Fonc / Fonctions Maths | Sections toujours visibles de la palette ⚑ |
| Annuler / Rétablir | Annulation native de Scintilla (illimitée, par groupe de frappe) |
| Fichier › Nouveau, Ouvrir, Enregistrer, Enregistrer sous, Quitter | Conservés, plus **Nouveau fichier**, **Fichiers récents**, ouverture multiple, glisser-déposer |
| Liste des fichiers du projet (`panelNomProjet`) | Panneau **Projet** + **onglets** au-dessus de l'éditeur (● = modifié) |
| Nouveau projet (FormNouveauProjet) | Inchangé (menu et bouton) |
| Ouvrir un exemple (9 exemples intégrés) | Conservé, plus les fichiers du dossier `Examples` ⚑ |
| Export texte / PDF / LaTeX / HTML | Fichier › Exporter (même contenu ; l'application propose ensuite d'ouvrir le fichier) |
| Traduction C, C++, C#, Python, Java, JavaScript → fenêtre FormCodeTraduit | Panneau **Traduction** intégré, mis à jour pendant la frappe ; la fenêtre reste accessible (bouton ⧉ ou Traduction › Ouvrir dans une fenêtre) ⚑ |
| Thèmes Black / White / Blue Night | Affichage › Thème : **Clair / Sombre / Nuit bleue** (mêmes éléments de menu) |
| Option › Partage, Algorigramme, Visualisation des tableaux, Pas-à-pas | Menu **Outils** (même nom interne `optionToolStripMenuItem`) et **Exécution › Pas-à-pas** ; boutons dans la barre d'outils |
| Langue › Français / Anglais (interface + traduction des mots-clés du code) | Conservée ; aussi via le bouton FR/EN et la barre d'état ⚑ |
| Aide en ligne, À propos (FormCredits) | Conservés ; plus **Raccourcis clavier** et **Mémo du langage** (algorithme commenté exécutable) |
| Association des fichiers .agc, ouverture par double-clic | Conservées ; le fichier passé en argument **s'ouvre vraiment** (l'ancienne méthode `OpenProject` affichait seulement une boîte de message) |
| Boutons de barre de titre personnalisés (Réduire / Agrandir / Fermer) | Barre de titre Windows native, colorée selon le thème ⚑ |

---

## 3. Changements de comportement à connaître (⚑)

1. **Exécution.** Elle se fait sur un thread séparé, avec une pile de 256 Mo pour la récursivité.
   - L'interface reste utilisable pendant l'exécution.
   - **Arrêter** interrompt une boucle infinie à tout moment.
   - Le temps de calcul maximal passe de 20 s à **60 s**. Le réglage `DureeMaxExecution` est dans `preferences.json` ; 0 = illimité.
2. **Lire.** Une ligne de saisie apparaît sous la console :
   - **Entrée** valide, **Échap** annule, et les flèches haut et bas rappellent les saisies précédentes ;
   - une saisie refusée est expliquée en rouge, puis redemandée.
   - La fenêtre **Pas-à-pas** utilise toujours sa boîte de saisie : elle n'a pas été modifiée.
3. **Palette d'insertion.**
   - Le modèle est inséré à la bonne indentation et le mot à remplacer (`condition`, `message`…) est **sélectionné**.
   - Le « `;` » qui était ajouté automatiquement après chaque instruction ne l'est plus : il était inutile et alourdissait le code.
   - Les modèles Procédure et Fonction utilisent maintenant une syntaxe valide pour le cœur v3. L'ancien `… Retourne entier` / `DebutFonction` est devenu `… : entier` avec `Retourne`.
4. **Exemples.** Un exemple s'ouvre dans un **nouvel onglet** au lieu de remplacer le code en cours (il n'y a donc plus de confirmation à donner).
5. **Traduction.**
   - Elle s'affiche dans le panneau de droite et suit la frappe.
   - Si l'algorithme contient une erreur, la dernière traduction valide reste visible et l'erreur est signalée en bas du panneau.
   - Les éléments du menu Traduction sélectionnent le langage et affichent le panneau.
6. **Changement de langue.**
   - La question « traduire le code ? » n'est posée que si les mots-clés du code sont dans l'autre langue (détection par `DetectorLangueCode`).
   - La traduction des mots-clés s'annule avec Ctrl+Z.
7. **Ctrl+C / Ctrl+X** copient la sélection ; **sans sélection**, ils copient ou coupent la ligne entière. Les éléments « Copier / Couper la ligne » et « Coller au-dessus de la ligne » restent dans le menu Édition.
8. **Fenêtres Algorigramme et Visualisation.** Elles ne sont plus des fenêtres MDI (le mode MDI a été retiré : les enfants MDI se retrouvaient cachés derrière les panneaux). Ce sont des fenêtres indépendantes, liées à la fenêtre principale.
9. **Autocomplétion.**
   - La base LocalDB est chargée **en arrière-plan** au démarrage : l'ouverture de la fenêtre n'attend plus SQL Server.
   - Si la base est indisponible, l'autocomplétion se limite aux mots-clés, aux fonctions intégrées et aux noms du programme. L'incident est noté dans le journal.

---

## 4. Code retiré (étape 5)

### 4.1 Dans `MainForm` (remplacé, pas de perte de fonctionnalité)

| Retiré | Raison / remplacement |
|---|---|
| `SetFormIcon`, `LoadIconFromFile`, `RefreshIcon`, `ForceTaskbarIcon`, `OnShown` (astuce TopMost), P/Invoke `WM_SETICON` | Quatre méthodes concurrentes pour l'icône : on garde `IconManager.SetFormIcon` + `FixTaskbarIcon` |
| `btnTestIcon_Click`, `TestDirectCTraducteur`, `btnTesterDEbug_Click`, `DebuguerClésManquantes` | Code de débogage (boîtes de message de test) |
| `Initialize()` | Copie morte d'une partie du code du concepteur, jamais appelée |
| `AppliquerTraduction(string)`, `ChangerLangue(string)`, `MettreAJourToolTips`, `ProposerTraductionAutomatique`, `ProposerChangementLangue`, `OpenAgc`, `GetFirstVisibleLineIndex`, `GetVisibleLineCount`, `aideToolStripMenuItem_Click` | Jamais appelées (ou corps vide) |
| `ColoriserTexte*`, `ColoriserMotCle`, `EstDejaColore`, P/Invoke `GetScrollPos`/`SetScrollPos`, `pnlNbLignes_Paint`, `MarkErrorLine`, `ClearErrorHighlights`, piles `historiqueUndo/Redo` | Remplacés par l'éditeur Scintilla (`EditeurCode`) |
| `AppliquerTheme(Color, Color)`, `button(...)`, `ThemeDefaut`, `AppliquerThemeWhite` | Remplacés par `ThemeManager.Appliquer` |
| `btnReduire/Agrandir/Fermer_Click`, `ActiverPanel`, `btnBoucles/ProcedFonction/FontionMath_Click` | Barre de titre native ; sections toujours visibles |
| Champ `_gestionnaireTraduction` (`GestionnaireTraductionHybride`, clé OpenAI) | Créé au démarrage mais jamais utilisé |
| Export PDF/LaTeX/HTML/texte, exemples intégrés | **Déplacés** (pas supprimés) dans `Metier/ServiceExport.cs` et `Metier/ExemplesIntegres.cs` |

### 4.2 Fichiers de l'application retirés de la compilation

Ces fichiers figurent dans `<Compile Remove>` de `algocraft.csproj` ; ils restent sur le disque :

- `EvaluateurExpression.cs`, `Variable.cs`, `Fonction.cs`, `Procedure.cs`, `Structure.cs`, `ExecutionContext.cs`, `SyntaxException.cs`, `AlgoCraftException.cs` : ancien interpréteur v2, remplacé par AlgoCraft.Core à l'étape 3.
- `Algo.cs` : classe vide.
- `IInputReader.cs`, `IOutputWriter.cs`, `IErrorWriter.cs` : interfaces jamais implémentées.
- `FormIntro.cs` / `.Designer.cs` / `.resx` : fenêtre jamais ouverte.

Pour les effacer définitivement, lancez **`supprimer-code-mort.ps1`** (à la racine). Il liste les fichiers et demande confirmation, et git permet de les récupérer.

> **Note pour le rapport UML :** ces classes disparaissent du diagramme de l'application. Si vous voulez montrer l'évolution v2 → v3, faites le diagramme de rétro-ingénierie **avant** de lancer le script.

### 4.3 Repéré mais non touché (autres projets — à décider ensemble)

- **Services :**
  - `AutoCompletionService` (lié à RichTextBox, plus utilisé) ;
  - `GestionnaireTraductionHybride`, `AITraducteurService`, `TraducteurLocalIntelligent`, `CacheTraduction` (jamais appelés).
- **Compilation :** `FunctionMapper`, `TranslationUtils`, `CodePostProcessor`, dossier `PseudoCode\`.
- **Projets et dossiers hors solution :** `AST`, `BaseInterpreter`, `algocraft_BLL`, `algocraft_DAL`, `SuggestionDAL`, `Regles`, `FormCodeTraduit.Designer.cs\` (dossier à la racine), `intro.mp4` en double.

---

## 5. Fichiers modifiés et ajoutés

Tous les fichiers ci-dessous sont dans `AlgoCraft version 2.0\`.

| Fichier | Statut | Rôle / pourquoi |
|---|---|---|
| `MainForm.cs` | réécrit | Démarrage, fichiers du projet, édition, thèmes, panneaux. Méthodes publiques conservées : `AjouterFichierProjet`, `ChargerFichier`, `OpenFile`, `CurrentProjectPath`, `GetNomsVariables`… |
| `MainForm.Designer.cs` | réécrit | Nouvelle disposition. Code de style concepteur : la fenêtre s'ouvre dans le concepteur VS |
| `MainForm.Execution.cs` | **nouveau** (partiel) | Exécution en arrière-plan, Arrêter, analyse pendant la frappe, traduction, outils |
| `MainForm.Langue.cs` | **nouveau** (partiel) | Français / anglais, traduction des mots-clés, palette d'insertion |
| `MainForm.resx` | vidé | Les images de l'ancienne disposition ne sont plus utilisées |
| `ThemeManager.cs` | réécrit | Thème complet + application récursive aux fenêtres + barre de titre sombre. L'ancienne API (`BackColor`, `ThemeChanged`, `AppliquerThemeWhite/Dark/BlueNight`…) est conservée |
| `Interpreteur.cs` | +1 propriété | `RecopierSaisies` : la console intégrée affiche elle-même la saisie |
| `FormCodeTraduit.cs` | retouché | Code coloré (VisionneuseCode), couleurs du thème, extension `.js` pour JavaScript, plus de boîtes « Succès » |
| `Program.cs` | retouché | Mode haute résolution (PerMonitorV2), erreurs non gérées vers le journal unique |
| `algocraft.csproj` | retouché | Paquet **Scintilla5.NET 7.1.1**, code mort exclu, fichiers partiels groupés sous MainForm |
| `Interface\EditeurCode.cs` | nouveau | Éditeur de pseudo-code. **Tout l'usage de l'API Scintilla est concentré ici** et dans `VisionneuseCode.cs` |
| `Interface\VisionneuseCode.cs` | nouveau | Affichage coloré du code traduit (lexers Python et C-like) |
| `Interface\ConsoleExecution.cs` | nouveau | Console thread-safe à tampon (aucun gel même avec des milliers de lignes) + saisie intégrée |
| `Interface\PanneauProblemes.cs` | nouveau | Liste des erreurs et avertissements (gravité, position, message, conseil) |
| `Interface\PanneauTraduction.cs` | nouveau | Traduction intégrée : sélecteur de langage, copier, enregistrer, fenêtre |
| `Interface\BarreRecherche.cs` | nouveau | Rechercher / Remplacer |
| `Interface\Controles.cs` | nouveau | `BoutonModerne`, `BoutonIcone`, `BarreOnglets`, `EnTetePanneau`, `PanneauBordure` |
| `Interface\Theme.cs` | nouveau | Palettes Clair / Sombre / Nuit bleue (interface + éditeur + coloration) |
| `Interface\RenduModerne.cs` | nouveau | Dessin plat des menus et barres aux couleurs du thème |
| `Interface\Icones.cs` | nouveau | Icônes vectorielles (police de symboles Windows), sans fichier image |
| `Interface\Libelles.cs` | nouveau | Tous les textes de l'interface en français et en anglais |
| `Metier\ServiceExport.cs` | nouveau | Exports PDF / LaTeX / HTML / texte (sortis de MainForm, résultat identique) |
| `Metier\ExemplesIntegres.cs` | nouveau | Exemples intégrés + algorithme d'accueil (sortis de MainForm) |
| `Metier\Preferences.cs` | nouveau | Réglages mémorisés (JSON) |
| `Metier\Journal.cs` | nouveau | Journal unique `%LOCALAPPDATA%\AlgoCraft\algocraft.log` ; erreurs expliquées à l'utilisateur |

À la racine de la solution : `supprimer-code-mort.ps1`, `ETAPE4_5_INTERFACE.md` et `docs\captures-etape4\` (aperçus).

### Architecture après l'étape 5

```
MainForm (orchestration seulement)
 ├─ EditeurCode / VisionneuseCode ── Scintilla5.NET
 ├─ ConsoleExecution ◄── SortieConsole/SortieErreurs ◄── Interpreteur (thread d'exécution) ── AlgoCraft.Core
 ├─ PanneauProblemes ◄── Compilateur.Analyser (pendant la frappe) / DerniersDiagnostics (après exécution)
 ├─ PanneauTraduction ── AlgoCraft.Core.Generation.Traducteur
 ├─ ServiceExport, ExemplesIntegres, Preferences, Journal   (dossier Metier : aucune dépendance à l'interface)
 └─ ThemeManager + Theme + RenduModerne + Libelles           (apparence et textes)
```

**Gestion des exceptions :**
- **Erreurs de l'algorithme** (syntaxe, exécution) : affichées à l'élève (vague, message, console, Problèmes).
- **Échecs d'une action** (ouvrir, enregistrer, exporter…) : boîte de dialogue claire + détail dans le journal.
- **Anomalies sans conséquence** (police absente, préférences illisibles…) : journal seulement.
- **Exceptions non prévues** : interceptées par `Program`, journalisées et expliquées.

---

## 6. Ouvrir, compiler et lancer dans Visual Studio 2022

1. Ouvrez `AlgoCraft version 2.0.sln`.
2. **Restaurez les paquets NuGet.** Clic droit sur la solution › *Restaurer les packages NuGet*. Cela télécharge **Scintilla5.NET 7.1.1** (les DLL natives Scintilla et Lexilla sont incluses).
   - Si la version 7.1.1 est introuvable : *Gérer les packages NuGet* › onglet *Mises à jour* › installez la dernière version de **Scintilla5.NET** dans le projet `algocraft`. Si des noms ont changé entre versions, les seuls fichiers concernés sont `Interface\EditeurCode.cs` et `Interface\VisionneuseCode.cs`.
3. **Générer › Régénérer la solution** (Ctrl+Maj+B).
4. Projet de démarrage : `algocraft`, puis **F5**.
5. Tests : *Test › Explorateur de tests › Exécuter tout*. Les 71 tests du cœur et les 8 tests historiques ne dépendent pas de l'interface.
6. Facultatif : lancez `supprimer-code-mort.ps1` (§4.2), puis régénérez.

**En cas de problème :**
- **Erreurs de compilation** : copiez la fenêtre *Liste d'erreurs* (colonnes Code, Description, Fichier, Ligne) et envoyez-la-moi.
- **Problème à l'exécution** : envoyez le fichier `%LOCALAPPDATA%\AlgoCraft\algocraft.log`.
- **Revenir à l'ancienne fenêtre** : votre dépôt git permet de revenir au commit précédent.

---

## 7. Ce qui a été vérifié ici

- **Compilation de toute l'interface :**
  - cœur, Interpreteur, MainForm, nouveaux contrôles, FormCodeTraduit ;
  - les fenêtres existantes (FormPasAPas, FormAlgorigramme, FormVisualisationTableaux, FormPartage, FormNouveauProjet, FormCredits) ;
  - contre les assemblages de référence WinForms (.NET Framework 4.8 / Mono), avec une **copie exacte des signatures de Scintilla5.NET 7.1.1** relevées dans ses sources ;
  - résultat : **0 erreur, 0 avertissement** dans le nouveau code.
  - Limite : les API propres à .NET 8 n'ont pas pu être compilées ici (`PlaceholderText`, `SetHighDpiMode`, `LogicalToDeviceUnits`…). Elles sont standard.
- **21 scénarios exécutés automatiquement** dans la vraie fenêtre (sous Mono), **tous réussis** :
  - ouverture d'un fichier et remplacement de l'accueil ;
  - saisie dans la console (refus de « abc », puis 16 → « Dans un an : 17 ») ;
  - **boucle infinie arrêtée** par le bouton Arrêter, interface restée réactive ;
  - erreur d'exécution (division par zéro) soulignée à la bonne ligne et listée ;
  - insertion d'un modèle Si à la bonne indentation ;
  - traduction Java, fermeture d'un fichier, thème sombre ;
  - réindentation et niveaux de repli contrôlés sur le mémo et sur l'algorithme d'accueil.
- **Algorithmes intégrés :** l'algorithme d'accueil et le **Mémo du langage** s'exécutent et se traduisent sans erreur (Python, C, Java).
- **Captures d'écran de contrôle** (`docs\captures-etape4\`). Elles ont été prises sous Linux : les polices sont différentes, les icônes y apparaissent comme des points (la police de symboles Windows est absente) et l'éditeur y est une imitation simplifiée de Scintilla. **Sous Windows, le rendu est plus fin.**

## 8. Reste à faire

- **Rendu Windows réel :**
  - confirmer la compilation .NET 8 et le rendu dans VS 2022 (étape à faire de votre côté) ;
  - ajuster les détails visuels selon vos retours.
- **Autres fenêtres :**
  - harmoniser l'apparence de FormPasAPas, FormAlgorigramme, FormVisualisationTableaux, FormPartage, FormNouveauProjet, FormCredits et SplashForm ;
  - elles fonctionnent mais gardent leur style d'origine (seule FormCodeTraduit a été refaite) ;
  - FormPasAPas pourrait utiliser l'éditeur et la console intégrés.
- **Code mort des autres projets** (§4.3) : à valider ensemble.
- **Décisions en attente :**
  - bibliothèque PDF : iTextSharp est sous licence AGPL ; PdfSharp (licence MIT) est proposé ;
  - installateur : `.vdproj` ou Inno Setup.
- **Version de .NET :** .NET 8 n'est plus maintenu après le 10 novembre 2026. Il faudra prévoir le passage à .NET 10 (LTS), sans modification de code attendue.

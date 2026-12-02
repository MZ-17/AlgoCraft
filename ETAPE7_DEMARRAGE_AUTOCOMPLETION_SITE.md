# AlgoCraft — Étape 7 : écran de démarrage, autocomplétion, site web

Livraison du 11 novembre 2026. Les noms des classes existantes sont conservés. La nouvelle classe est signalée par **(nouveau)**, pour le rapport UML.

> ⚠️ **À compiler dans Visual Studio.** Mon environnement n'a ni SDK .NET ni accès à NuGet, je n'ai donc pas pu compiler. Ce qui a été vérifié :
> - la syntaxe C# des fichiers modifiés, avec un analyseur C# : 0 erreur ;
> - chaque appel à Scintilla, comparé au code source de Scintilla.NET : `Insert`/`Delete`, `Lines[n].Height`, `CallTipSetHlt`, `UpdateChange.VScroll`, indicateurs…
>
> S'il reste des erreurs, envoyez-moi la **Liste d'erreurs**.

## 1. Écran de démarrage (`SplashForm.cs`, réécrit ; `Program.cs`)

**Avant**, l'écran affichait des particules, des orbites et de faux messages (« Chargement des modules IA… »). Il durait près de 3 s **avant** même que la fenêtre principale commence à se construire.

**Maintenant**, c'est un petit écran sobre aux couleurs du logo (bleu nuit et or) :
- un monogramme « AC » et le nom AlgoCraft ;
- une phrase de présentation ;
- une barre de progression d'un trait.

**La fenêtre principale se construit pendant son affichage** :
- `Program` passe la création de `MainForm` à `new SplashForm(() => …)` ;
- l'écran n'ajoute que ses fondus, environ 0,3 s, avec un affichage minimal de 0,7 s pour éviter un clignotement ;
- après la préparation, Échap ou un clic le ferme tout de suite.

Points inchangés et points ajoutés :
- `ShowDialog()` renvoie toujours `OK` ;
- une erreur pendant la préparation est rapportée par `Program`, comme avant ;
- les coins sont arrondis nativement sous Windows 11.

## 2. Références à AlgoTeach

Aucun texte « AlgoTeach » ne restait dans le code. Les dernières traces étaient des **images** :
- `Resources\AlgoCraft_rounded.png` et `AlgoCraft_rounded1.png` affichaient le logo « AlgoTeach ». Elles sont remplacées par le vrai logo AlgoCraft, avec le même nom de fichier pour ne rien casser.
- La ressource `intro` (`Resources\intro.mp4`, 42 Mo, ancienne vidéo d'introduction) est retirée de `Properties\Resources.resx` et `Resources.Designer.cs`. Elle n'était plus utilisée depuis l'étape 5, mais restait **incorporée dans l'exécutable**, d'où un `AlgoCraft.dll` de 45 Mo. Le fichier reste sur le disque.

## 3. Autocomplétion (refonte complète)

Fichiers :
- `Interface\EditeurCode.Autocompletion.cs` (réécrit) ;
- `Interface\ListeAutocompletion.cs` **(nouveau)** ;
- `Interface\EditeurCode.cs` (une ligne dans `ProcessCmdKey`).

### Recherche approchée
Les accents et les majuscules sont ignorés. Il suffit de taper quelques lettres du nom, dans l'ordre :
- `fp` trouve `FinPour` ;
- `ecr` trouve `Ecrire` ;
- `pour` trouve aussi `FinPour`.

Les fonctions intégrées se retrouvent aussi par leurs autres noms : `sqrt` propose `Racine`, `abs` propose `Absolu`. Les mots-clés se retrouvent par leur nom dans l'autre langue : `if` propose `Si`.

L'ordre de la liste suit, dans cet ordre de priorité :
1. la qualité de la correspondance (début du nom, début d'une partie du nom, lettres dans l'ordre) ;
2. les propositions déjà choisies pendant la session ;
3. l'ordre du contexte (la fermeture du bloc ouvert d'abord, etc.).

### Nouvelle liste (`ListeAutocompletion`)
La liste native de Scintilla n'affichait qu'une ligne de texte par proposition. Elle est remplacée par une liste dessinée aux couleurs du thème :
- **une pastille par nature** : mot-clé, modèle, variable, paramètre, fonction, type, champ… ;
- **les lettres retrouvées** en gras, dans la couleur d'accent ;
- **le type à droite** : `entier`, `→ reel`, `procédure`… ;
- **un panneau de description** sous la liste : signature, explication, aperçu du code inséré pour un modèle. Ctrl+Espace l'affiche ou le masque ;
- un pied avec les raccourcis et la position (`3 / 12`) ;
- la souris est prise en charge : survol, clic, double-clic pour insérer, molette.

Comme avant, la fenêtre ne prend jamais le focus.

### Modèles à champs
Les modèles `Si`, `Si … Sinon`, `Pour`, `Pour … pas`, `TantQue`, `Repeter`, `Fonction`, `Procedure`, `Structure` et `Algorithme (squelette complet)` s'insèrent avec des **champs** encadrés : condition, compteur, bornes, nom, type…
- **Tab** passe au champ suivant ;
- **Maj+Tab** revient au précédent ;
- **Échap** quitte le modèle.

Les champs suivent la frappe. Après le dernier champ, le curseur se place dans le corps du bloc.

Les appels sont aussi des modèles : `Puissance(${1:x}, ${2:n})` pour une fonction intégrée, et les paramètres réels pour une routine de l'utilisateur.

En début de ligne :
- une variable donne `x <- ` ;
- un tableau donne `t[i] <- ` ;
- une structure donne `p.`, et la liste des champs s'ouvre aussitôt.

### Aide aux arguments
La signature s'affiche à `(`, au-dessus de la ligne, pour ne pas cacher la liste. **L'argument en cours est mis en valeur** à chaque virgule.

### Comportements soignés
- Quand le mot tapé est déjà complet (`Fin`, `Sinon`…), la liste se ferme, pour qu'Entrée passe simplement à la ligne.
- La liste se ferme quand on fait défiler le texte, déplace la fenêtre, change de ligne ou d'application.
- La palette d'insertion rapide de `MainForm` utilise `InsererModele` comme avant : les anciens modèles avec `|` et les mots de remplissage fonctionnent toujours.

## 4. Site web (`site-web\`)

Refonte complète de `index.html`, `css/style.css`, `js/main.js`, `img/favicon.svg`, et des styles de `manuel.html`. La direction artistique est décrite en tête de `style.css` :
- **ambiance** : une page de manuel d'algorithmique imprimée, avec papier crème, encre bleu nuit et le code présenté comme un listing de livre ;
- **typographies** : Newsreader (titres) et IBM Plex Sans (texte). Les listings utilisent la police à chasse fixe du système ;
- **palette** : bleu nuit `#14213D` comme couleur principale, or `#B5832A` comme accent, utilisé pour les filets, les numéros et les repères. Le reste est en neutres.

Ce qui a été retiré :
- le dégradé du titre ;
- la bande de chiffres, qui contenait un « 25+ » inexact : il y a 22 fonctions intégrées ;
- les 8 cartes identiques à icône ;
- les avatars à initiales colorées ;
- les animations d'apparition ;
- les émojis des boutons ;
- le favicon, qui portait des métadonnées d'image générée.

Ce qui a été corrigé :
- `AlgoCraft version 2.0.exe` devient `AlgoCraft.exe` dans les instructions d'installation.

Tout le contenu vient de l'ancien site ou de l'application. Les exemples (`js/exemples.js`, produits par l'application) ne sont pas modifiés.

Le manuel (section Autocomplétion) décrit la nouvelle autocomplétion. Il est mis à jour à la fois dans `site-web\manuel.html` et dans `AlgoCraft version 2.0\Docs\manuel.html`.

## 5. Aide › Voir le site

- Le menu s'appelle **« Voir le site »** (Maj+F1). En anglais : « Visit the website ».
- `Liens.OuvrirSite()` (dans `Metier\Liens.cs`) ouvre `Liens.SiteWeb`. Si l'ordinateur est hors ligne, il ouvre la **copie du site livrée avec l'application** : `algocraft.csproj` copie `site-web` dans `Docs\site`.
- Les boutons « En savoir plus » et « Télécharger » de la fenêtre À propos, ainsi que les menus Télécharger et Nous contacter, passent aussi par `OuvrirSite`.
- Adresse actuelle : `https://algo-craft-ten.vercel.app/`, définie à un seul endroit (`Liens.SiteWeb`). Pour que le menu mène au nouveau site, publiez le dossier `site-web` à cette adresse (voir `site-web\README.md`), ou indiquez la bonne adresse dans `Liens.SiteWeb`.

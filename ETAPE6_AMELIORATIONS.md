# AlgoCraft — Étape 6 : corrections, refonte des fenêtres, manuel et site web

Cette note accompagne la livraison du 6 novembre 2026. Pour chaque point demandé, elle dit ce qui a changé, dans quel fichier, et pourquoi.

La section **« Fonctionnalités modifiées ou déplacées »** liste tout ce qui ne se comporte plus exactement comme avant. Aucune fonctionnalité n'a été supprimée.

Les noms de classes existants sont conservés (`FormAlgorigramme`, `FormVisualisationTableaux`, `FormPartage`, `FormCredits`, `SplashForm`, `Interpreteur`, `EditeurCode`…), ainsi que leurs constructeurs publics. Les nouvelles classes sont signalées par **(nouveau)**, pour le rapport UML.

---

## 1. Écran de chargement : « AlgoCraft » → « AlgoCraft »

| Fichier | Modification |
|---|---|
| `SplashForm.cs` | Le nom dessiné est « AlgoCraft » (variables `fontCraft`, `sCraft`, `craftRect`), et le copyright est « © 2026 AlgoCraft ». |
| `FormCodeTraduit.Designer.cs` | Le titre de la fenêtre est « Code Traduit - AlgoCraft ». |

**Pourquoi :** l'ancien nom du projet était resté dans le dessin de l'écran de chargement.

`FormIntro.cs` contient encore « AlgoCraft », mais ce fichier est exclu de la compilation depuis l'étape 5 (code mort).

## 2. Manuel d'utilisation complet (menu Aide)

- **`Docs\manuel.html` (nouveau)** : manuel complet en HTML, qui couvre les 16 parties de l'application :
  - installation ;
  - interface ;
  - fichiers ;
  - éditeur et autocomplétion ;
  - langage complet (types, conditions, boucles, tableaux, structures, fonctions et procédures, passage par référence, opérateurs, fonctions intégrées, mots-clés anglais) ;
  - exécution, console, pas-à-pas, onglets Problèmes et Variables ;
  - traduction ;
  - algorigramme ;
  - visualisation des tableaux ;
  - partage ;
  - exemples ;
  - thèmes et préférences ;
  - raccourcis ;
  - questions fréquentes ;
  - à propos.

  Le manuel offre un sommaire fixe, une recherche instantanée, le thème clair ou sombre automatique et une mise en page pour l'impression.
- **`algocraft.csproj`** : le manuel est copié à côté de l'exécutable (`CopyToOutputDirectory`).
- **Menu Aide**, généré par `gen_designer.py` dans `MainForm.Designer.cs` :
  - **Manuel d'utilisation (F1)** ;
  - Mémo du langage ;
  - Raccourcis ;
  - **Site web d'AlgoCraft (Maj+F1)** ;
  - **Télécharger la dernière version** ;
  - **Nous contacter** ;
  - À propos.
- **`Metier\Liens.cs` (nouveau)** :
  - centralise l'adresse du site (`Liens.SiteWeb`), qu'il suffit donc de changer à un seul endroit ;
  - ouvre les liens (`UseShellExecute`, obligatoire en .NET 8) ;
  - ouvre le manuel local, ou celui du site si le fichier manque.

**Pourquoi un fichier HTML ?** Il s'ouvre partout sans dépendance, se lit, se recherche et s'imprime facilement. Le même fichier est publié sur le site web.

## 3. Autocomplétion (point crucial)

Fichier **`Interface\EditeurCode.Autocompletion.cs` (nouveau, partie de `EditeurCode`)**. L'ancienne région d'autocomplétion de `EditeurCode.cs` a été remplacée.

- **Propositions selon le contexte**, calculées à partir de l'arbre syntaxique (`DefinirProgramme`) :
  - **en début de ligne**, la fermeture attendue du bloc ouvert passe en premier (`FinPour`, `FinSi`…), puis les instructions, les variables et les procédures. Les mots de déclaration (`Fonction`, `Debut`…) ne sont pas proposés à l'intérieur d'un bloc ;
  - **dans une condition**, `Alors` et `Faire` passent en premier, puis les valeurs, les fonctions et les opérateurs logiques ;
  - **après `:`**, seuls les types sont proposés ;
  - **après `p.`**, les champs de la structure ;
  - **la routine courante** est prise en compte : ses paramètres et variables locales sont proposés.
- **Insertion intelligente** :
  - un modèle de bloc complet est inséré (`Si … Alors` / `FinSi`), avec le curseur placé au bon endroit ;
  - pour une variable en début de ligne, `x <- ` est inséré ;
  - pour une fonction, `Nom()` est inséré, puis sa **signature** s'affiche ;
  - une fermeture est automatiquement désindentée.
- **Pastilles de couleur** selon la nature de la proposition (mot-clé, modèle, variable, paramètre, constante, fonction, procédure, type, champ, fonction intégrée).
- **Description** de la proposition sélectionnée, affichée au-dessus de la ligne.
- **Info-bulle au survol** d'un nom : sa déclaration.
- Si le préfixe tapé contient des accents, les formes accentuées sont proposées. En mode anglais, ce sont les noms anglais des fonctions intégrées.
- Les suggestions de la base LocalDB restent proposées, en dernier.

13 tests automatiques couvrent ces comportements (`verif/autoc`), et tous réussissent.

## 4. Croix de fermeture des onglets et bouton « Effacer la console »

- **`Interface\Controles.cs`, `BarreOnglets`** :
  - chaque onglet de fichier a une **croix ×**. Pour un fichier modifié, un point ● la remplace (la croix revient au survol) ;
  - le **clic milieu** ferme aussi l'onglet ;
  - l'onglet actif est marqué d'une barre d'accent ;
  - une info-bulle affiche le chemin du fichier.

  Le clic droit propose : Fermer, **Fermer les autres**, **Copier le chemin**, **Afficher dans l'Explorateur**.
- **Effacer la console** : l'ancien petit bouton-icône se confondait avec le bouton de fermeture du panneau. C'est désormais :
  - un bouton **avec libellé « Effacer »** et une icône ;
  - séparé du bord par une marge et un trait vertical ;
  - visible **uniquement sur l'onglet Console**.

  Le bouton qui replie le panneau est maintenant un **chevron ⌄**, avec l'info-bulle « Replier le panneau (Ctrl+J) ».

## 5. Traduction anglaise des fonctions et procédures

**`AlgoCraft.Core\Lexique\TraducteurMotsCles.cs` (nouveau)** remplace les dictionnaires de remplacement de texte de `Interpreteur.cs`.

**Pourquoi :** l'ancien remplacement mot à mot cassait les routines. Il traduisait les noms de variables (`debut`, `fin`, `pas`…), laissait `FinFonction` ou `Retourne` sans traduction, et confondait `à` et `de` avec du texte.

Le nouveau traducteur travaille sur les **jetons** de l'analyseur lexical :
- les textes entre guillemets et les commentaires ne sont jamais touchés ;
- les noms déclarés par l'utilisateur ne sont jamais touchés, même s'ils ressemblent à un mot-clé (`debut <- 1`) ;
- il gère les mots composés (`Fin Si`, `Tant que`, `Jusqu'à ce que`, `Sinon Si`) ;
- il traduit selon le contexte :
  - `Pour i allant de 1 à n pas 2` ↔ `For i from 1 to n step 2` ;
  - `tableau[..] de` ↔ `array[..] of` ;
  - `Retourne x` ↔ `Return x` ;
  - `DebutFonction` → `Begin` ;
- les fonctions intégrées sont traduites (`Racine(` ↔ `Sqrt(`) ;
- la casse est respectée.

`Interpreteur.TraduireVersAnglais` et `TraduireVersFrancais` gardent leur nom et délèguent à ce traducteur.

Tests ajoutés dans `AlgoCraft.Core.Tests\TestsTraductionMotsCles.cs` :
- aller-retour sur les 20 algorithmes de référence ;
- fonctions et procédures ;
- contextes.

Les **73 tests du cœur** réussissent.

Nouveau menu **Édition › Mots-clés en anglais / en français** : il convertit le code de l'éditeur, et l'opération s'annule d'un seul Ctrl+Z.

## 6. Visuel des boutons

- **`BoutonModerne`** a été redessiné :
  - ombre douce ;
  - bordure d'accent au survol ;
  - léger enfoncement au clic ;
  - nouvelles propriétés `Pastille` (point de couleur) et `AlignerAGauche`.
- **Palette d'insertion rapide** :
  - deux colonnes de même largeur ;
  - libellés raccourcis ;
  - pastille de couleur par catégorie (instructions, boucles, routines, maths), aux couleurs de la coloration syntaxique ;
  - barre latérale élargie à 270 px.
- Les fenêtres secondaires partagent la même barre d'outils et les mêmes boutons :
  - `Interface\FenetreOutils.cs` **(nouveau)** contient `BarreOutils` et `FenetreOutils` ;
  - `EnTeteFenetre` et `DemandeSaisie` sont aussi **(nouveaux)**.

## 7. Algorigramme (`FormAlgorigramme.cs`, refait)

**Avant :** des expressions régulières lisaient le code ligne par ligne, et le dessin, une simple suite de cases sans branches ni retours de boucle, s'affichait dans un navigateur intégré.

**Maintenant** : `Interface\Algorigramme.cs` **(nouveau : `Algorigramme`, `VueAlgorigramme`)** construit un **organigramme normalisé à partir de l'arbre syntaxique** :
- les formes normalisées (terminal, traitement, entrée/sortie, décision, préparation, appel de procédure) ;
- un **Si** a ses branches « Oui » et « Non » côte à côte, qui se rejoignent ; un **SinonSi** est imbriqué ;
- **TantQue** et **Pour** ont leur flèche de retour, **Répéter** a son test en fin de boucle ;
- **un diagramme par fonction ou procédure**, au choix dans une liste ;
- un dessin natif aux couleurs du thème, sur un fond pointillé, avec des ombres légères et une légende ;
- zoom (boutons, Ctrl+molette, Ctrl+0 pour ajuster), déplacement à la souris ou au clavier ;
- **export PNG** (haute résolution), **export SVG** (vectoriel) et copie dans le presse-papiers ;
- **Actualiser (F5)**, qui relit le code de l'éditeur ;
- un message clair si le code contient une erreur.

Le constructeur `FormAlgorigramme(string code, float initialScale = 1.0f)` est conservé. `initialScale` sert maintenant de zoom minimal, car le diagramme s'ajuste d'abord à la fenêtre.

## 8. Visualisation des tableaux (`FormVisualisationTableaux.cs`, refaite)

**Avant :** la fenêtre avait son propre mini-interpréteur, qui ne gérait que des entiers et une partie de la syntaxe.

**Maintenant**, elle utilise le **vrai moteur d'exécution** (`MoteurExecution.AvantInstruction`). L'exécution est enregistrée étape par étape (jusqu'à 20 000 étapes), puis **rejouée** :
- lecture et pause (Espace), à une vitesse de 0,25× à 10× ;
- étape précédente ou suivante (← →), début ou fin ;
- un curseur de temps ;
- les tableaux à 1, 2 ou 3 dimensions **de tout type**, avec leurs indices, et **les cases modifiées en couleur** ;
- la ligne de code en cours ;
- les variables (celles qui changent sont en gras) ;
- la console jusqu'à l'étape affichée.

Les entrées de l'algorithme se saisissent à l'avance, ou dans une petite fenêtre aux couleurs du thème s'il en manque.

## 9. Partager le code (`FormPartage.cs` refait, `FormPartage.Designer.cs` réduit)

Trois étapes, aux couleurs du thème :
1. **Quoi** :
   - le code actuel ;
   - un fichier .agc ;
   - **le code traduit**, en Python, C, C++, C#, Java, JavaScript, ou en pseudo-code avec mots-clés anglais ou français ;
   - **un fichier traduit**, déjà enregistré (.py, .c, .cpp, .cs, .java, .js).
2. **Aperçu** : le contenu exact qui sera envoyé, coloré, avec un message d'accompagnement modifiable.
3. **Canaux** :
   - WhatsApp, Telegram et Gmail (mêmes adresses qu'avant) ;
   - **e-mail** (mailto) ;
   - **copie** dans le presse-papiers ;
   - **enregistrement** d'une copie dans un fichier.

Les liens ont une longueur limitée. Pour un code trop long, AlgoCraft le copie automatiquement et invite l'utilisateur à le coller.

Le constructeur `FormPartage(string contenuCode, Form mdiParent = null)` est conservé.

## 10. À propos (`FormCredits.cs`, refait)

La fenêtre comporte :
- un bandeau dégradé avec le logo et la version ;
- le texte de présentation ;
- l'enseignant et les deux promotions, sous forme de cartes avec initiales ;
- des couleurs qui suivent le thème ;
- les boutons **En savoir plus** (ouvre le site), **Manuel** et **Télécharger**.

**Toutes les informations d'origine sont conservées à l'identique :** noms, promotions, enseignant, texte.

## 11. Améliorations générales (`MainForm.Ameliorations.cs`, nouveau fichier partiel)

| Amélioration | Pourquoi |
|---|---|
| **Onglet Variables** dans le panneau du bas : type et valeur finale de chaque variable après l'exécution (double-clic pour copier). | On vérifie un résultat sans ajouter de `Ecrire`. |
| **Panneau Structure** dans la barre latérale : l'algorithme, chaque fonction ou procédure avec ses paramètres, et le programme principal. Un clic va à la ligne, et l'élément où se trouve le curseur est mis en évidence. | On se repère dans les longs algorithmes. |
| **Reprise de la session** : les fichiers ouverts à la fermeture sont rouverts au démarrage, avec le même fichier actif (`Preferences.Session`, `SessionActif`). | On reprend son travail tel qu'on l'a laissé. |
| **Édition › Mots-clés en anglais / en français** | Voir le point 5. |
| **Aide › Site web, Télécharger, Nous contacter** | Lien avec le site (point 12). |

## 12. Site web de présentation (`site-web\`, nouveau)

C'est un site statique prêt pour Vercel, qui peut remplacer `algo-craft-ten.vercel.app` (voir `site-web\README.md`). Il comporte :
- **une page d'accueil** avec un aperçu de l'application ;
- **les fonctionnalités** ;
- **6 exemples réels** : code en FR ou EN, sortie console, Python, Java et algorigramme. Tout a été produit par AlgoCraft lui-même ;
- **le téléchargement** ;
- **l'équipe** ;
- **une FAQ** ;
- **un formulaire de contact** ;
- **le manuel** ;
- un thème clair ou sombre, et une mise en page adaptée au mobile.

À compléter dans **`site-web\js\config.js`** :
- `FORMULAIRE_ENDPOINT` : l'adresse d'un service de formulaires, par exemple Formspree ;
- ou `CONTACT_EMAIL`.

Tant qu'aucun des deux n'est renseigné, le formulaire l'indique. Aucune adresse n'a été inscrite à votre place.

`publier-application.ps1` (nouveau, à la racine de la solution) fabrique l'archive autonome `AlgoCraft-2.19-win-x64.zip` et la copie dans `site-web\telechargements\`.

Le bouton **En savoir plus** (À propos) et les éléments du menu Aide ouvrent ce site.

---

## Fonctionnalités modifiées ou déplacées (à connaître)

1. **F1** ouvre désormais le **manuel**. L'ancienne « Aide en ligne » (le site) est devenue **Aide › Site web d'AlgoCraft**, avec le raccourci **Maj+F1**. Le gestionnaire `aideToolStripMenuItem1_Click` est inchangé.
2. **Au démarrage**, si des fichiers étaient ouverts lors de la dernière fermeture, ils sont rouverts **à la place** de l'algorithme d'accueil. L'accueil reste affiché au premier lancement, ou si ces fichiers n'existent plus.
3. **Algorigramme** : le navigateur intégré (WebBrowser) n'est plus utilisé. Le zoom et l'export SVG existent toujours, et l'export PNG ainsi que la copie s'y ajoutent.
4. **Visualisation des tableaux** : le mini-interpréteur interne est retiré au profit du vrai moteur. Tout ce qu'il savait faire est toujours possible, et bien plus.
5. **Partage** :
   - la fenêtre sans bordure, avec son animation de fondu, devient une fenêtre normale aux couleurs du thème ;
   - les boutons radio deviennent des cartes ;
   - le message « Le code est prêt à être partagé », qui n'avait aucun autre effet, est remplacé par l'aperçu.
6. **Interpréteur** : les anciens dictionnaires de traduction des mots-clés sont retirés et remplacés par `TraducteurMotsCles`. Les méthodes publiques sont inchangées.
7. **Palette** : libellés plus courts (« Si…Sinon » au lieu de « Si … Sinon … FinSi »…). Le modèle inséré est inchangé.

## Vérifications effectuées

- Compilation complète de l'interface : 0 erreur.
- Tests du cœur : **73/73**.
- Tests fonctionnels de l'interface : **21/21**.
- Tests d'autocomplétion : **13/13**.
- Captures des nouvelles fenêtres en thème clair et sombre.
- Rendu du site vérifié dans Chrome.

À faire de votre côté :
1. Recompiler dans Visual Studio 2022.
2. Lancer `publier-application.ps1`.
3. Compléter `site-web\js\config.js`.
4. Déployer le dossier `site-web`.

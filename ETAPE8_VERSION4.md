# Étape 8 — AlgoCraft 4.11

Neuf améliorations (propositions 2 à 11), plus la taille des icônes.

## Ce qui change pour l'utilisateur

| # | Fonction | Où / comment |
|---|----------|--------------|
| 2 | **Corrections automatiques** des erreurs | Problèmes › « Corriger : … », ou `Ctrl+.` dans l'éditeur |
| 3 | **Tableau de suivi** pendant le pas-à-pas, exportable | Fenêtre pas-à-pas › onglet « Tableau de suivi » › Copier / Exporter CSV |
| 4 | **Points d'arrêt** | Clic dans la marge ou `F9` ; puis `F5` continuer, `F10` ligne suivante |
| 5 | **Formater le code** | Édition › Formater le code, `Ctrl+Maj+F` |
| 6 | **Renommer** une variable partout | `F2` |
| 7 | **Aller à la définition** | `F12` ou `Ctrl` + clic |
| 8 | **Récupération après plantage** | automatique (copie toutes les 30 s) |
| 9 | **Page d'accueil** | au démarrage, et Fichier › Page d'accueil |
| 10 | **Mode présentation** | `F11` (ou Affichage › Mode présentation), `Échap` pour revenir |
| 11 | **Mises à jour automatiques** | au démarrage (1 fois par jour) et Aide › Rechercher des mises à jour… |

Les icônes de la barre d'outils et des menus suivent maintenant la mise à l'échelle de Windows (125 %, 150 %…).

## Fichiers

**AlgoCraft.Core** (testable sans interface)
- `Diagnostics/Correctif.cs` *(nouveau)* : un correctif calcule la zone à remplacer ; l'éditeur l'applique en une opération annulable.
- `Diagnostics/Diagnostic.cs` : `Diagnostic.Correctifs`, `Avec(...)`, `Suggestions.Meilleur`.
- `Syntaxe/AnalyseurSyntaxique.cs`, `Semantique/AnalyseurSemantique.cs` : correctifs joints aux erreurs (Alors manquant, FinSi/FinPour manquant ou en trop, `=` au lieu de `<-`, `<-` dans une condition, fautes de frappe, variable ou compteur non déclaré, `pas -1`, texte seul).
- `Outils/Formateur.cs` *(nouveau)* : mise en forme. Le résultat est vérifié jeton par jeton : si le sens changeait, le code est laissé tel quel.
- `Outils/Navigation.cs` *(nouveau)* : définition et occurrences d'un nom, en respectant la portée (paramètres et variables locales).

**Application**
- `Interface/EditeurCode.Outils.cs` *(nouveau)* : points d'arrêt, correctifs, formater, renommer, définition, Ctrl+clic.
- `Interface/PageAccueil.cs`, `Interface/FenetreSaisie.cs`, `Interface/FenetreMiseAJour.cs` *(nouveaux)*.
- `Metier/MiseAJour.cs` *(nouveau)* : lecture de la dernière Release GitHub de `Zut17/AlgoCraft`, téléchargement de `Setup_AlgoCraft.exe`.
- `MainForm.Version4.cs` *(nouveau)* : menus, pause sur point d'arrêt, récupération, accueil, présentation, mises à jour.
- `Interpreteur.cs` : points d'arrêt, `EtapeSuivante` / `ContinuerSansPause` utilisables hors pas-à-pas, événement `InstructionTracee`.
- `FormPasAPas.cs` : onglet « Tableau de suivi », points d'arrêt.
- `PanneauProblemes.cs`, `EditeurCode.cs`, `MainForm*.cs`, `Libelles.cs`, `Icones.cs`, `Preferences.cs`.
- `Properties/AssemblyInfo.cs` : **version 4.11**.
- `Docs/manuel.html` et `site-web/manuel.html` : nouvelles sections (corrections, points d'arrêt, tableau de suivi, accueil, récupération, mises à jour, présentation, raccourcis).

## Publier une nouvelle version (important pour les mises à jour)

La vérification compare le numéro de version de l'application (`Properties/AssemblyInfo.cs`) au numéro de la dernière Release GitHub (titre ou tag, par exemple « AlgoCraft 4.12 » ou « v4.12 »).

1. Augmenter `AssemblyVersion` / `AssemblyFileVersion` / `AssemblyInformationalVersion` (ex. 4.12).
2. Recompiler, refaire l'installateur `Setup_AlgoCraft.exe`.
3. Créer une Release GitHub nommée avec le **même numéro**, y joindre `Setup_AlgoCraft.exe` (même nom).

Les utilisateurs en 4.11 verront alors « ⬆ Version 4.12 disponible ».

## Vérifications faites

- Compilation de toute l'application sans erreur (.NET 8, avec les vraies bibliothèques WinForms et Scintilla).
- Tests du cœur : 72 réussis. Le seul échec (`TestsTraductions.CSharp`) vient de l'environnement de test, qui ne peut pas télécharger les paquets NuGet ; il n'est pas lié à ces changements.
- Correctifs : 16 erreurs types, chaque correction appliquée puis revérifiée.
- Formateur sur les 20 algorithmes de référence : mêmes jetons, résultat stable, même sortie à l'exécution.
- Renommage de chaque nom des 20 algorithmes de référence (146 cas) : même sortie à l'exécution.
- Points d'arrêt : pause à chaque tour de boucle, une seule pause sur une ligne à plusieurs instructions, ligne suivante, pas-à-pas.

Les écrans eux-mêmes n'ont pas pu être affichés ici : à vérifier sous Windows.

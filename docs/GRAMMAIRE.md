# Grammaire du pseudo-code AlgoCraft

Ce document décrit le langage accepté par AlgoCraft 3 (projet `AlgoCraft.Core`). C'est la référence commune à l'interpréteur et aux six traducteurs : un algorithme accepté ici s'exécute et se traduit de la même façon partout.

## 1. Règles générales

- **Majuscules et accents ne comptent pas** pour les mots-clés : `Ecrire`, `écrire` et `ÉCRIRE` sont identiques, tout comme `Debut` et `Début`. Les noms de variables, eux, gardent l'orthographe de leur déclaration dans le code traduit.
- **Une instruction par ligne.** Pour en mettre plusieurs sur une ligne, on les sépare par `;`.
- **Commentaires :** `// jusqu'à la fin de la ligne`, `# jusqu'à la fin de la ligne`, `/* sur plusieurs lignes */`.
- **Mots-clés en français ou en anglais**, au choix : `Ecrire`/`Print`, `Si`/`If`, `FinPour`/`EndFor`…
- **Les mots-clés de fin s'écrivent en un ou plusieurs mots :** `FinSi` = `Fin Si` = `EndIf` = `End If`, et `FinTantQue` = `Fin Tant Que`.
- **Un mot-clé peut servir de nom de variable** tant qu'il n'y a pas d'ambiguïté : `debut <- 0` et `fin <- 10` sont acceptés. Font exception `et`, `ou`, `non`, `div`, `mod`, `vrai` et `faux`, qui sont réservés.

## 2. Structure d'un algorithme

```ebnf
programme      = [ "Algorithme" nom FL ]
                 { section }
                 [ "Debut" FL ] bloc "Fin" [ nom ]
                 { structure | routine } ;

section        = "Variables" FL { declaration }
               | "Constantes" FL { constante }
               | structure
               | routine ;
```

`Debut` est facultatif : sans lui, les instructions de premier niveau forment le programme. Les fonctions, procédures et structures peuvent être placées avant `Debut`, après `Fin`, ou même entre les instructions principales : elles sont toutes connues avant l'exécution. **Un fichier contient un seul algorithme.**

## 3. Déclarations

```ebnf
declaration    = nom { "," nom } ":" type FL
               | "Tableau" nom "[" dims "]" ( ":" | "de" ) type_simple FL   (* Tableau t[10] : entier *)
               | nom "[" dims "]" ":" type_simple FL ;                      (* t[10] : entier *)

type           = type_simple | "tableau" "[" dims "]" ( "de" | "d'" ) type_simple ;
type_simple    = "entier" | "reel" | "chaine" | "booleen" | nom_de_structure ;
dims           = expression { "," expression } ;          (* tableau[3, 4] = 2 dimensions *)

constante      = nom "=" valeur FL ;                       (* N = 10, TAUX = 0.2, NOM = "AlgoCraft" *)

structure      = "Structure" nom FL { declaration } "FinStructure" FL ;   (* aussi « Type … FinType » *)
```

Synonymes acceptés : `integer`/`int` pour entier ; `real`/`float`/`double` pour reel ; `string`/`texte`/`caractere` pour chaine ; `boolean`/`bool`/`logique` pour booleen.

- Valeurs initiales : 0, 0.0, "" et Faux. Les champs d'une structure reçoivent les mêmes valeurs.
- **Tableaux** : les indices vont de **0 à taille − 1**. La taille peut dépendre d'une variable (`t : tableau[n] de reel`) ; le tableau est alors créé à sa première utilisation, avec la valeur que `n` a à ce moment-là.
- **Valeurs initiales** : `x : entier <- 5`, `t : tableau[3] de entier <- {1, 2, 3}`, `m : tableau[2, 2] de entier <- {{1, 2}, {3, 4}}`. Sans taille, elle est déduite des valeurs (`t : tableau de entier <- {1, 2, 3}`). La même écriture sert dans les instructions (`t <- {4, 5, 6}`) et pour les listes ; `t <- 0` met la même valeur dans toutes les cases. Le nombre de valeurs doit être égal au nombre de cases.
- Une déclaration peut aussi apparaître au milieu des instructions ; elle vaut pour tout le programme (ou toute la routine).
- **Le compteur d'une boucle `Pour` non déclaré** est créé automatiquement en entier, avec un avertissement.

## 4. Fonctions et procédures

```ebnf
routine        = "Fonction" nom "(" [ parametres ] ")" ":" type FL corps ( "FinFonction" | "Fin" )
               | "Procedure" nom [ "(" [ parametres ] ")" ] FL corps ( "FinProcedure" | "Fin" ) ;
parametres     = groupe { ( "," | ";" ) groupe } ;
groupe         = [ mode ] nom { "," nom } [ ":" type_param ] ;   (* sans type : entier *)
mode           = "E" | "S" | "E/S" | "var" | "ref" | "entree" | "sortie" | "in" | "out" | "inout" ;
type_param     = type_simple | "tableau" [ "[" [ "," ] "]" ] "de" type_simple ;
corps          = [ "Variables" FL { declaration } ] [ "Debut" FL ] bloc ;
```

Règles de passage des paramètres (version 5) — **le passage par valeur est la règle** :

| Mode écrit | Sens | Ce que reçoit la routine | L'appelant est-il modifié ? |
|---|---|---|---|
| *(rien)* ou `E` (`entree`, `in`) | **Entrée** — passage **par valeur** | une **copie** (y compris pour un tableau ou une structure) | **jamais** |
| `S` (`sortie`, `out`) | **Sortie** — passage **par référence** | la variable de l'appelant elle-même | oui : la routine y range un résultat |
| `E/S` (`var`, `ref`, `inout`) | **Entrée/Sortie** — passage **par référence** | la variable de l'appelant elle-même | oui : chaque modification est immédiatement visible |

- Le passage par référence est un **vrai alias** : pendant l'appel, modifier le paramètre modifie aussitôt la variable (ou la case `t[i]`, ou le champ `p.x`) de l'appelant. Exemple : `Procedure Echanger(E/S a : entier, E/S b : entier)` puis `Echanger(t[0], t[3])`.
- **Une procédure qui modifie un paramètre passé par valeur** (sans mode écrit) reçoit un **avertissement** : la modification ne porte que sur la copie et sera perdue. L'ampoule propose « Passer « x » en Entrée/Sortie (E/S) ». Écrire `E x` explicitement indique que la copie est voulue (pas d'avertissement).
- Une **fonction** n'accepte que des paramètres d'entrée (par valeur) : elle renvoie son résultat avec `Retourne`. Modifier sa copie locale (`n <- n - 1`) est permis.
- Un argument passé à un paramètre `S` ou `E/S` doit être une variable, une case ou un champ (pas `3`, ni `a + 1`, ni une constante), du même type que le paramètre.
- Les traductions respectent ces règles : `ref` en C#, `&` en C++, pointeurs en C, valeurs rendues en Python / Java / JavaScript ; un tableau passé par valeur et modifié est copié (`copy.deepcopy`, `clone()`, `structuredClone`, copie du `vector`, `memcpy`).
- Les routines voient leurs paramètres, leurs variables locales et **les variables globales** du programme.
- `Retourne valeur` (ou `Retourner`, `Renvoyer`, `Retour <- valeur`, `Return`) termine une fonction. Dans une procédure, `Retourne` seul en sort. Une fonction qui se termine sans `Retourne` provoque une erreur.
- La récursivité est permise. Au-delà de 2 000 appels imbriqués, l'exécution s'arrête avec un message qui suggère une récursivité sans fin.

## 5. Instructions

```ebnf
bloc           = { instruction FL } ;
instruction    = cible "<-" expression                          (* aussi ← et := *)
               | ( "Ecrire" | "Afficher" ) [ "(" ] [ expression { "," expression } ] [ ")" ]
               | ( "Lire" | "Saisir" ) [ "(" ] cible { "," cible } [ ")" ]
               | "Si" expression "Alors" bloc
                     { ( "SinonSi" | "Sinon Si" ) expression "Alors" bloc }
                     [ "Sinon" bloc ] "FinSi"
               | "Pour" nom ( "allant de" | "de" | "<-" | "=" ) expression ( "à" | "a" | "jusqu'à" ) expression
                     [ "pas" [ "de" ] expression ] [ "Faire" ] bloc "FinPour"
               | ( "TantQue" | "Tant que" ) expression [ "Faire" ] bloc "FinTantQue"
               | "Repeter" bloc "Jusqu'à" [ "ce que" ] expression
               | ( "Retourne" | "Retourner" | "Renvoyer" | "Retour" ) [ "<-" ] [ expression ]
               | nom [ "(" [ expression { "," expression } ] ")" ] ;   (* appel de procédure *)
cible          = nom { "[" expression { "," expression } "]" } [ "." nom ] ;
```

- **Ecrire** affiche ses éléments les uns après les autres, puis passe à la ligne. Un espace est ajouté entre deux valeurs calculées, mais pas à côté d'un texte entre guillemets : `Ecrire("x = ", x)` affiche `x = 5`, et `Ecrire(a, b)` affiche `5 3`.
- **Lire** convertit la saisie selon le type de la cible. En cas de saisie invalide, il redemande jusqu'à 5 fois. Pour un booléen, il accepte Vrai/Faux, oui/non ou 1/0. Pour un réel, la virgule est acceptée (`3,5`).
- **Pour** :
  - Sans `pas`, on compte de 1 en 1 vers le haut. Si début > fin, la boucle ne s'exécute pas.
  - Exception : si les deux bornes sont des nombres écrits en dur (`Pour i de 10 à 1`), on compte à rebours.
  - Pour compter à rebours avec des bornes calculées, écrivez `pas -1` (un avertissement le rappelle).
  - Les bornes sont calculées une seule fois, au début. Après la boucle, le compteur vaut la première valeur hors limites (comme en C, Java ou C#).
- **Répéter … Jusqu'à c** exécute le bloc au moins une fois et s'arrête quand `c` devient vraie.

## 6. Expressions

Priorités, de la plus faible à la plus forte :

| Priorité | Opérateurs | Remarques |
|---|---|---|
| 1 | `OU` (`or`) | évaluation paresseuse |
| 2 | `ET` (`and`) | évaluation paresseuse |
| 3 | `NON` (`not`) | `NON a = b` signifie `NON (a = b)` |
| 4 | `=` `<>` `<` `>` `<=` `>=` (aussi `≠ ≤ ≥ != ==`) | une seule comparaison à la fois : `(a < b) ET (b < c)` |
| 5 | `+` `-` `&` | `+` entre un texte et une valeur concatène |
| 6 | `*` `/` `div` `mod` (`%`) | `/` donne toujours un réel ; `div` et `mod` sur des entiers |
| 7 | `-` unaire | |
| 8 | `^` (`**`) | associatif à droite : `2 ^ 3 ^ 2 = 512` ; `-2 ^ 2 = -4` |
| 9 | `t[i, j]`, `t[i][j]`, `p.champ`, `f(x)` | |

Règles de calcul :

- **entier** : nombre entier entre −2 147 483 648 et 2 147 483 647. Un résultat hors de ces limites provoque une erreur « Dépassement de capacité » ; utilisez alors le type reel.
- `7 / 2 = 3.5` ; `7 div 2 = 3` ; `-7 div 2 = -3` et `-7 mod 3 = -1` : la division tronque vers zéro, comme en C.
- Affecter un réel à un entier **tronque** la partie décimale.
- Affichage des réels : au plus 10 décimales, sans zéros inutiles (`0.1 + 0.2` affiche `0.3`, et `4 / 2` affiche `2`).
- Les textes se comparent caractère par caractère (ordre des codes Unicode : les majuscules passent avant les minuscules).
- `texte[i]` donne le caractère d'indice i (à partir de 0), sous forme de texte.

### Fonctions intégrées

| Fonction | Résultat |
|---|---|
| `Racine(x)`, `Puissance(x, n)`, `Absolu(x)` | racine carrée, puissance, valeur absolue |
| `Maximum(a, b, …)`, `Minimum(a, b, …)` | plus grande / plus petite valeur (entier si tous les arguments sont entiers) |
| `Arrondi(x)`, `Arrondi(x, n)` | au plus proche, 0.5 s'éloignant de zéro (`Arrondi(2.5) = 3`) |
| `Ent(x)` | partie entière, arrondie vers le bas |
| `Cos`, `Sin`, `Tan` (radians), `Logarithme` (ln), `Log10`, `Exponentielle` | |
| `Modulo(a, b)` | comme `a mod b` |
| `Alea()`, `Alea(n)`, `AleaEntre(a, b)` | réel dans [0, 1[, entier de 0 à n−1, entier de a à b |
| `Longueur(t)`, `Majuscule(t)`, `Minuscule(t)`, `SousChaine(t, début, longueur)` | textes (positions à partir de 0) |
| `EnEntier(x)`, `EnReel(x)`, `EnChaine(x)` | conversions (depuis un texte ou un nombre) |

## 7. Messages d'erreur

Chaque message donne la ligne et la colonne, explique le problème en français et propose si possible une correction :

```
Ligne 5, colonne 11 : « Alors » attendu après la condition du « Si », mais on trouve la fin de la ligne. Exemple : Si x > 0 Alors
Ligne 4, colonne 3 : Variable « compteurr » non déclarée. Vouliez-vous dire « compteur » ?
Ligne 8, colonne 5 : Indice 3 hors limites pour « t » : les indices vont de 0 à 2. Les indices commencent à 0 : un tableau de N cases va de 0 à N-1.
```

Les erreurs de syntaxe arrêtent l'analyse à la première. Les erreurs de sens (types, noms, arguments) sont toutes signalées en une fois. Les erreurs d'exécution indiquent la ligne de l'instruction en cause.

## 8. Changements par rapport à AlgoCraft 2

| Avant | Maintenant | Pourquoi |
|---|---|---|
| Sans « pas », le sens de la boucle était choisi à l'exécution (`Pour i de 1 à n` avec n = 0 comptait 1, 0) | On compte vers le haut ; à rebours seulement pour `Pour i de 10 à 1` écrit en dur ; avertissement sinon | Comportement des cours d'algorithmique et des langages cibles ; traductions identiques |
| Numéros de ligne d'erreur décalés par les lignes vides | Ligne et colonne exactes | Bug corrigé |
| Variables non déclarées parfois acceptées, parfois non | Toute variable doit être déclarée (sauf le compteur d'un Pour) | Nécessaire pour typer les traductions |
| Plusieurs `Algorithme` dans un même fichier exécutés à la suite | Un algorithme par fichier (les exemples ont été séparés) | Clarté ; traduction impossible sinon |
| `Resultat <- x` comme retour de fonction | Seulement `Retourne`, `Retourner`, `Renvoyer`, `Retour <- x` | `resultat` est un nom de variable très courant |
| Un paramètre modifié par une procédure était recopié vers l'appelant seulement pour une variable simple, et jamais dans les traductions | Recopié aussi pour une case de tableau ou un champ (`Echanger(t[j], t[j+1])`), et traduit dans chaque langage (pointeurs en C, `ref` en C#, `&` en C++, valeur renvoyée en Python, Java, JavaScript) | Même résultat à l'exécution et dans le code traduit |

## Version 5 — listes, fichiers, importation

```
Type        ::= ... | ("liste" | "pile" | "file" | "list" | "stack" | "queue") ("de" | "of") Type
Importation ::= ("Importer" | "Import" | "Inclure" | "Include" | "Utiliser") Chaine     // avant les sections
```

| Fonction | Sur | Effet |
|---|---|---|
| `Ajouter(l, x)` / `Inserer(l, i, x)` / `Supprimer(l, i)` / `Vider(l)` | liste | modifie la liste |
| `Empiler(p, x)` / `Depiler(p)` / `Sommet(p)` | pile | dernier entré, premier sorti |
| `Enfiler(f, x)` / `Defiler(f)` / `Tete(f)` | file | premier entré, premier sorti |
| `EstVide(x)`, `Longueur(x)`, `IndiceDe(l, x)` | les trois | lecture seule |
| `LireFichier(n)`, `LignesFichier(n)` → `liste de chaine` | fichier | lecture (dossier de l'algorithme) |
| `EcrireFichier(n, t)`, `AjouterFichier(n, t)`, `FichierExiste(n)` | fichier | écriture / test |

Une liste passée par valeur est copiée ; en `E/S`, la routine modifie celle de l'appelant.
Une affectation `t2 <- t1` entre tableaux ou listes copie le contenu (pas d'alias).

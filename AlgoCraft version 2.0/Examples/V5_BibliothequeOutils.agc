// ════════════════════════════════════════════════════════════════════════
//  Exemple version 5 — BIBLIOTHÈQUE pour « Importer »
//
//  Ce fichier ne contient pas de programme principal : seulement des
//  constantes, une structure, des fonctions et des procédures réutilisables.
//  L'exemple V5_Importer_Bibliotheque.agc l'utilise avec :
//      Importer "V5_BibliothequeOutils.agc"
//  (les deux fichiers doivent être dans le même dossier).
// ════════════════════════════════════════════════════════════════════════

Constantes
    TVA = 0.2

Structure Point
    x : reel
    y : reel
FinStructure

// Passage PAR VALEUR : n est une copie. La fonction peut la modifier
// (n <- n - 1) sans changer la variable de l'appelant.
Fonction Factorielle(n : entier) : entier
Variables
    r : entier
Debut
    r <- 1
    TantQue n > 1 Faire
        r <- r * n
        n <- n - 1
    FinTantQue
    Retourne r
FinFonction

// Passage PAR RÉFÉRENCE (E/S) : a et b sont les variables de l'appelant.
Procedure Echanger(E/S a : entier, E/S b : entier)
Variables
    t : entier
Debut
    t <- a
    a <- b
    b <- t
Fin

// Distance entre deux points (théorème de Pythagore)
Fonction Distance(p : Point, q : Point) : reel
Debut
    Retourne RacineCarree((p.x - q.x) * (p.x - q.x) + (p.y - q.y) * (p.y - q.y))
FinFonction

// Prix toutes taxes comprises
Fonction PrixTTC(ht : reel) : reel
Debut
    Retourne ht * (1 + TVA)
FinFonction

// Bibliothèque « outils.bib.agc » : routines réutilisables, importées par 31_importer.agc
// Un fichier bibliothèque contient des structures, des constantes et des routines, sans programme principal.

Constantes
    TVA = 0.2

Structure Point
    x : reel
    y : reel
FinStructure

// Par valeur : n est une copie, la modifier ne change rien chez l'appelant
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

// E/S : échange les deux variables de l'appelant
Procedure Echanger(E/S a : entier, E/S b : entier)
Variables
    t : entier
Debut
    t <- a
    a <- b
    b <- t
Fin

Fonction Distance(p : Point, q : Point) : reel
Debut
    Retourne RacineCarree((p.x - q.x) * (p.x - q.x) + (p.y - q.y) * (p.y - q.y))
FinFonction

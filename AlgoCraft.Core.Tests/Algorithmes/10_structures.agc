Algorithme Structures

Structure Point
    x : reel
    y : reel
    nom : chaine
FinStructure

Fonction Distance(a : Point, b : Point) : reel
Debut
    Retourne Racine((a.x - b.x) ^ 2 + (a.y - b.y) ^ 2)
Fin

Procedure Deplacer(E/S p : Point, dx : reel)
Debut
    p.x <- p.x + dx
    Ecrire("Dans Deplacer : ", p.nom, ".x = ", p.x)
Fin

Variables
    a, b, c : Point
    pts : tableau[3] de Point
    i : entier
Debut
    a.x <- 0
    a.y <- 0
    a.nom <- "A"
    b.x <- 3
    b.y <- 4
    b.nom <- "B"
    Ecrire("Distance AB = ", Distance(a, b))
    c <- b
    c.nom <- "C"
    c.x <- 10
    Ecrire(b.nom, " ", b.x, " / ", c.nom, " ", c.x)
    Deplacer(a, 2.5)
    Ecrire("Après : ", a.nom, ".x = ", a.x)
    Pour i de 0 à 2
        pts[i].x <- i * 1.5
        pts[i].nom <- "P" + EnChaine(i)
    FinPour
    Ecrire(pts[2].nom, " = ", pts[2].x)
Fin

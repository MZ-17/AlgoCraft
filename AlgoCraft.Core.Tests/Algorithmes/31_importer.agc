Algorithme Importation
// Importer : utiliser les routines d'un autre fichier .agc (ici outils.bib.agc, dans le même dossier)
Importer "outils.bib.agc"

Variables
    n, a, b : entier
    p, q : Point
Debut
    Lire(n)
    Ecrire(n, "! = ", Factorielle(n))
    Ecrire("n vaut toujours ", n)
    a <- 1
    b <- 2
    Echanger(a, b)
    Ecrire("a = ", a, ", b = ", b)
    p.x <- 0
    p.y <- 0
    q.x <- 3
    q.y <- 4
    Ecrire("Distance = ", Distance(p, q))
    Ecrire("Prix TTC de 50 : ", 50 * (1 + TVA))
Fin

Algorithme FonctionsNombres
Variables
    i, pairs, impairs : entier
    r, aire : reel
Debut
    Ecrire("Plafond(2.1) = ", Plafond(2.1), " ; Plafond(-2.1) = ", Plafond(-2.1), " ; Plafond(3) = ", Plafond(3))
    Ecrire("Ent(2.9) = ", Ent(2.9), " ; Arrondi(2.5) = ", Arrondi(2.5))
    pairs <- 0
    impairs <- 0
    Pour i de -3 à 6
        Si EstPair(i) Alors
            pairs <- pairs + 1
        FinSi
        Si EstImpair(i) Alors
            impairs <- impairs + 1
        FinSi
    FinPour
    Ecrire("Pairs : ", pairs, " ; impairs : ", impairs)
    r <- 2
    aire <- Pi() * r * r
    Ecrire("Pi arrondi : ", Arrondi(Pi(), 4))
    Ecrire("Aire d'un disque de rayon 2 : ", Arrondi(aire, 2))
    Ecrire("Pair(10) et non Impair(10) : ", EstPair(10) ET NON EstImpair(10))
    Ecrire("Modulo(17, 5) = ", Modulo(17, 5), " ; 17 modulo 5 = ", 17 modulo 5)
Fin

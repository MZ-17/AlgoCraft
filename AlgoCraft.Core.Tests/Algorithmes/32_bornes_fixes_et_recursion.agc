Algorithme BornesFixesEtRecursion
// Les bornes d'une boucle Pour sont calculées une seule fois, au début : les traductions doivent faire pareil

Variables
    i, n, k, fin_i : entier

Fonction Limite(x : entier) : entier
Debut
    Ecrire("limite calculée")
    Retourne x + 1
Fin

Fonction SommeRec(x : entier) : entier
Debut
    Si x = 0 Alors
        Retourne 0
    FinSi
    Retourne x + SommeRec(x - 1)
Fin

Procedure Grandir()
Debut
    n <- n + 10
Fin

Debut
    fin_i <- 7
    n <- 3
    Pour i de 1 à n
        n <- 5
        Ecrire(i)
    FinPour
    Pour i de 1 à Limite(1)
        Ecrire(i)
    FinPour
    n <- 2
    Pour i de 1 à n
        Grandir()
        Ecrire(i)
    FinPour
    k <- 2
    Pour i de 1 à 7 pas k
        k <- 1
        Ecrire(i)
    FinPour
    i <- 3
    Pour i de 1 à i
        Ecrire(i)
    FinPour
    Ecrire(fin_i, n, i)
    // Plus de 1000 appels imbriqués : la limite par défaut de Python
    Ecrire(SommeRec(1900))
Fin

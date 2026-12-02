Algorithme TriSelection
Variables
    t : tableau[6] de reel
    i, j, imin : entier
    tmp : reel
Debut
    t[0] <- 3.5
    t[1] <- -1.25
    t[2] <- 10
    t[3] <- 2.0
    t[4] <- 0.1 + 0.2
    t[5] <- 7 / 2
    Pour i de 0 à 4
        imin <- i
        Pour j de i + 1 à 5
            Si t[j] < t[imin] Alors
                imin <- j
            FinSi
        FinPour
        tmp <- t[i]
        t[i] <- t[imin]
        t[imin] <- tmp
    FinPour
    Pour i de 0 à 5
        Ecrire("t[", i, "] = ", t[i])
    FinPour
Fin

Algorithme Matrice
Variables
    m : tableau[3, 4] de entier
    i, j, s, total : entier
Debut
    Pour i de 0 à 2
        Pour j de 0 à 3
            m[i, j] <- (i + 1) * (j + 2)
        FinPour
    FinPour
    total <- 0
    Pour i de 0 à 2
        s <- 0
        Pour j de 0 à 3
            s <- s + m[i][j]
        FinPour
        Ecrire("Ligne ", i, " : ", s)
        total <- total + s
    FinPour
    Ecrire("Total : ", total)
Fin

Algorithme Tableau3D
Variables
    cube : tableau[2, 3, 4] de entier
    i, j, k, somme : entier
Debut
    Pour i de 0 à 1
        Pour j de 0 à 2
            Pour k de 0 à 3
                cube[i, j, k] <- i * 100 + j * 10 + k
            FinPour
        FinPour
    FinPour
    somme <- 0
    Pour i de 0 à 1
        Pour j de 0 à 2
            Pour k de 0 à 3
                somme <- somme + cube[i, j, k]
            FinPour
        FinPour
    FinPour
    Ecrire("Somme = ", somme, ", case [1,2,3] = ", cube[1, 2, 3])
Fin

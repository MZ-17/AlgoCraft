Algorithme ExempleTableau3D
Variables
    X : entier
    Y : entier
    Z : entier
    i : entier
    j : entier
    k : entier
    tab : tableau[2,2,3] de entier
    somme : entier
Debut
    // Initialiser tableau 3D
    Pour i allant de 0 à 1 Faire
        Pour j allant de 0 à 1 Faire
            Pour k allant de 0 à 2 Faire
                tab[i,j,k] <- i * 100 + j * 10 + k
            FinPour
        FinPour
    FinPour

    // Calculer la somme
    somme <- 0
    Pour i allant de 0 à 1 Faire
        Pour j allant de 0 à 1 Faire
            Pour k allant de 0 à 2 Faire
                somme <- somme + tab[i,j,k]
            FinPour
        FinPour
    FinPour

    Ecrire("Somme des éléments 3D = ", somme)
Fin

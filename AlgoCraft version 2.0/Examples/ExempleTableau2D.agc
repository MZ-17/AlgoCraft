Algorithme ExempleTableau2D
Variables
    lignes : entier
    colonnes : entier
    i : entier
    j : entier
    tab : tableau[20,20] de entier
    somme : entier
Debut
    Ecrire("Nombre de lignes (<=20) :")
    Lire(lignes)
    Ecrire("Nombre de colonnes (<=20) :")
    Lire(colonnes)

    // Lecture des éléments fournis par l'utilisateur
    Pour i allant de 0 à lignes-1 Faire
        Pour j allant de 0 à colonnes-1 Faire
            Ecrire("Entrez tab[", i, ",", j, "] :")
            Lire(tab[i,j])
        FinPour
    FinPour

    // Calculer la somme
    somme <- 0
    Pour i allant de 0 à lignes-1 Faire
        Pour j allant de 0 à colonnes-1 Faire
            somme <- somme + tab[i,j]
        FinPour
    FinPour

    Ecrire("Somme des éléments 2D = ", somme)
Fin


Algorithme SommeMatrice2D
Variables
    lignes : entier
    colonnes : entier
    i : entier
    j : entier
    tab : tableau[20,20] de entier
    somme : entier
    moyenne : reel
Debut
    Ecrire("Nombre de lignes (<=20) :")
    Lire(lignes)
    Ecrire("Nombre de colonnes (<=20) :")
    Lire(colonnes)

    Pour i allant de 0 à lignes-1 Faire
        Pour j allant de 0 à colonnes-1 Faire
            Ecrire("Entrez tab[", i, ",", j, "] :")
            Lire(tab[i,j])
        FinPour
    FinPour

    somme <- 0
    Pour i allant de 0 à lignes-1 Faire
        Pour j allant de 0 à colonnes-1 Faire
            somme <- somme + tab[i,j]
        FinPour
    FinPour

    moyenne <- somme / (lignes * colonnes)
    Ecrire("Somme = ", somme)
    Ecrire("Moyenne = ", moyenne)
Fin


Algorithme FusionMatrices2D
Variables
    lignes : entier
    colonnes : entier
    i : entier
    j : entier
    A : tableau[20][20] de entier
    B : tableau[20][20] de entier
    C : tableau[20][20] de entier
Debut
    Ecrire("Nombre de lignes (<=20) :")
    Lire(lignes)
    Ecrire("Nombre de colonnes (<=20) :")
    Lire(colonnes)

    Ecrire("Remplir matrice A :")
    Pour i allant de 0 à lignes-1 Faire
        Pour j allant de 0 à colonnes-1 Faire
            Ecrire("A[", i, ",", j, "] :")
            Lire(A[i,j])
        FinPour
    FinPour

    Ecrire("Remplir matrice B :")
    Pour i allant de 0 à lignes-1 Faire
        Pour j allant de 0 à colonnes-1 Faire
            Ecrire("B[", i, ",", j, "] :")
            Lire(B[i,j])
        FinPour
    FinPour

    // Fusion par somme élémentaire
    Pour i allant de 0 à lignes-1 Faire
        Pour j allant de 0 à colonnes-1 Faire
            C[i,j] <- A[i,j] + B[i,j]
        FinPour
    FinPour

    Ecrire("Matrice fusionnée (C = A + B) :")
    Pour i allant de 0 à lignes-1 Faire
        Pour j allant de 0 à colonnes-1 Faire
            Ecrire(C[i,j])
        FinPour
        Ecrire("") // séparateur de ligne
    FinPour
Fin
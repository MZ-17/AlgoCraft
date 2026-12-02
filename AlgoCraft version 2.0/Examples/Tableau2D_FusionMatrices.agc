// Exemple : addition de deux matrices (tableaux 2D) case par case : C = A + B
Algorithme FusionMatrices2D

Variables
    lignes, colonnes : entier
    i, j : entier
    // Les deux écritures sont acceptées : tableau[20][20] ou tableau[20, 20]
    A : tableau[20][20] de entier
    B : tableau[20][20] de entier
    C : tableau[20][20] de entier     // résultat
    ligne : chaine                    // texte d'une ligne de la matrice, pour l'affichage

Debut
    Ecrire("Nombre de lignes (au plus 20) :")
    Lire(lignes)
    Ecrire("Nombre de colonnes (au plus 20) :")
    Lire(colonnes)

    Ecrire("Remplir la matrice A :")
    Pour i allant de 0 à lignes - 1 Faire
        Pour j allant de 0 à colonnes - 1 Faire
            Ecrire("A[", i, ", ", j, "] :")
            Lire(A[i, j])
        FinPour
    FinPour

    Ecrire("Remplir la matrice B :")
    Pour i allant de 0 à lignes - 1 Faire
        Pour j allant de 0 à colonnes - 1 Faire
            Ecrire("B[", i, ", ", j, "] :")
            Lire(B[i, j])
        FinPour
    FinPour

    // Chaque case de C est la somme des cases A et B à la même position
    Pour i allant de 0 à lignes - 1 Faire
        Pour j allant de 0 à colonnes - 1 Faire
            C[i, j] <- A[i, j] + B[i, j]
        FinPour
    FinPour

    // Affichage ligne par ligne : on construit le texte de la ligne, puis on l'écrit
    Ecrire("Matrice résultat (C = A + B) :")
    Pour i allant de 0 à lignes - 1 Faire
        ligne <- ""
        Pour j allant de 0 à colonnes - 1 Faire
            ligne <- ligne + EnChaine(C[i, j]) + " "     // EnChaine convertit un nombre en texte
        FinPour
        Ecrire(ligne)
    FinPour
Fin

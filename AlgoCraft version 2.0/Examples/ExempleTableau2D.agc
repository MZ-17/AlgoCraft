// Exemple : tableau à deux dimensions (un quadrillage de lignes et de colonnes, comme une feuille de calcul)
Algorithme ExempleTableau2D

Variables
    lignes, colonnes : entier         // taille réellement utilisée (au plus 20 × 20)
    i, j : entier                     // i = numéro de ligne, j = numéro de colonne
    tab : tableau[20, 20] de entier   // 20 lignes de 20 cases ; on accède à une case par tab[i, j]
    somme : entier

Debut
    Ecrire("Nombre de lignes (au plus 20) :")
    Lire(lignes)
    Ecrire("Nombre de colonnes (au plus 20) :")
    Lire(colonnes)

    // Lecture des cases : deux boucles imbriquées.
    // Pour chaque ligne i, la boucle intérieure parcourt toutes les colonnes j.
    Pour i allant de 0 à lignes - 1 Faire
        Pour j allant de 0 à colonnes - 1 Faire
            Ecrire("Entrez tab[", i, ", ", j, "] :")
            Lire(tab[i, j])
        FinPour
    FinPour

    // Somme de toutes les cases, avec le même parcours
    somme <- 0
    Pour i allant de 0 à lignes - 1 Faire
        Pour j allant de 0 à colonnes - 1 Faire
            somme <- somme + tab[i, j]
        FinPour
    FinPour

    Ecrire("Somme des éléments du tableau 2D = ", somme)
Fin

// Exemple : somme et moyenne de toutes les cases d'une matrice (tableau 2D)
Algorithme SommeMatrice2D

Variables
    lignes, colonnes : entier
    i, j : entier
    tab : tableau[20, 20] de entier
    somme : entier
    moyenne : reel

Debut
    Ecrire("Nombre de lignes (au plus 20) :")
    Lire(lignes)
    Ecrire("Nombre de colonnes (au plus 20) :")
    Lire(colonnes)

    // Lecture : pour chaque ligne i, pour chaque colonne j
    Pour i allant de 0 à lignes - 1 Faire
        Pour j allant de 0 à colonnes - 1 Faire
            Ecrire("Entrez tab[", i, ", ", j, "] :")
            Lire(tab[i, j])
        FinPour
    FinPour

    // Somme de toutes les cases
    somme <- 0
    Pour i allant de 0 à lignes - 1 Faire
        Pour j allant de 0 à colonnes - 1 Faire
            somme <- somme + tab[i, j]
        FinPour
    FinPour

    // Nombre de cases = lignes × colonnes
    moyenne <- somme / (lignes * colonnes)
    Ecrire("Somme = ", somme)
    Ecrire("Moyenne = ", moyenne)
Fin

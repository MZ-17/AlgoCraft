// Exemple : tableau à trois dimensions (comme un cube de cases : couche, ligne, colonne)
Algorithme ExempleTableau3D

Variables
    i, j, k : entier                  // un compteur par dimension
    tab : tableau[2, 2, 3] de entier  // 2 couches × 2 lignes × 3 colonnes = 12 cases
    somme : entier

Debut
    // Initialiser chaque case avec un nombre qui montre sa position :
    // la case [1, 0, 2] reçoit 102 (centaines = i, dizaines = j, unités = k)
    Pour i allant de 0 à 1 Faire
        Pour j allant de 0 à 1 Faire
            Pour k allant de 0 à 2 Faire
                tab[i, j, k] <- i * 100 + j * 10 + k
            FinPour
        FinPour
    FinPour

    // Calculer la somme des 12 cases : trois boucles imbriquées
    somme <- 0
    Pour i allant de 0 à 1 Faire
        Pour j allant de 0 à 1 Faire
            Pour k allant de 0 à 2 Faire
                somme <- somme + tab[i, j, k]
            FinPour
        FinPour
    FinPour

    Ecrire("Somme des éléments du tableau 3D = ", somme)
    // Astuce : Exécution › Visualiser les tableaux montre le contenu de tab pendant l'exécution
Fin

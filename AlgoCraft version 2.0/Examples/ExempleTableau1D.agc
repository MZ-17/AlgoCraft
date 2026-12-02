// Exemple : tableau à une dimension (une liste de cases numérotées)
// On remplit un tableau de 5 cases, on laisse l'utilisateur les modifier, puis on calcule leur somme.
Algorithme ExempleTableau1D

Variables
    i : entier                        // compteur des boucles (numéro de la case)
    tab : tableau[5] de entier        // 5 cases : tab[0], tab[1], tab[2], tab[3], tab[4]
    somme : entier                    // accumulateur

Debut
    // 1. Initialiser le tableau : la case i reçoit i × 2 (0, 2, 4, 6, 8)
    //    Les indices vont de 0 à 4 : un tableau de N cases va de 0 à N - 1.
    Pour i allant de 0 à 4 Faire
        tab[i] <- i * 2
    FinPour

    // 2. Lire de nouvelles valeurs au clavier, case par case
    Pour i allant de 0 à 4 Faire
        Ecrire("Entrez la valeur de tab[", i, "] :")
        Lire(tab[i])                  // la valeur tapée remplace l'ancienne
    FinPour

    // 3. Calculer la somme : on part de 0 et on ajoute chaque case
    somme <- 0
    Pour i allant de 0 à 4 Faire
        somme <- somme + tab[i]
    FinPour
    // Variante plus courte : Pour Chaque x Dans tab Faire … somme <- somme + x … FinPour

    Ecrire("Somme des éléments = ", somme)
Fin

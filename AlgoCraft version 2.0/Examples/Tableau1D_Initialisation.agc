Algorithme InitialiserUnTableau
// Donner les valeurs d'un tableau d'un coup, sans écrire de boucle

Variables
    notes : tableau[5] de entier <- {12, 15, 8, 17, 10}
    jours : tableau de chaine <- {"lundi", "mardi", "mercredi"}
    grille : tableau[2, 3] de entier <- {{1, 2, 3}, {4, 5, 6}}
    i : entier

Debut
    Ecrire("Troisième note : ", notes[2])
    Ecrire("Premier jour : ", jours[0])
    Ecrire("Ligne 1, colonne 2 : ", grille[1, 2])

    // Changer toutes les valeurs plus loin dans le programme
    notes <- {20, 19, 18, 17, 16}
    Ecrire("Nouvelle première note : ", notes[0])

    // Mettre la même valeur dans toutes les cases
    notes <- 0
    Pour i de 0 à 4
        Ecrire("notes[", i, "] = ", notes[i])
    FinPour
Fin

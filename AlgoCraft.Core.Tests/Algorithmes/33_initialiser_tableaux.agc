Algorithme InitialiserTableaux
// Donner toutes les valeurs d'un tableau d'un coup, sans boucle

Variables
    notes : tableau[5] de entier <- {12, 15, 8, 17, 10}
    prix : tableau de reel <- {1.5, 2, 3.25}
    jours : tableau de chaine <- {"lundi", "mardi", "mercredi"}
    grille : tableau[2, 3] de entier <- {{1, 2, 3}, {4, 5, 6}}
    zone : tableau[2, 2] de entier <- 7
    total, i : entier <- 0
    x : entier <- 4

Procedure Remettre(E/S t : tableau de entier)
Debut
    t <- {1, 2, 3, 4, 5}
Fin

Fonction Compter() : entier
Variables
    pas : tableau[2] de entier <- {10, 20}
Debut
    pas[0] <- pas[0] + 1
    Retourne pas[0] + pas[1]
Fin

Debut
    Pour i de 0 à 4
        total <- total + notes[i]
    FinPour
    Ecrire(total, prix[1], prix[2], jours[2], grille[1, 0], zone[1, 1])
    notes <- {x, x + 1, x * 2, 0, -1}
    Ecrire(notes[0], notes[1], notes[2], notes[4])
    Remettre(notes)
    Ecrire(notes[0], notes[4])
    notes <- 9
    Ecrire(notes[0], notes[4])
    grille <- {{x, 0, 0},
               {0, x, 0}}
    Ecrire(grille[0, 0], grille[1, 1], grille[1, 2])
    Ecrire(Compter(), Compter())
Fin

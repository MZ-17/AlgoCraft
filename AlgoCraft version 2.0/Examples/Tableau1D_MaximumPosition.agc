// Exemple : trouver la plus grande valeur d'un tableau et sa position (son indice)
Algorithme MaximumPosition

Variables
    N : entier
    i : entier
    tab : tableau[100] de entier
    max : entier                      // plus grande valeur trouvée jusqu'ici
    pos : entier                      // indice de cette valeur

Debut
    Ecrire("Nombre d'éléments (au plus 100) ?")
    Lire(N)
    Si N <= 0 Alors
        Ecrire("Aucun élément : rien à chercher.")
    Sinon
        Pour i allant de 0 à N - 1 Faire
            Ecrire("Valeur pour tab[", i, "] :")
            Lire(tab[i])
        FinPour

        // Méthode classique : on suppose que le premier élément est le maximum…
        max <- tab[0]
        pos <- 0
        // … puis on le compare à tous les autres, et on le remplace dès qu'on trouve plus grand
        Pour i allant de 1 à N - 1 Faire
            Si tab[i] > max Alors
                max <- tab[i]
                pos <- i
            FinSi
        FinPour

        Ecrire("Maximum = ", max, " à l'indice ", pos)
    FinSi
Fin

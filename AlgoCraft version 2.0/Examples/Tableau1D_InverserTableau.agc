// Exemple : afficher les éléments d'un tableau dans l'ordre inverse
Algorithme InverserTableau

Variables
    N : entier                        // nombre d'éléments réellement utilisés
    i : entier
    tab : tableau[100] de entier      // tableau assez grand (au plus 100 éléments)

Debut
    Ecrire("Nombre d'éléments (au plus 100) ?")
    Lire(N)
    // Remplissage dans l'ordre : tab[0], tab[1], … tab[N - 1]
    Pour i allant de 0 à N - 1 Faire
        Ecrire("Entrez tab[", i, "] :")
        Lire(tab[i])
    FinPour

    Ecrire("Tableau inversé :")
    // On part de la dernière case (N - 1) et on recule jusqu'à 0 : « pas -1 » fait compter à rebours
    Pour i allant de N - 1 à 0 pas -1 Faire
        Ecrire(tab[i])
    FinPour
Fin

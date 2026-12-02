// Exemple : somme de N nombres rangés dans un tableau
Algorithme SommeNombres

Variables
    N : entier                        // combien de nombres l'utilisateur veut additionner
    i : entier
    tab : tableau[100] de entier      // au plus 100 nombres
    somme : entier

Debut
    Ecrire("Combien de nombres (au plus 100) ?")
    Lire(N)
    // Lire les N nombres un par un
    Pour i allant de 0 à N - 1 Faire
        Ecrire("Entrez la valeur de tab[", i, "] :")
        Lire(tab[i])
    FinPour

    // Additionner : la somme commence à 0, puis on y ajoute chaque case
    somme <- 0
    Pour i allant de 0 à N - 1 Faire
        somme <- somme + tab[i]
    FinPour

    Ecrire("Somme = ", somme)
Fin

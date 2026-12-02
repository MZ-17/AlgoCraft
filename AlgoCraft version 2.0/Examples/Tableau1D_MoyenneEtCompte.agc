// Exemple : moyenne des éléments d'un tableau, et nombre d'éléments au-dessus de la moyenne
Algorithme MoyenneEtCompte

Variables
    N : entier
    i : entier
    tab : tableau[100] de entier
    somme : entier
    moyenne : reel                    // réel : la moyenne peut avoir une partie décimale
    compteur : entier                 // nombre d'éléments supérieurs à la moyenne

Debut
    Ecrire("Combien d'éléments (au plus 100) ?")
    Lire(N)
    Pour i allant de 0 à N - 1 Faire
        Ecrire("Entrez tab[", i, "] :")
        Lire(tab[i])
    FinPour

    // 1er parcours : la somme
    somme <- 0
    Pour i allant de 0 à N - 1 Faire
        somme <- somme + tab[i]
    FinPour
    // « / » donne toujours un réel (7 / 2 = 3.5) ; « div » donnerait la division entière (7 div 2 = 3)
    moyenne <- somme / N

    // 2e parcours : compter les éléments au-dessus de la moyenne
    compteur <- 0
    Pour i allant de 0 à N - 1 Faire
        Si tab[i] > moyenne Alors
            compteur <- compteur + 1
        FinSi
    FinPour

    Ecrire("Moyenne = ", moyenne)
    Ecrire("Nombre d'éléments supérieurs à la moyenne = ", compteur)
Fin

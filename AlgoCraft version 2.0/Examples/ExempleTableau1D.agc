Algorithme ExempleTableau1D
Variables
    N : entier
    i : entier
    tab : tableau[5] de entier
    somme : entier
Debut
    // Initialiser tableau
    Pour i allant de 0 à 4 Faire
        tab[i] <- i * 2
    FinPour

    // Lire des valeurs dans le tableau (exemple)
    Pour i allant de 0 à 4 Faire
        Ecrire("Entrez valeur pour tab[" , i , "] :")
        Lire(tab[i])
    FinPour

    // Calculer la somme
    somme <- 0
    Pour i allant de 0 à 4 Faire
        somme <- somme + tab[i]
    FinPour

    Ecrire("Somme des éléments = ", somme)
Fin


Algorithme InverserTableau
Variables
    N : entier
    i : entier
    tab : tableau[100] de entier
Debut
    Ecrire("Nombre d'éléments ?")
    Lire(N)
    Pour i allant de 0 à N-1 Faire
        Ecrire("Entrez tab[", i, "] :")
        Lire(tab[i])
    FinPour

    Ecrire("Tableau inversé :")
    Pour i allant de N-1 à 0 Faire
        Ecrire(tab[i])
    FinPour
Fin


Algorithme RechercheValeur
Variables
    N : entier
    i : entier
    tab : tableau[100] de entier
    cle : entier
    trouve : booleen
Debut
    Ecrire("Taille du tableau ?")
    Lire(N)
    Pour i allant de 0 à N-1 Faire
        Ecrire("Valeur pour tab[", i, "] :")
        Lire(tab[i])
    FinPour

    Ecrire("Valeur à rechercher ?")
    Lire(cle)
    trouve <- Faux
    Pour i allant de 0 à N-1 Faire
        Si tab[i] = cle Alors
            trouve <- Vrai
            Ecrire("Valeur trouvée à l'indice ", i)
            SortirPour
        FinSi
    FinPour

    Si NOT trouve Alors
        Ecrire("Valeur non trouvée")
    FinSi
Fin



Algorithme MoyenneEtCompte
Variables
    N : entier
    i : entier
    tab : tableau[100] de entier
    somme : entier
    moyenne : reel
    compteur : entier
Debut
    Ecrire("Combien d'éléments ?")
    Lire(N)
    Pour i allant de 0 à N-1 Faire
        Ecrire("Entrez tab[", i, "] :")
        Lire(tab[i])
    FinPour

    somme <- 0
    Pour i allant de 0 à N-1 Faire
        somme <- somme + tab[i]
    FinPour

    moyenne <- somme / (N)
    compteur <- 0
    Pour i allant de 0 à N-1 Faire
        Si tab[i] > moyenne Alors
            compteur <- compteur + 1
        FinSi
    FinPour

    Ecrire("Moyenne = ", moyenne)
    Ecrire("Nombre d'éléments > moyenne = ", compteur)
Fin

Algorithme MaximumPosition
Variables
    N : entier
    i : entier
    tab : tableau[100] de entier
    max : entier
    pos : entier
Debut
    Ecrire("Nombre d'éléments ?")
    Lire(N)
    Si N <= 0 Alors
        Ecrire("Aucun élément.")
        FinSi

    Pour i allant de 0 à N-1 Faire
        Ecrire("Valeur pour tab[", i, "] :")
        Lire(tab[i])
    FinPour

    // initialiser avec le premier élément
    max <- tab[0]
    pos <- 0

    Pour i allant de 1 à N-1 Faire 
        Si tab[i] > max Alors
            max <- tab[i]
            pos <- i
        FinSi
    FinPour

    Ecrire("Maximum = ", max, " à l'indice ", pos)
Fin

kjjjjjjjjjjjjjjjjjjjj

Algorithme SommeNombres
Variables
    N : entier
    i : entier
    tab : tableau[100] de entier
    somme : entier
Debut
    Ecrire("Combien de nombres ?")
    Lire(N)
    Pour i allant de 0 à N-1 Faire
        Ecrire("Entrez valeur pour tab[", i, "] :")
        Lire(tab[i])
    FinPour

    somme <- 0
    Pour i allant de 0 à N-1 Faire
        somme <- somme + tab[i]
    FinPour

    Ecrire("Somme = ", somme)
Fin

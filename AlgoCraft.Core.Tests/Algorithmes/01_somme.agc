Algorithme Somme
// Somme des entiers de 1 à n
Variables
    n, i, somme : entier
Debut
    Ecrire("Entrez n :")
    Lire(n)
    somme <- 0
    Pour i allant de 1 à n Faire
        somme <- somme + i
    FinPour
    Ecrire("La somme de 1 à ", n, " vaut ", somme)
Fin

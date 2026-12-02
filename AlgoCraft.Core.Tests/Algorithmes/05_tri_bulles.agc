Algorithme TriBulles
Constantes
    N = 8
Variables
    t : tableau[N] de entier
    i : entier

Procedure Afficher(t : tableau de entier, n : entier)
Variables
    i : entier
    ligne : chaine
Debut
    ligne <- ""
    Pour i de 0 à n - 1
        ligne <- ligne + EnChaine(t[i])
        Si i < n - 1 Alors
            ligne <- ligne + " "
        FinSi
    FinPour
    Ecrire(ligne)
Fin

Procedure Trier(E/S t : tableau de entier, n : entier)
Variables
    i, j, tmp : entier
    echange : booleen
Debut
    Pour i allant de n - 1 à 1 pas -1 Faire
        echange <- Faux
        Pour j allant de 0 à i - 1 Faire
            Si t[j] > t[j + 1] Alors
                tmp <- t[j]
                t[j] <- t[j + 1]
                t[j + 1] <- tmp
                echange <- Vrai
            FinSi
        FinPour
        Si NON echange Alors
            Retourne
        FinSi
    FinPour
Fin

Debut
    Pour i de 0 à N - 1
        Lire(t[i])
    FinPour
    Afficher(t, N)
    Trier(t, N)
    Afficher(t, N)
Fin

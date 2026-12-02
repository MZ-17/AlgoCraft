Algorithme RechercheLineaire
Variables
    t : tableau[10] de entier
    i, x, position : entier
    trouve : booleen
Debut
    Pour i de 0 à 9
        t[i] <- (i * 7) mod 10
    FinPour
    Lire(x)
    trouve <- Faux
    i <- 0
    TantQue i < 10 ET NON trouve Faire
        Si t[i] = x Alors
            trouve <- Vrai
            position <- i
        FinSi
        i <- i + 1
    FinTantQue
    Si trouve Alors
        Ecrire(x, " trouvé à la position ", position)
    Sinon
        Ecrire(x, " absent")
    FinSi
    Ecrire("trouve = ", trouve)
Fin

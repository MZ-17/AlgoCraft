Algorithme Dichotomie
Variables
    t : tableau[16] de entier
    i, x, debut, fin, milieu, etapes : entier
    trouve : booleen
Debut
    Pour i de 0 à 15
        t[i] <- i * 3 + 1
    FinPour
    Lire(x)
    debut <- 0
    fin <- 15
    trouve <- Faux
    etapes <- 0
    Repeter
        milieu <- (debut + fin) div 2
        etapes <- etapes + 1
        Si t[milieu] = x Alors
            trouve <- Vrai
        SinonSi t[milieu] < x Alors
            debut <- milieu + 1
        Sinon
            fin <- milieu - 1
        FinSi
    Jusqu'à trouve OU debut > fin
    Si trouve Alors
        Ecrire(x, " est à l'indice ", milieu, " (", etapes, " étapes)")
    Sinon
        Ecrire(x, " n'est pas dans le tableau (", etapes, " étapes)")
    FinSi
Fin

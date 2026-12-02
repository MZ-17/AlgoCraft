Algorithme SortirContinuer
Variables
    i, j, x, premier, somme, essais : entier
    t : tableau[6] de entier
    trouve : booleen
Debut
    // Continuer : on saute les multiples de 3
    somme <- 0
    Pour i de 1 à 10
        Si i mod 3 = 0 Alors
            Continuer
        FinSi
        somme <- somme + i
    FinPour
    Ecrire("Somme sans les multiples de 3 : ", somme, " ; i = ", i)
    // Sortir : premier diviseur de 91 (après 1)
    premier <- 0
    Pour i de 2 à 91
        Si 91 mod i = 0 Alors
            premier <- i
            Sortir
        FinSi
    FinPour
    Ecrire("Premier diviseur : ", premier, " ; i = ", i)
    // Sortir dans un TantQue
    x <- 1
    TantQue Vrai Faire
        x <- x * 2
        Si x > 100 Alors
            Sortir
        FinSi
    FinTantQue
    Ecrire("Première puissance de 2 > 100 : ", x)
    // Continuer et Sortir dans un Répéter … Jusqu'à
    essais <- 0
    somme <- 0
    Repeter
        essais <- essais + 1
        Si EstPair(essais) Alors
            Continuer
        FinSi
        somme <- somme + essais
        Si somme > 20 Alors
            Sortir
        FinSi
    Jusqu'à essais >= 100
    Ecrire("Essais : ", essais, " ; somme : ", somme)
    // Sortir ne quitte que la boucle la plus proche
    Pour i de 0 à 5
        t[i] <- i * i
    FinPour
    trouve <- Faux
    Pour i de 1 à 4
        Pour j de 0 à 5
            Si t[j] = i * 4 Alors
                Ecrire("t[", j, "] = ", i, " * 4")
                trouve <- Vrai
                Sortir
            FinSi
        FinPour
    FinPour
    Ecrire("Trouvé : ", trouve)
    // Continuer dans un Pour Chaque et dans un Répéter … Fois
    somme <- 0
    Pour Chaque x Dans t Faire
        Si EstImpair(x) Alors
            Continuer
        FinSi
        somme <- somme + x
    FinPour
    Ecrire("Somme des carrés pairs : ", somme)
    x <- 0
    Repeter 10 Fois
        x <- x + 1
        Si x = 4 Alors
            Sortir
        FinSi
    FinRepeter
    Ecrire("x = ", x)
Fin

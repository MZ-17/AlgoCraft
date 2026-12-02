Algorithme NombresPremiers

Fonction EstPremier(n : entier) : booleen
Variables
    d : entier
Debut
    Si n < 2 Alors
        Retourne Faux
    FinSi
    d <- 2
    TantQue d * d <= n Faire
        Si n mod d = 0 Alors
            Retourne Faux
        FinSi
        d <- d + 1
    FinTantQue
    Retourne Vrai
Fin

Variables
    n, compte : entier
    liste : chaine
Debut
    compte <- 0
    liste <- ""
    Pour n de 1 à 50
        Si EstPremier(n) Alors
            compte <- compte + 1
            liste <- liste + EnChaine(n) + " "
        FinSi
    FinPour
    Ecrire(compte, " nombres premiers : ", liste)
    Ecrire("97 premier ? ", EstPremier(97), " ; 91 premier ? ", EstPremier(91))
Fin

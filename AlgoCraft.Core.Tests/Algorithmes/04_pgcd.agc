Algorithme PGCD
Variables
    a, b, r : entier
Debut
    Lire(a)
    Lire(b)
    Ecrire("PGCD(", a, ", ", b, ") = ")
    TantQue b <> 0 Faire
        r <- a mod b
        a <- b
        b <- r
    FinTantQue
    Ecrire(a)
Fin

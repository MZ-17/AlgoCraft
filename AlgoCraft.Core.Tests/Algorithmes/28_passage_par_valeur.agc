Algorithme PassageParValeur
// Passage par valeur (E, par défaut) : la routine reçoit une COPIE, l'appelant n'est jamais modifié.
// Passage par référence (S, E/S) : la routine agit directement sur la variable de l'appelant.

Structure Point
    x : entier
    y : entier
FinStructure

Procedure DoublerCopie(n : entier)
Debut
    n <- n * 2
    Ecrire("  dans DoublerCopie : n = ", n)
Fin

Procedure DoublerVraiment(E/S n : entier)
Debut
    n <- n * 2
Fin

Procedure Calculer(E a : entier, E b : entier, S somme : entier, S produit : entier)
Debut
    somme <- a + b
    produit <- a * b
Fin

Procedure ViderCopie(t : tableau de entier, n : entier)
Variables
    i : entier
Debut
    Pour i de 0 à n - 1
        t[i] <- 0
    FinPour
    Ecrire("  dans ViderCopie : t[0] = ", t[0])
Fin

Procedure Vider(E/S t : tableau de entier, n : entier)
Variables
    i : entier
Debut
    Pour i de 0 à n - 1
        t[i] <- 0
    FinPour
Fin

Fonction SommeDetruite(t : tableau de entier, n : entier) : entier
Variables
    i, s : entier
Debut
    s <- 0
    Pour i de 0 à n - 1
        s <- s + t[i]
        t[i] <- -1
    FinPour
    Retourne s
FinFonction

Procedure DeplacerCopie(p : Point)
Debut
    p.x <- p.x + 100
Fin

Procedure Deplacer(E/S p : Point)
Debut
    p.x <- p.x + 100
Fin

Fonction Factorielle(n : entier) : entier
Variables
    r : entier
Debut
    r <- 1
    TantQue n > 1 Faire
        r <- r * n
        n <- n - 1
    FinTantQue
    Retourne r
FinFonction

Procedure Echanger(E/S a : entier, E/S b : entier)
Variables
    tmp : entier
Debut
    tmp <- a
    a <- b
    b <- tmp
Fin

Variables
    v, s, p, k : entier
    t : tableau[4] de entier
    pt : Point
Debut
    v <- 5
    DoublerCopie(v)
    Ecrire("par valeur : v = ", v)
    DoublerVraiment(v)
    Ecrire("par référence : v = ", v)

    Calculer(3, 4, s, p)
    Ecrire("sorties : somme = ", s, ", produit = ", p)

    Pour k de 0 à 3
        t[k] <- k + 1
    FinPour
    ViderCopie(t, 4)
    Ecrire("tableau par valeur : ", t[0], t[1], t[2], t[3])
    Ecrire("somme = ", SommeDetruite(t, 4), ", tableau intact : ", t[0], t[1], t[2], t[3])
    Echanger(t[0], t[3])
    Ecrire("après échange : ", t[0], t[1], t[2], t[3])
    Vider(t, 4)
    Ecrire("tableau par référence : ", t[0], t[1], t[2], t[3])

    pt.x <- 1
    pt.y <- 2
    DeplacerCopie(pt)
    Ecrire("structure par valeur : x = ", pt.x)
    Deplacer(pt)
    Ecrire("structure par référence : x = ", pt.x)

    k <- 5
    Ecrire("5! = ", Factorielle(k), " et k vaut toujours ", k)
Fin

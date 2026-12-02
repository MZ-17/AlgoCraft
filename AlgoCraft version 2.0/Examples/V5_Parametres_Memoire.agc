// ════════════════════════════════════════════════════════════════════════
//  Exemple version 5 — PASSAGE DE PARAMÈTRES vu dans la MÉMOIRE
//
//  • Par valeur (mode par défaut) : la routine reçoit une COPIE. Elle peut
//    la modifier, l'original de l'appelant ne bouge pas.
//  • Par référence (E/S, ou S pour une sortie seule) : le paramètre est un
//    AUTRE NOM de la variable de l'appelant. Tout changement est visible.
//
//  À essayer : Pas-à-pas (F10), onglet « Mémoire ». Chaque appel ajoute un
//  cadre à la pile ; un paramètre par référence affiche une flèche « → x »
//  vers l'original, un paramètre par valeur affiche « copie ».
// ════════════════════════════════════════════════════════════════════════
Algorithme ParametresEnMemoire

Constantes
    N = 3

// Par valeur : v est une copie de l'argument
Procedure Doubler(v : entier)
Debut
    v <- v * 2                        // ne change que la copie
    Ecrire("  dans Doubler, v = ", v)
Fin

// Par référence : v désigne la variable de l'appelant
Procedure DoublerES(E/S v : entier)
Debut
    v <- v * 2                        // change la variable de l'appelant
Fin

// S (sortie) : la procédure DONNE une valeur, sans lire l'ancienne
Procedure MinMax(t : tableau[N] de entier, S mini : entier, S maxi : entier)
Variables
    i : entier
Debut
    mini <- t[0]
    maxi <- t[0]
    Pour i de 1 à N - 1
        Si t[i] < mini Alors
            mini <- t[i]
        FinSi
        Si t[i] > maxi Alors
            maxi <- t[i]
        FinSi
    FinPour
    t[0] <- 0                         // t est une copie : l'appelant garde son tableau
Fin

Variables
    x, petit, grand : entier
    valeurs : tableau[N] de entier
Debut
    x <- 5
    Doubler(x)
    Ecrire("Après Doubler (par valeur)   : x = ", x)     // toujours 5
    DoublerES(x)
    Ecrire("Après DoublerES (par E/S)    : x = ", x)     // 10

    valeurs[0] <- 8
    valeurs[1] <- -2
    valeurs[2] <- 13
    MinMax(valeurs, petit, grand)
    Ecrire("Min = ", petit, ", max = ", grand, ", valeurs[0] = ", valeurs[0])
Fin

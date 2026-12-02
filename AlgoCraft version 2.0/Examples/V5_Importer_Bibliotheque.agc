// ════════════════════════════════════════════════════════════════════════
//  Exemple version 5 — IMPORTER un autre fichier .agc
//
//  « Importer » ajoute à cet algorithme les structures, constantes,
//  fonctions et procédures d'un autre fichier, cherché dans le même dossier.
//  On écrit ses outils une seule fois et on les réutilise partout.
//  F12 sur Factorielle ouvre sa définition dans la bibliothèque.
// ════════════════════════════════════════════════════════════════════════
Algorithme UtiliserUneBibliotheque
Importer "V5_BibliothequeOutils.agc"

Variables
    n, a, b : entier
    depart, arrivee : Point          // la structure Point vient de la bibliothèque
Debut
    n <- 6
    Ecrire(n, "! = ", Factorielle(n))
    Ecrire("n vaut toujours ", n, " : il a été passé par valeur")

    a <- 1
    b <- 2
    Echanger(a, b)                   // E/S : a et b sont réellement échangés
    Ecrire("Après Echanger : a = ", a, ", b = ", b)

    depart.x <- 0
    depart.y <- 0
    arrivee.x <- 3
    arrivee.y <- 4
    Ecrire("Distance = ", Distance(depart, arrivee))
    Ecrire("50 € HT = ", PrixTTC(50), " € TTC (TVA de ", TVA * 100, " %)")
Fin

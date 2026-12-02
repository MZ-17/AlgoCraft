// ════════════════════════════════════════════════════════════════════════
//  Exemple version 5 — RÉCURSIVITÉ et ARBRE DES APPELS
//
//  Tours de Hanoï : déplacer n disques de la tour A vers la tour C, un seul
//  disque à la fois, jamais un grand sur un petit. Idée récursive :
//    1. déplacer les n-1 disques du haut sur la tour intermédiaire ;
//    2. déplacer le grand disque ;
//    3. reposer les n-1 disques dessus.
//
//  À essayer : Pas-à-pas (F10), onglet « Appels » : l'arbre montre chaque
//  appel avec ses paramètres, et l'onglet « Mémoire » la pile d'appels.
// ════════════════════════════════════════════════════════════════════════
Algorithme ToursDeHanoi

Variables
    coups : entier                   // variable globale : nombre de déplacements

Procedure Hanoi(n : entier, depart : chaine, arrivee : chaine, milieu : chaine)
Debut
    Si n > 0 Alors                   // cas de base : 0 disque, rien à faire
        Hanoi(n - 1, depart, milieu, arrivee)
        coups <- coups + 1
        Ecrire("Coup ", coups, " : disque ", n, " de ", depart, " vers ", arrivee)
        Hanoi(n - 1, milieu, arrivee, depart)
    FinSi
Fin

// Version fonction : renvoie le nombre de coups (2^n - 1) sans rien afficher
Fonction NombreDeCoups(n : entier) : entier
Debut
    Si n = 0 Alors
        Retourne 0
    FinSi
    Retourne 2 * NombreDeCoups(n - 1) + 1
FinFonction

Debut
    coups <- 0
    Hanoi(3, "A", "C", "B")
    Ecrire("Total : ", coups, " coups ; la formule donne ", NombreDeCoups(3))
Fin

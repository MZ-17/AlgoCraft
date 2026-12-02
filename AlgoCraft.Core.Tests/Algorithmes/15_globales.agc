Algorithme Globales
Constantes
    TAUX = 0.2
    MAX = 5
Variables
    compteur : entier
    total : reel

Procedure Ajouter(montant : reel)
Debut
    total <- total + montant * (1 + TAUX)
    compteur <- compteur + 1
Fin

Fonction Carre(x : entier) : entier
Debut
    Retourne x * x
Fin

Variables
    i : entier
Debut
    compteur <- 0
    total <- 0
    Pour i allant de MAX à 1 pas -1 Faire
        Ajouter(i * 10)
    FinPour
    Ecrire(compteur, " ajouts, total TTC = ", total)
    Pour i de 1 à 10 pas 3
        Ecrire("Carré de ", i, " = ", Carre(i))
    FinPour
    Ecrire("Après la boucle, i = ", i)
    Ecrire(7 / 2, " ", 7 div 2, " ", -7 div 2, " ", 7 mod 3, " ", -7 mod 3, " ", 2 ^ 10, " ", 2 ^ 0.5)
Fin

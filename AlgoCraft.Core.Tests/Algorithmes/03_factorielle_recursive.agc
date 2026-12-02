Algorithme FactorielleRecursive

Fonction Fact(n : entier) : entier
Debut
    Si n <= 1 Alors
        Retourne 1
    Sinon
        Retourne n * Fact(n - 1)
    FinSi
Fin

Variables
    k : entier
Debut
    Pour k allant de 0 à 12 Faire
        Ecrire(k, "! = ", Fact(k))
    FinPour
Fin

// Exemple : rechercher une valeur dans un tableau (recherche séquentielle)
Algorithme RechercheValeur

Variables
    N : entier
    i : entier
    tab : tableau[100] de entier
    cle : entier                      // la valeur cherchée
    trouve : booleen                  // Vrai dès que la valeur est trouvée

Debut
    Ecrire("Taille du tableau (au plus 100) ?")
    Lire(N)
    Pour i allant de 0 à N - 1 Faire
        Ecrire("Valeur pour tab[", i, "] :")
        Lire(tab[i])
    FinPour

    Ecrire("Valeur à rechercher ?")
    Lire(cle)

    // On parcourt le tableau et on s'arrête dès que la valeur est trouvée.
    // Avec un Pour, c'est l'instruction « Sortir » qui arrête la boucle.
    trouve <- Faux
    Pour i allant de 0 à N - 1 Faire
        Si tab[i] = cle Alors
            trouve <- Vrai
            Ecrire("Valeur trouvée à l'indice ", i)
            Sortir                    // inutile de regarder les cases suivantes
        FinSi
    FinPour

    // NON inverse une condition : NON trouve est vrai quand trouve vaut Faux
    Si NON trouve Alors
        Ecrire("Valeur non trouvée")
    FinSi
Fin

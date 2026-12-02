Algorithme Chaines
Variables
    mot, inverse, debut : chaine
    i, n : entier
    palindrome : booleen
Debut
    Lire(mot)
    n <- Longueur(mot)
    inverse <- ""
    Pour i de n - 1 à 0 pas -1
        inverse <- inverse + mot[i]
    FinPour
    palindrome <- Minuscule(mot) = Minuscule(inverse)
    Ecrire("Mot : ", mot, " (", n, " lettres)")
    Ecrire("À l'envers : ", inverse)
    Ecrire("Majuscules : ", Majuscule(mot))
    debut <- SousChaine(mot, 0, 3)
    Ecrire("Début : ", debut)
    Ecrire("Palindrome : ", palindrome)
    Si "abc" < "abd" ET mot <> "" Alors
        Ecrire("comparaison OK")
    FinSi
Fin

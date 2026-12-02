Algorithme PourChaque
// Boucle « Pour Chaque » sur un tableau, sur un tableau de taille variable et sur un texte
Variables
    notes : tableau[5] de entier
    valeurs : tableau[n] de reel
    note, i, n, somme, voyelles : entier
    v, total : reel
    lettre : chaine
Debut
    Pour i de 0 à Longueur(notes) - 1
        notes[i] <- (i + 1) * 3
    FinPour
    somme <- 0
    Pour Chaque note Dans notes Faire
        somme <- somme + note
    FinPour
    Ecrire("Somme : ", somme, " sur ", Longueur(notes), " notes")
    Lire(n)
    Pour i de 0 à n - 1
        valeurs[i] <- i / 2
    FinPour
    total <- 0
    Pour chaque v dans valeurs
        total <- total + v
    FinPour
    Ecrire("Total : ", total, " (", Longueur(valeurs), " valeurs)")
    voyelles <- 0
    Pour Chaque lettre Dans "algorithmique" Faire
        Si Contient("aeiouy", lettre) Alors
            voyelles <- voyelles + 1
        FinSi
    FinPour
    Ecrire("Voyelles : ", voyelles)
    // La variable de parcours peut être utilisée après la boucle
    Ecrire("Dernière lettre lue : ", lettre)
Fin

Algorithme Moyenne
Variables
    n, i : entier
    note, somme, moyenne, maxi : reel
    notes : tableau[n] de reel
Debut
    Lire(n)
    somme <- 0
    Pour i de 0 à n - 1
        Lire(notes[i])
        somme <- somme + notes[i]
    FinPour
    moyenne <- somme / n
    maxi <- notes[0]
    Pour i de 1 à n - 1
        maxi <- Maximum(maxi, notes[i])
    FinPour
    Ecrire("Moyenne : ", moyenne)
    Ecrire("Arrondie : ", Arrondi(moyenne), " ou ", Arrondi(moyenne, 2))
    Ecrire("Meilleure : ", maxi, " ; partie entière : ", Ent(maxi))
    Si moyenne >= 10 Alors
        Ecrire("Admis")
    Sinon
        Ecrire("Ajourné")
    FinSi
Fin

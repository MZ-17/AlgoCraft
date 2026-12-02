Algorithme ParametresParReference

Structure Compte
    titulaire : chaine
    solde : reel
FinStructure

// Passage par référence : E/S (ou var / ref) — la procédure agit sur la variable de l'appelant
Procedure Echanger(E/S a : entier, E/S b : entier)
Variables
    tmp : entier
Debut
    tmp <- a
    a <- b
    b <- tmp
Fin

Procedure Incrementer(E/S x : entier)
Debut
    x <- x + 1
Fin

Procedure DoubleIncrement(var y : entier)
Debut
    Incrementer(y)
    Incrementer(y)
Fin

Procedure Crediter(E/S c : Compte, montant : reel)
Debut
    Si montant <= 0 Alors
        Ecrire("Montant refusé : ", montant)
        Retourne
    FinSi
    c.solde <- c.solde + montant
Fin

Procedure Normaliser(ref texte : chaine)
Debut
    texte <- Majuscule(texte) + "!"
Fin

Variables
    t : tableau[6] de entier
    i, j, a, b : entier
    cpt : Compte
    mot : chaine
Debut
    a <- 1
    b <- 2
    Echanger(a, b)
    Ecrire("a = ", a, ", b = ", b)
    Incrementer(a)
    DoubleIncrement(b)
    Ecrire("a = ", a, ", b = ", b)

    t[0] <- 9
    t[1] <- 4
    t[2] <- 7
    t[3] <- 1
    t[4] <- 8
    t[5] <- 2
    Pour i de 0 à 4
        Pour j de 0 à 4 - i
            Si t[j] > t[j + 1] Alors
                Echanger(t[j], t[j + 1])
            FinSi
        FinPour
    FinPour
    Ecrire(t[0], t[1], t[2], t[3], t[4], t[5])

    cpt.titulaire <- "Moussa"
    cpt.solde <- 100
    Crediter(cpt, 50.5)
    Crediter(cpt, -3)
    Ecrire(cpt.titulaire, " : ", cpt.solde)
    mot <- "bonjour"
    Normaliser(mot)
    Ecrire(mot)
Fin

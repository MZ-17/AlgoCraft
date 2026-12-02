Algorithme CasDifficiles

Constantes
    SALUT = "Bonjour"
    PI = 3.14159

Structure Eleve
    nom : chaine
    note : reel
    admis : booleen
FinStructure

Fonction Initiales(prenom : chaine, nom : chaine) : chaine
Debut
    Retourne Majuscule(prenom[0] + nom[0])
Fin

Fonction Encadrer(texte : chaine) : chaine
Debut
    texte <- "[" + texte + "]"
    Retourne texte
Fin

Fonction SommeRec(t : tableau de entier, n : entier) : entier
Debut
    Si n = 0 Alors
        Retourne 0
    FinSi
    Retourne t[n - 1] + SommeRec(t, n - 1)
Fin

Fonction Meilleur(classe : tableau de Eleve, n : entier) : Eleve
Variables
    i, k : entier
Debut
    k <- 0
    Pour i de 1 à n - 1
        Si classe[i].note > classe[k].note Alors
            k <- i
        FinSi
    FinPour
    Retourne classe[k]
Fin

Variables
    lignes, colonnes, i, j, n, pas : entier
    m : tableau[lignes, colonnes] de entier
    mots : tableau[4] de chaine
    classe : tableau[n] de Eleve
    nombres : tableau[5] de entier
    x : reel
    ok, drapeau : booleen
    e : Eleve
    resultat : chaine
Debut
    Lire(lignes)
    Lire(colonnes)
    Pour i de 0 à lignes - 1
        Pour j de 0 à colonnes - 1
            m[i, j] <- i * colonnes + j
        FinPour
    FinPour
    Ecrire("m[", lignes - 1, ",", colonnes - 1, "] = ", m[lignes - 1, colonnes - 1])

    mots[0] <- "zèbre"
    mots[1] <- "abricot"
    mots[2] <- "Mangue"
    mots[3] <- "banane"
    resultat <- mots[0]
    Pour i de 1 à 3
        Si mots[i] < resultat Alors
            resultat <- mots[i]
        FinSi
    FinPour
    Ecrire("Plus petit mot : ", resultat, " ; ", Encadrer(resultat), " ; ", Initiales("ada", "lovelace"))
    Ecrire(SALUT + ", " + mots[1] + " ! PI ≈ " + EnChaine(PI))

    n <- 3
    classe[0].nom <- "Awa"
    classe[0].note <- 14.5
    classe[1].nom <- "Bilal"
    classe[1].note <- 17.25
    classe[2].nom <- "Chloé"
    classe[2].note <- 9
    Pour i de 0 à n - 1
        classe[i].admis <- classe[i].note >= 10
    FinPour
    e <- Meilleur(classe, n)
    Ecrire("Meilleur : ", e.nom, " (", e.note, ") admis = ", e.admis, " ; Chloé admise = ", classe[2].admis)

    Pour i de 0 à 4
        nombres[i] <- (i + 1) * (i + 1)
    FinPour
    Ecrire("Somme récursive = ", SommeRec(nombres, 5))

    x <- 0
    Pour x de 0.5 à 2 pas 0.5
        Ecrire("x = ", x)
    FinPour
    Lire(pas)
    Pour i de 10 à 0 pas -pas
        Ecrire("compte à rebours ", i)
    FinPour

    Lire(ok)
    drapeau <- NON ok OU (lignes > 1 ET colonnes > 1)
    Si NON (ok ET drapeau) Alors
        Ecrire("cas A")
    SinonSi ok Alors
        Ecrire("cas B")
    Sinon
        Ecrire("cas C")
    FinSi
    Ecrire(Maximum(2, 7.5, 3), " ", Minimum(4, -1, 9), " ", Absolu(-3), " ", Absolu(-2.5), " ", Puissance(2, 3))
    Ecrire(Longueur("été"), " ", SousChaine("algorithme", 4, 4), " ", EnEntier("42") + 1, " ", EnReel("2,5") * 2)
Fin

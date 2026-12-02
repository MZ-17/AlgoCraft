Algorithme BouclesAvancees
// Cas difficiles des nouvelles boucles : routines, imbrications, noms déjà pris, compteur utilisé après la boucle
Variables
    tour, indice_x, i, k, total, pas : entier
    t : tableau[4] de entier
    mots : tableau[3] de chaine
    mot, lettre : chaine

Fonction SommePositifs() : entier
Variables
    v : tableau[5] de entier
    j, s, x : entier
Debut
    Pour j de 0 à 4
        v[j] <- j - 2
    FinPour
    s <- 0
    Pour Chaque x Dans v Faire
        Si x <= 0 Alors
            Continuer
        FinSi
        s <- s + x
    FinPour
    Retourne s
FinFonction

Procedure CompterLettres(texte : chaine)
Variables
    c : chaine
    n : entier
Debut
    n <- 0
    Pour Chaque c Dans texte
        Si c = " " Alors
            Sortir
        FinSi
        n <- n + 1
    FinPour
    Ecrire("Premier mot : ", n, " lettres")
FinProcedure

Debut
    // Les noms « tour » et « indice_x » appartiennent à l'élève : les compteurs cachés en prennent d'autres
    tour <- 100
    indice_x <- 200
    Repeter 2 Fois
        tour <- tour + 1
    FinRepeter
    Pour i de 0 à 3
        t[i] <- 10 * i
    FinPour
    total <- 0
    Pour Chaque x Dans t
        total <- total + x
        indice_x <- indice_x + 1
    FinPour
    Ecrire(tour, " ", indice_x, " ", total)
    Ecrire("Somme des positifs : ", SommePositifs())
    CompterLettres("Bonjour tout le monde")
    // Pour Chaque imbriqués
    mots[0] <- "ab"
    mots[1] <- "cde"
    mots[2] <- "f"
    total <- 0
    Pour Chaque mot Dans mots
        Pour Chaque lettre Dans mot
            total <- total + 1
        FinPour
    FinPour
    Ecrire("Lettres : ", total)
    // Continuer avec un compteur utilisé après la boucle (et un pas)
    total <- 0
    Pour k de 1 à 20 pas 3
        Si k mod 2 = 0 Alors
            Continuer
        FinSi
        total <- total + k
    FinPour
    Ecrire("Total : ", total, " ; k = ", k)
    pas <- 2
    Pour k de 10 à 1 pas -pas
        Si k = 6 Alors
            Continuer
        FinSi
        Si k = 2 Alors
            Sortir
        FinSi
        Ecrire("k = ", k)
    FinPour
    Ecrire("après : k = ", k)
    Ecrire(EnEntier(3 + 4) * 2, " ", Ent(7 + 1) * 2, " ", Longueur(t) * 2)
Fin

Algorithme ListesPilesFiles
// Listes (taille variable), piles et files

Structure Tache
    nom : chaine
    duree : entier
FinStructure

// Une liste passée par valeur est une copie : la vider ici ne touche pas l'appelant
Fonction Total(l : liste de entier) : entier
Variables
    s, x : entier
Debut
    s <- 0
    Pour Chaque x Dans l Faire
        s <- s + x
    FinPour
    Vider(l)
    Retourne s
FinFonction

// E/S : la procédure modifie la liste de l'appelant
Procedure AjouterCarres(E/S l : liste de entier, n : entier)
Variables
    i : entier
Debut
    Pour i de 1 à n
        Ajouter(l, i * i)
    FinPour
Fin

Variables
    nombres, copie : liste de entier
    pile : pile de chaine
    file : file de Tache
    t : Tache
    mot : chaine
    i : entier
Debut
    AjouterCarres(nombres, 4)
    Ecrire("carrés : ", nombres[0], nombres[1], nombres[2], nombres[3], " (", Longueur(nombres), " éléments)")
    Ecrire("total : ", Total(nombres), ", toujours ", Longueur(nombres), " éléments")
    Inserer(nombres, 0, 100)
    Supprimer(nombres, 2)
    nombres[1] <- nombres[1] * 10
    Ecrire("après insertion et suppression : ", nombres[0], nombres[1], nombres[2], nombres[3])
    Ecrire("position de 16 : ", IndiceDe(nombres, 16), ", position de 5 : ", IndiceDe(nombres, 5))
    copie <- nombres
    Vider(copie)
    Ecrire("copie vidée : ", EstVide(copie), ", originale : ", Longueur(nombres))

    // Pile : dernier entré, premier sorti
    Pour Chaque mot Dans "abc" Faire
        Empiler(pile, mot)
    FinPour
    Ecrire("sommet : ", Sommet(pile))
    mot <- ""
    TantQue Non EstVide(pile) Faire
        mot <- mot + Depiler(pile)
    FinTantQue
    Ecrire("inversé : ", mot)

    // File : premier entré, premier sorti
    Pour i de 1 à 3
        t.nom <- "tâche " + EnChaine(i)
        t.duree <- i * 5
        Enfiler(file, t)
    FinPour
    t.nom <- "modifiée"
    Ecrire("en tête : ", Tete(file).nom)
    TantQue Non EstVide(file) Faire
        t <- Defiler(file)
        Ecrire(t.nom, " : ", t.duree, " min")
    FinTantQue
Fin

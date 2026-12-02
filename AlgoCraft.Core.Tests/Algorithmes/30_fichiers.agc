Algorithme FichiersTexte
// Fichiers texte : écrits et lus dans le dossier de l'algorithme
Variables
    lignes : liste de chaine
    ligne : chaine
    i, total : entier
Debut
    EcrireFichier("notes.txt", "Ali;12")
    AjouterFichier("notes.txt", "")
    AjouterFichier("notes.txt", "Bea;15")
    AjouterFichier("notes.txt", "Cyril;9")
    Ecrire("existe : ", FichierExiste("notes.txt"), ", absent : ", FichierExiste("absent.txt"))
    lignes <- LignesFichier("notes.txt")
    Ecrire(Longueur(lignes), " lignes")
    total <- 0
    Pour Chaque ligne Dans lignes Faire
        i <- Position(ligne, ";")
        Ecrire(SousChaine(ligne, 0, i), " a ", SousChaine(ligne, i + 1, Longueur(ligne) - i - 1))
        total <- total + EnEntier(SousChaine(ligne, i + 1, Longueur(ligne) - i - 1))
    FinPour
    Ecrire("moyenne : ", total / Longueur(lignes))
    Ecrire("taille du fichier : ", Longueur(LireFichier("notes.txt")), " caractères")
Fin

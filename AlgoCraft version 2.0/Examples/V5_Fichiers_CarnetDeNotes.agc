// ════════════════════════════════════════════════════════════════════════
//  Exemple version 5 — FICHIERS TEXTE
//
//  Un algorithme peut garder des données d'une exécution à l'autre dans un
//  fichier texte rangé DANS LE DOSSIER DE L'ALGORITHME :
//    EcrireFichier(nom, texte)   remplace tout le contenu du fichier
//    AjouterFichier(nom, texte)  ajoute le texte puis un retour à la ligne
//    LireFichier(nom)            renvoie tout le contenu (une chaine)
//    LignesFichier(nom)          renvoie la liste des lignes
//    FichierExiste(nom)          Vrai si le fichier est là
//
//  Sécurité : seuls les fichiers texte (.txt .csv .dat .json .md .log) du
//  dossier de l'algorithme sont permis ; « .. » et les chemins comme C:\ sont
//  refusés. Enregistrez l'algorithme avant de l'exécuter.
// ════════════════════════════════════════════════════════════════════════
Algorithme CarnetDeNotes

Constantes
    FICHIER = "carnet.csv"          // une ligne par élève : nom;note

// Découpe « nom;note » : renvoie la partie avant le « ; »
Fonction NomDe(ligne : chaine) : chaine
Debut
    Retourne SousChaine(ligne, 0, Position(ligne, ";"))
FinFonction

// Renvoie la note (après le « ; ») convertie en réel
Fonction NoteDe(ligne : chaine) : reel
Variables
    p : entier
Debut
    p <- Position(ligne, ";")
    Retourne EnReel(SousChaine(ligne, p + 1, Longueur(ligne) - p - 1))
FinFonction

Variables
    lignes : liste de chaine        // LignesFichier renvoie une liste
    ligne : chaine
    total, meilleure : reel
    premier : chaine
Debut
    // 1) Écrire le fichier (il est recréé à chaque exécution)
    EcrireFichier(FICHIER, "Awa;15.5")     // pas de retour à la ligne final…
    AjouterFichier(FICHIER, "")            // … AjouterFichier le met : la ligne est terminée
    AjouterFichier(FICHIER, "Bruno;11")
    AjouterFichier(FICHIER, "Chloé;17")
    AjouterFichier(FICHIER, "Didier;8.5")
    Ecrire("Fichier écrit : ", FichierExiste(FICHIER))

    // 2) Le relire ligne par ligne
    lignes <- LignesFichier(FICHIER)
    total <- 0
    meilleure <- -1
    Pour Chaque ligne Dans lignes Faire
        Ecrire(NomDe(ligne), " : ", NoteDe(ligne))
        total <- total + NoteDe(ligne)
        Si NoteDe(ligne) > meilleure Alors
            meilleure <- NoteDe(ligne)
            premier <- NomDe(ligne)
        FinSi
    FinPour

    // 3) Résultats, ajoutés à la fin d'un second fichier (historique)
    Ecrire("Moyenne de la classe : ", total / Longueur(lignes))
    Ecrire("Meilleure note : ", premier, " avec ", meilleure)
    EcrireFichier("bilan.txt", "Moyenne : " & EnChaine(total / Longueur(lignes)))
    Ecrire("Contenu de bilan.txt : ", LireFichier("bilan.txt"))
Fin

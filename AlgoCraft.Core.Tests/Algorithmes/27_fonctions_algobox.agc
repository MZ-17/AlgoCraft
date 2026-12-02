// Fonctions ajoutées en version 4.2 (dont celles d'AlgoBox)
Algorithme FonctionsAlgoBox
Variables
    notes : tableau[7] de entier
    mesures : tableau[4] de reel
    i : entier
Debut
    // Arithmétique
    Ecrire("Pgcd(84, 36) = ", Pgcd(84, 36), " ; Ppcm(4, 6) = ", Ppcm(4, 6))
    Ecrire("Premiers jusqu'à 20 :")
    Pour i allant de 1 à 20 Faire
        Si EstPremier(i) Alors
            Ecrire(i)
        FinSi
    FinPour
    Ecrire("5! = ", Factorielle(5), " ; Signe(-3) = ", Signe(-3), " ; Signe(0) = ", Signe(0))
    Ecrire("Acos(1) = ", Acos(1), " ; Asin(1) arrondi = ", Arrondi(Asin(1), 4), " ; Atan(1) arrondi = ", Arrondi(Atan(1), 4))
    // Probabilités
    Ecrire("CoeffBinomial(5, 2) = ", CoeffBinomial(5, 2), " ; ALGOBOX_NB_COMBINAISONS(10, 3) = ", ALGOBOX_NB_COMBINAISONS(10, 3))
    Ecrire("LoiBinomiale(4, 0.5, 2) = ", LoiBinomiale(4, 0.5, 2))
    Ecrire("LoiNormaleCR(1.96) = ", Arrondi(LoiNormaleCR(1.96), 4))
    Ecrire("LoiNormale(10, 2, 12) = ", Arrondi(LoiNormale(10, 2, 12), 4))
    Ecrire("InverseLoiNormaleCR(0.975) = ", Arrondi(InverseLoiNormaleCR(0.975), 4))
    Ecrire("InverseLoiNormale(100, 15, 0.5) = ", Arrondi(InverseLoiNormale(100, 15, 0.5), 4))
    // Statistiques sur un tableau d'entiers
    notes[0] <- 12
    notes[1] <- 7
    notes[2] <- 15
    notes[3] <- 9
    notes[4] <- 18
    notes[5] <- 7
    notes[6] <- 11
    Ecrire("Somme = ", Somme(notes), " ; Moyenne = ", Arrondi(Moyenne(notes), 4))
    Ecrire("Variance = ", Arrondi(Variance(notes), 4), " ; Écart-type = ", Arrondi(EcartType(notes), 4))
    Ecrire("Médiane = ", Mediane(notes), " ; Q1 = ", Quartile1(notes), " ; Q3 = ", Quartile3(notes))
    Ecrire("Q1 bis = ", Quartile1Bis(notes), " ; Q3 bis = ", Quartile3Bis(notes))
    Ecrire("Min = ", MinTableau(notes), " en ", PosMin(notes), " ; Max = ", MaxTableau(notes), " en ", PosMax(notes))
    Ecrire("Somme des cases 1 à 3 = ", Somme(notes, 1, 3), " ; médiane des cases 0 à 3 = ", Mediane(notes, 0, 3))
    // Statistiques sur un tableau de réels
    mesures[0] <- 2.5
    mesures[1] <- 1.5
    mesures[2] <- 4
    mesures[3] <- 3
    Ecrire("Somme = ", Somme(mesures), " ; Médiane = ", Mediane(mesures), " ; Max = ", MaxTableau(mesures))
    // Le dessin n'apparaît que dans AlgoCraft (onglet Graphique) : il n'écrit rien ici
    TracerSegment(0, 0, 1, 1, "rouge")
    TracerPoint(1, 1)
    EffacerDessin()
Fin

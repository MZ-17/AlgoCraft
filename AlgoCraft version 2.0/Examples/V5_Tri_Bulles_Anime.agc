// ════════════════════════════════════════════════════════════════════════
//  Exemple version 5 — ANIMATION D'UN TABLEAU (tri à bulles)
//
//  À essayer : Pas-à-pas (F10), onglet « Tableaux » : chaque case lue
//  s'allume en bleu, chaque case modifiée en orange. On voit les grandes
//  valeurs « remonter » vers la fin comme des bulles.
//  Le bouton « Retour » (Maj+F10) revient une instruction en arrière.
// ════════════════════════════════════════════════════════════════════════
Algorithme TriABulles

Constantes
    N = 6

// Le tableau est passé en E/S : la procédure trie le tableau de l'appelant.
Procedure Trier(E/S t : tableau[N] de entier)
Variables
    i, j, tmp : entier
    echange : booleen
Debut
    // Après chaque passage, la plus grande valeur restante est à sa place (case i)
    Pour i de N - 1 à 1 pas -1
        echange <- Faux                   // aucun échange pour l'instant dans ce passage
        Pour j de 0 à i - 1
            Si t[j] > t[j + 1] Alors      // deux voisines dans le désordre
                tmp <- t[j]               // échange avec une variable temporaire
                t[j] <- t[j + 1]
                t[j + 1] <- tmp
                echange <- Vrai
            FinSi
        FinPour
        Si non echange Alors
            Sortir                        // déjà trié : on s'arrête plus tôt
        FinSi
    FinPour
Fin

Variables
    notes : tableau[N] de entier
    k : entier
Debut
    // Remplissage du tableau dans le désordre
    notes[0] <- 14
    notes[1] <- 3
    notes[2] <- 18
    notes[3] <- 7
    notes[4] <- 11
    notes[5] <- 2
    Trier(notes)                          // notes est modifié (passage E/S)
    // Affichage du tableau trié
    Pour k de 0 à N - 1
        Ecrire("notes[", k, "] = ", notes[k])
    FinPour
Fin

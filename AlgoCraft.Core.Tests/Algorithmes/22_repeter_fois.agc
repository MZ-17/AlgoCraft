Algorithme RepeterFois
Variables
    n, compteur, total : entier
    ligne : chaine
Debut
    Repeter 3 Fois
        Ecrire("Bonjour")
    FinRepeter
    Lire(n)
    ligne <- ""
    total <- 0
    compteur <- 0
    Répéter n fois
        compteur <- compteur + 1
        ligne <- ligne + "*"
        // Boucles imbriquées : chaque « Répéter … Fois » a son propre compteur caché
        Repeter compteur Fois
            total <- total + 1
        Fin Repeter
    FinRépéter
    Ecrire(ligne, " ", total)
    Repeter 0 Fois
        Ecrire("jamais affiché")
    FinRepeter
    Repeter n - 5 Fois
        Ecrire("jamais affiché non plus")
    FinRepeter
    Ecrire("Fin")
Fin

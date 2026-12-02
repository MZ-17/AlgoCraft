Algorithme SaisieControlee
Variables
    age : entier
    nom : chaine
    majeur : booleen
    essais : entier
Debut
    essais <- 0
    Repeter
        Ecrire("Âge (entre 0 et 120) :")
        Lire(age)
        essais <- essais + 1
    Jusqu'à age >= 0 ET age <= 120
    Lire(nom)
    majeur <- age >= 18
    Si majeur Alors
        Ecrire(nom, " est majeur (", essais, " essais)")
    Sinon
        Ecrire(nom, " est mineur (", essais, " essais)")
    FinSi
    Ecrire("Dans 10 ans : " + EnChaine(age + 10) + " ans")
Fin

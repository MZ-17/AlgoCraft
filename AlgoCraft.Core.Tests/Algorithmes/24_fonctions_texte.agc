Algorithme FonctionsTexte
Variables
    phrase, mot, code : chaine
    i, p : entier
Debut
    Lire(phrase)
    Ecrire("[", SansEspaces(phrase), "]")
    phrase <- SansEspaces(phrase)
    Ecrire("Position de 'algo' : ", Position(phrase, "algo"))
    Ecrire("Position de 'xyz' : ", Position(phrase, "xyz"))
    Ecrire("Contient 'super' : ", Contient(phrase, "super"), " ; contient 'Super' : ", Contient(phrase, "Super"))
    Ecrire(Remplacer(phrase, "super", "genial"))
    Ecrire(Remplacer("a-b-c-d", "-", " + "))
    Ecrire(Inverser("Bonjour"), " / ", Inverser(""), " / ", Inverser("x"))
    mot <- "radar"
    Si Inverser(mot) = mot Alors
        Ecrire(mot, " est un palindrome")
    FinSi
    Ecrire("Code de A : ", CodeCar("A"), " ; caractère 97 : ", Car(97))
    // Chiffrement de César (décalage de 3) avec CodeCar et Car
    code <- ""
    Pour i de 0 à Longueur(mot) - 1
        p <- CodeCar(mot[i]) - CodeCar("a")
        code <- code + Car(CodeCar("a") + (p + 3) mod 26)
    FinPour
    Ecrire("César : ", code)
    Ecrire(Majuscule(SousChaine(phrase, 0, 1)) + SousChaine(phrase, 1, Longueur(phrase) - 1))
Fin

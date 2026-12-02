// ════════════════════════════════════════════════════════════════════════
//  Exemple version 5 — LISTES, PILES et FILES
//
//  Un tableau a une taille fixée à la déclaration. Une liste, une pile ou une
//  file commence VIDE et grandit (ou rétrécit) pendant l'exécution :
//    • liste de T : on ajoute où l'on veut, on lit et modifie avec l[i] ;
//    • pile de T  : le DERNIER entré est le PREMIER sorti (pile d'assiettes) ;
//    • file de T  : le PREMIER entré est le PREMIER sorti (file d'attente).
//
//  À essayer : lancez le Pas-à-pas (F10) et ouvrez l'onglet « Tableaux »
//  pour voir les éléments arriver et partir.
// ════════════════════════════════════════════════════════════════════════
Algorithme PilesFilesListes

// Un client attend à la caisse : une structure peut aller dans une file
Structure Client
    nom : chaine
    articles : entier
FinStructure

// ── Vérifie qu'une expression a des parenthèses bien imbriquées ──────────
// Chaque symbole ouvrant est empilé ; un symbole fermant doit correspondre
// au sommet de la pile. La pile doit être vide à la fin.
Fonction Equilibree(expr : chaine) : booleen
Variables
    p : pile de chaine        // vide au départ
    i : entier
    c, haut : chaine
Debut
    Pour i de 0 à Longueur(expr) - 1
        c <- expr[i]
        Si c = "(" ou c = "[" Alors
            Empiler(p, c)                 // on pose c au sommet
        SinonSi c = ")" ou c = "]" Alors
            Si EstVide(p) Alors
                Retourne Faux             // fermant sans ouvrant
            FinSi
            haut <- Depiler(p)            // on retire le sommet
            Si (c = ")" et haut <> "(") ou (c = "]" et haut <> "[") Alors
                Retourne Faux             // mauvais couple : ( ]
            FinSi
        FinSi
    FinPour
    Retourne EstVide(p)                   // il ne doit rien rester d'ouvert
FinFonction

// ── Une liste passée PAR VALEUR est une copie ─────────────────────────────
// La fonction peut vider sa copie : la liste de l'appelant ne change pas.
Fonction Somme(l : liste de entier) : entier
Variables
    s, x : entier
Debut
    s <- 0
    Pour Chaque x Dans l Faire            // parcourt les éléments dans l'ordre
        s <- s + x
    FinPour
    Vider(l)                              // ne vide que la copie !
    Retourne s
FinFonction

// ── Une liste passée en E/S est celle de l'appelant ───────────────────────
Procedure AjouterPairs(E/S l : liste de entier, n : entier)
Variables
    i : entier
Debut
    Pour i de 1 à n
        Ajouter(l, 2 * i)                 // ajoute à la fin de la liste de l'appelant
    FinPour
Fin

// Affiche le verdict de Equilibree pour une expression
Procedure TesterParentheses(expr : chaine)
Debut
    Si Equilibree(expr) Alors
        Ecrire(expr, " est bien parenthésée")
    Sinon
        Ecrire(expr, " est mal parenthésée")
    FinSi
Fin

Variables
    nombres : liste de entier
    caisse : file de Client
    c : Client
Debut
    // 1) Listes
    AjouterPairs(nombres, 5)              // nombres = [2, 4, 6, 8, 10]
    Ecrire("Liste : ", Longueur(nombres), " éléments, le premier vaut ", nombres[0])
    Ecrire("Somme = ", Somme(nombres), " ; la liste a toujours ", Longueur(nombres), " éléments")
    Inserer(nombres, 0, 100)              // [100, 2, 4, 6, 8, 10]
    Supprimer(nombres, 3)                 // retire la case 3 (le 6)
    Ecrire("Position de 8 : ", IndiceDe(nombres, 8), " ; position de 7 : ", IndiceDe(nombres, 7))

    // 2) Pile
    TesterParentheses("(a[b])")
    TesterParentheses("(a]")
    TesterParentheses("((b)")

    // 3) File : les clients passent dans leur ordre d'arrivée
    c.nom <- "Awa"
    c.articles <- 3
    Enfiler(caisse, c)
    c.nom <- "Bruno"
    c.articles <- 12
    Enfiler(caisse, c)
    c.nom <- "Chloé"
    c.articles <- 1
    Enfiler(caisse, c)
    Ecrire("Prochain client : ", Tete(caisse).nom)
    TantQue non EstVide(caisse) Faire
        c <- Defiler(caisse)              // retire le premier de la file
        Ecrire(c.nom, " passe en caisse avec ", c.articles, " article(s)")
    FinTantQue
Fin

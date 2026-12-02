using System;
using System.Collections.Generic;
using System.Linq;
using AlgoCraft.Core.Lexique;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Exemples d'algorithmes livrés avec l'application (menu Fichier › Ouvrir un exemple, page d'accueil).
    /// Version 4.1 : chaque exemple est commenté ligne par ligne pour les débutants, et existe en français et en anglais :
    /// le code est écrit en français ; en anglais, les commentaires et les textes affichés sont remplacés par leur traduction
    /// (liste « Textes ») puis les mots-clés sont traduits par <see cref="TraducteurMotsCles"/>.
    /// Les noms de variables restent ceux du code d'origine.
    /// </summary>
    public static class ExemplesIntegres
    {
        private sealed class Exemple
        {
            public string TitreFr, TitreEn, Code;
            /// <summary>Commentaires et textes : français → anglais.</summary>
            public (string fr, string en)[] Textes;
        }

        /// <summary>Titre affiché → code de l'exemple, dans la langue de l'interface et dans l'ordre d'affichage.</summary>
        public static Dictionary<string, string> Obtenir() => Obtenir(Libelles.Anglais);

        public static Dictionary<string, string> Obtenir(bool anglais)
        {
            var d = new Dictionary<string, string>();
            foreach (var e in _exemples) d[anglais ? e.TitreEn : e.TitreFr] = anglais ? EnAnglais(e) : e.Code;
            return d;
        }

        /// <summary>Code d'un exemple d'après son titre, en français ou en anglais (la langue a pu changer entre-temps).</summary>
        public static string Trouver(string titre)
        {
            var e = _exemples.FirstOrDefault(x => x.TitreFr == titre || x.TitreEn == titre);
            if (e == null) return null;
            return Libelles.Anglais ? EnAnglais(e) : e.Code;
        }

        /// <summary>Algorithme affiché au démarrage (fonction et procédure), dans la langue de l'interface.</summary>
        public static string Demarrage => Libelles.Anglais ? EnAnglais(_demarrage) : _demarrage.Code;

        /// <summary>Vrai si le texte est l'algorithme de démarrage (dans l'une ou l'autre langue), donc sans modification de l'utilisateur.</summary>
        public static bool EstDemarrage(string code)
        {
            if (code == null) return false;
            string c = code.Replace("\r\n", "\n");
            return c == _demarrage.Code.Replace("\r\n", "\n") || c == EnAnglais(_demarrage).Replace("\r\n", "\n");
        }

        private static readonly Dictionary<Exemple, string> _cacheAnglais = new Dictionary<Exemple, string>();

        private static string EnAnglais(Exemple e)
        {
            lock (_cacheAnglais)
            {
                if (_cacheAnglais.TryGetValue(e, out var deja)) return deja;
                string code = e.Code;
                // Les textes les plus longs d'abord : un texte court peut faire partie d'un plus long
                foreach (var (fr, en) in e.Textes.OrderByDescending(t => t.fr.Length)) code = code.Replace(fr, en);
                string r;
                try { r = TraducteurMotsCles.VersAnglais(code); }
                catch (Exception) { r = code; }
                _cacheAnglais[e] = r;
                return r;
            }
        }

        private static readonly Exemple _eleve_01 = new Exemple
        {
            TitreFr = @"eleve_01 — Bonjour le monde",
            TitreEn = @"eleve_01 — Hello world",
            Code = @"// Mon premier algorithme : il affiche un message à l'écran.
// Un algorithme commence par son nom, puis la liste des variables, puis les instructions entre Debut et Fin.
Algorithme BonjourMonde

// Section Variables : on y déclare chaque variable avec son type.
Variables
    message : chaine          // une « chaine » contient du texte

Debut
    // La flèche <- range une valeur dans une variable (on dit « affecter »).
    message <- ""Bonjour, le monde !""
    // Ecrire affiche ce qu'on lui donne, puis passe à la ligne.
    Ecrire(message)
    Ecrire(""On peut aussi écrire un texte directement."")
Fin",
            Textes = new[]
            {
                (@"Mon premier algorithme : il affiche un message à l'écran.", @"My first algorithm: it displays a message on the screen."),
                (@"Un algorithme commence par son nom, puis la liste des variables, puis les instructions entre Debut et Fin.", @"An algorithm starts with its name, then the list of variables, then the instructions between Begin and End."),
                (@"Section Variables : on y déclare chaque variable avec son type.", @"Variables section: each variable is declared here with its type."),
                (@"une « chaine » contient du texte", @"a ""string"" holds text"),
                (@"La flèche <- range une valeur dans une variable (on dit « affecter »).", @"The arrow <- stores a value in a variable (this is called ""assignment"")."),
                (@"Bonjour, le monde !", @"Hello, world!"),
                (@"Ecrire affiche ce qu'on lui donne, puis passe à la ligne.", @"Print displays what it is given, then goes to a new line."),
                (@"On peut aussi écrire un texte directement.", @"You can also print a text directly."),
            }
        };

        private static readonly Exemple _eleve_02 = new Exemple
        {
            TitreFr = @"eleve_02 — Calcul d'une moyenne",
            TitreEn = @"eleve_02 — Computing an average",
            Code = @"// Lit trois notes au clavier et affiche leur moyenne.
Algorithme MoyenneTroisNotes

Variables
    // Plusieurs variables du même type peuvent être déclarées sur une ligne, séparées par des virgules.
    // « reel » = nombre à virgule (ex. 12.5).
    note1, note2, note3, moyenne : reel

Debut
    // Lire attend que l'utilisateur tape une valeur dans la console, puis la range dans la variable.
    Ecrire(""Entrez la note 1 :"")
    Lire(note1)
    Ecrire(""Entrez la note 2 :"")
    Lire(note2)
    Ecrire(""Entrez la note 3 :"")
    Lire(note3)

    // Les parenthèses forcent l'addition avant la division (comme en mathématiques).
    moyenne <- (note1 + note2 + note3) / 3

    // Ecrire peut afficher plusieurs éléments séparés par des virgules : textes et valeurs.
    Ecrire(""Moyenne : "", moyenne)
    // Arrondi(x, 2) garde 2 chiffres après la virgule.
    Ecrire(""Moyenne arrondie : "", Arrondi(moyenne, 2))
Fin",
            Textes = new[]
            {
                (@"Lit trois notes au clavier et affiche leur moyenne.", @"Reads three marks from the keyboard and displays their average."),
                (@"Plusieurs variables du même type peuvent être déclarées sur une ligne, séparées par des virgules.", @"Several variables of the same type can be declared on one line, separated by commas."),
                (@"« reel » = nombre à virgule (ex. 12.5).", @"""real"" = decimal number (e.g. 12.5)."),
                (@"Lire attend que l'utilisateur tape une valeur dans la console, puis la range dans la variable.", @"Read waits for the user to type a value in the console, then stores it in the variable."),
                (@"Entrez la note 1 :", @"Enter mark 1:"),
                (@"Entrez la note 2 :", @"Enter mark 2:"),
                (@"Entrez la note 3 :", @"Enter mark 3:"),
                (@"Les parenthèses forcent l'addition avant la division (comme en mathématiques).", @"Parentheses force the addition before the division (as in mathematics)."),
                (@"Ecrire peut afficher plusieurs éléments séparés par des virgules : textes et valeurs.", @"Print can display several items separated by commas: texts and values."),
                (@"Moyenne :", @"Average:"),
                (@"Arrondi(x, 2) garde 2 chiffres après la virgule.", @"Round(x, 2) keeps 2 digits after the decimal point."),
                (@"Moyenne arrondie :", @"Rounded average:"),
            }
        };

        private static readonly Exemple _eleve_03 = new Exemple
        {
            TitreFr = @"eleve_03 — Maximum de deux nombres",
            TitreEn = @"eleve_03 — Largest of two numbers",
            Code = @"// Compare deux nombres avec une condition Si … Alors … Sinon … FinSi.
Algorithme MaxDeuxNombres

Variables
    a, b : entier             // « entier » = nombre sans virgule (ex. -3, 0, 42)

Debut
    Ecrire(""Entrez a :"")
    Lire(a)
    Ecrire(""Entrez b :"")
    Lire(b)

    // Si la condition est vraie, on exécute le premier bloc ; sinon, le bloc après Sinon.
    Si a > b Alors
        Ecrire(""Le maximum est a = "", a)
    SinonSi a < b Alors
        // SinonSi permet de tester une deuxième condition.
        Ecrire(""Le maximum est b = "", b)
    Sinon
        Ecrire(""Les deux nombres sont égaux."")
    FinSi
    // La fonction intégrée Maximum donne le même résultat en une ligne.
    Ecrire(""Avec la fonction Maximum : "", Maximum(a, b))
Fin",
            Textes = new[]
            {
                (@"Compare deux nombres avec une condition Si … Alors … Sinon … FinSi.", @"Compares two numbers with an If … Then … Else … EndIf condition."),
                (@"« entier » = nombre sans virgule (ex. -3, 0, 42)", @"""integer"" = whole number (e.g. -3, 0, 42)"),
                (@"Entrez a :", @"Enter a:"),
                (@"Entrez b :", @"Enter b:"),
                (@"Si la condition est vraie, on exécute le premier bloc ; sinon, le bloc après Sinon.", @"If the condition is true, the first block runs; otherwise, the block after Else."),
                (@"Le maximum est a =", @"The largest is a ="),
                (@"SinonSi permet de tester une deuxième condition.", @"ElseIf tests a second condition."),
                (@"Le maximum est b =", @"The largest is b ="),
                (@"Les deux nombres sont égaux.", @"Both numbers are equal."),
                (@"La fonction intégrée Maximum donne le même résultat en une ligne.", @"The built-in function Maximum gives the same result in one line."),
                (@"Avec la fonction Maximum :", @"With the Maximum function:"),
            }
        };

        private static readonly Exemple _eleve_04 = new Exemple
        {
            TitreFr = @"eleve_04 — Table de multiplication (Pour)",
            TitreEn = @"eleve_04 — Multiplication table (For)",
            Code = @"// Affiche la table de multiplication d'un nombre avec une boucle Pour.
Algorithme TableMultiplication

Variables
    n : entier                // le nombre choisi
    i : entier                // le compteur de la boucle

Debut
    Ecrire(""Entrez un entier n :"")
    Lire(n)

    // Boucle Pour : i prend les valeurs 1, 2, 3 … 10, et le bloc est exécuté une fois pour chaque valeur.
    // On l'utilise quand on connaît à l'avance le nombre de tours.
    Pour i allant de 1 à 10 Faire
        Ecrire(n, "" x "", i, "" = "", n * i)
    FinPour

    // Avec « pas », on choisit de combien le compteur avance : ici de 2 en 2, à rebours.
    Ecrire(""Nombres pairs de 10 à 0 :"")
    Pour i allant de 10 à 0 pas -2 Faire
        Ecrire(i)
    FinPour
Fin",
            Textes = new[]
            {
                (@"Affiche la table de multiplication d'un nombre avec une boucle Pour.", @"Displays the multiplication table of a number with a For loop."),
                (@"le nombre choisi", @"the chosen number"),
                (@"le compteur de la boucle", @"the loop counter"),
                (@"Entrez un entier n :", @"Enter an integer n:"),
                (@"Boucle Pour : i prend les valeurs 1, 2, 3 … 10, et le bloc est exécuté une fois pour chaque valeur.", @"For loop: i takes the values 1, 2, 3 … 10, and the block runs once for each value."),
                (@"On l'utilise quand on connaît à l'avance le nombre de tours.", @"Use it when you know the number of rounds in advance."),
                (@"Avec « pas », on choisit de combien le compteur avance : ici de 2 en 2, à rebours.", @"With ""step"" you choose how much the counter moves: here by 2, counting down."),
                (@"Nombres pairs de 10 à 0 :", @"Even numbers from 10 to 0:"),
            }
        };

        private static readonly Exemple _eleve_05 = new Exemple
        {
            TitreFr = @"eleve_05 — Somme avec TantQue",
            TitreEn = @"eleve_05 — Sum with While",
            Code = @"// Calcule 1 + 2 + … + n avec une boucle TantQue.
Algorithme SommeEntiers

Variables
    i, n, somme : entier

Debut
    Ecrire(""Entrez n :"")
    Lire(n)

    // Avant une boucle, on initialise les variables qu'elle utilise.
    somme <- 0                // l'accumulateur commence à 0
    i <- 1                    // premier nombre à ajouter

    // TantQue répète le bloc tant que la condition est vraie. La condition est testée AVANT chaque tour.
    TantQue i <= n Faire
        somme <- somme + i    // on ajoute i à la somme
        i <- i + 1            // indispensable : sinon la boucle ne s'arrêterait jamais !
    FinTantQue

    Ecrire(""Somme de 1 à "", n, "" = "", somme)
Fin",
            Textes = new[]
            {
                (@"Calcule 1 + 2 + … + n avec une boucle TantQue.", @"Computes 1 + 2 + … + n with a While loop."),
                (@"Entrez n :", @"Enter n:"),
                (@"Avant une boucle, on initialise les variables qu'elle utilise.", @"Before a loop, initialise the variables it uses."),
                (@"l'accumulateur commence à 0", @"the accumulator starts at 0"),
                (@"premier nombre à ajouter", @"first number to add"),
                (@"TantQue répète le bloc tant que la condition est vraie. La condition est testée AVANT chaque tour.", @"While repeats the block as long as the condition is true. The condition is checked BEFORE each round."),
                (@"on ajoute i à la somme", @"add i to the sum"),
                (@"indispensable : sinon la boucle ne s'arrêterait jamais !", @"essential: otherwise the loop would never stop!"),
                (@"Somme de 1 à", @"Sum from 1 to"),
            }
        };

        private static readonly Exemple _eleve_06 = new Exemple
        {
            TitreFr = @"eleve_06 — Factorielle (fonction récursive)",
            TitreEn = @"eleve_06 — Factorial (recursive function)",
            Code = @"// Une fonction calcule une valeur et la renvoie avec Retourne. Celle-ci s'appelle elle-même : c'est la récursivité.
Algorithme FactorielleRecursive

Variables
    n : entier

// En-tête : nom, paramètres entre parenthèses (avec leur type), puis le type du résultat.
Fonction Factorielle(x : entier) : entier
Debut
    // Cas de base : il arrête les appels (sans lui, la récursivité serait infinie).
    Si x <= 1 Alors
        Retourne 1
    FinSi
    // Cas général : x! = x × (x - 1)!
    Retourne x * Factorielle(x - 1)
FinFonction

Debut
    Ecrire(""Entrez n (entre 0 et 12) :"")
    Lire(n)
    // On utilise le résultat de la fonction comme une valeur ordinaire.
    Ecrire(n, ""! = "", Factorielle(n))
Fin",
            Textes = new[]
            {
                (@"Une fonction calcule une valeur et la renvoie avec Retourne. Celle-ci s'appelle elle-même : c'est la récursivité.", @"A function computes a value and returns it with Return. This one calls itself: that is recursion."),
                (@"En-tête : nom, paramètres entre parenthèses (avec leur type), puis le type du résultat.", @"Header: name, parameters in parentheses (with their type), then the type of the result."),
                (@"Cas de base : il arrête les appels (sans lui, la récursivité serait infinie).", @"Base case: it stops the calls (without it, the recursion would never end)."),
                (@"Cas général : x! = x × (x - 1)!", @"General case: x! = x × (x - 1)!"),
                (@"Entrez n (entre 0 et 12) :", @"Enter n (between 0 and 12):"),
                (@"On utilise le résultat de la fonction comme une valeur ordinaire.", @"The result of the function is used like any other value."),
            }
        };

        private static readonly Exemple _eleve_07 = new Exemple
        {
            TitreFr = @"eleve_07 — Tri à bulles (tableau)",
            TitreEn = @"eleve_07 — Bubble sort (array)",
            Code = @"// Lit 5 nombres dans un tableau, les trie du plus petit au plus grand, puis les affiche.
Algorithme TriBulles

Constantes
    N = 5                     // une constante ne change jamais : ici la taille du tableau

Variables
    // Un tableau regroupe N cases du même type. Les cases sont numérotées de 0 à N - 1.
    t : tableau[N] de entier
    i, j, temp : entier

Debut
    Ecrire(""Entrez "", N, "" entiers :"")
    Pour i allant de 0 à N - 1 Faire
        Lire(t[i])            // t[i] est la case numéro i
    FinPour

    // À chaque passage, les grands nombres « remontent » vers la fin comme des bulles.
    Pour i allant de 0 à N - 2 Faire
        Pour j allant de 0 à N - i - 2 Faire
            Si t[j] > t[j + 1] Alors
                // Échange de deux cases avec une variable temporaire.
                temp <- t[j]
                t[j] <- t[j + 1]
                t[j + 1] <- temp
            FinSi
        FinPour
    FinPour

    Ecrire(""Tableau trié :"")
    // Pour Chaque parcourt toutes les cases, sans compteur à gérer.
    Pour Chaque temp Dans t Faire
        Ecrire(temp)
    FinPour
Fin",
            Textes = new[]
            {
                (@"Lit 5 nombres dans un tableau, les trie du plus petit au plus grand, puis les affiche.", @"Reads 5 numbers into an array, sorts them from smallest to largest, then displays them."),
                (@"une constante ne change jamais : ici la taille du tableau", @"a constant never changes: here the size of the array"),
                (@"Un tableau regroupe N cases du même type. Les cases sont numérotées de 0 à N - 1.", @"An array groups N cells of the same type. The cells are numbered from 0 to N - 1."),
                (@"Entrez", @"Enter"),
                (@"entiers :", @"integers:"),
                (@"t[i] est la case numéro i", @"t[i] is cell number i"),
                (@"À chaque passage, les grands nombres « remontent » vers la fin comme des bulles.", @"On each pass, large numbers ""bubble up"" towards the end."),
                (@"Échange de deux cases avec une variable temporaire.", @"Swap two cells using a temporary variable."),
                (@"Tableau trié :", @"Sorted array:"),
                (@"Pour Chaque parcourt toutes les cases, sans compteur à gérer.", @"For Each goes through every cell, with no counter to manage."),
            }
        };

        private static readonly Exemple _eleve_08 = new Exemple
        {
            TitreFr = @"eleve_08 — Saisie contrôlée (Répéter … Jusqu'à)",
            TitreEn = @"eleve_08 — Checked input (Repeat … Until)",
            Code = @"// Redemande une note tant qu'elle n'est pas comprise entre 0 et 20.
Algorithme SaisieControlee

Variables
    note : reel
    essais : entier

Debut
    essais <- 0
    // Répéter … Jusqu'à exécute le bloc AU MOINS UNE FOIS, puis s'arrête quand la condition devient vraie.
    // C'est la boucle idéale pour vérifier une saisie.
    Repeter
        Ecrire(""Entrez une note entre 0 et 20 :"")
        Lire(note)
        essais <- essais + 1
        Si note < 0 OU note > 20 Alors
            Ecrire(""Note invalide, recommencez."")
        FinSi
    Jusqu'à note >= 0 ET note <= 20

    // OU : au moins une condition vraie ; ET : les deux conditions vraies.
    Ecrire(""Note acceptée : "", note, "" (après "", essais, "" essai(s))"")
Fin",
            Textes = new[]
            {
                (@"Redemande une note tant qu'elle n'est pas comprise entre 0 et 20.", @"Asks for a mark again until it is between 0 and 20."),
                (@"Répéter … Jusqu'à exécute le bloc AU MOINS UNE FOIS, puis s'arrête quand la condition devient vraie.", @"Repeat … Until runs the block AT LEAST ONCE, then stops when the condition becomes true."),
                (@"C'est la boucle idéale pour vérifier une saisie.", @"It is the ideal loop to check an input."),
                (@"Entrez une note entre 0 et 20 :", @"Enter a mark between 0 and 20:"),
                (@"Note invalide, recommencez.", @"Invalid mark, try again."),
                (@"OU : au moins une condition vraie ; ET : les deux conditions vraies.", @"OR: at least one condition is true; AND: both conditions are true."),
                (@"Note acceptée :", @"Mark accepted:"),
                (@"après", @"after"),
                (@"essai(s))", @"attempt(s))"),
            }
        };

        private static readonly Exemple _eleve_09 = new Exemple
        {
            TitreFr = @"eleve_09 — Triangle d'étoiles (Répéter … Fois)",
            TitreEn = @"eleve_09 — Triangle of stars (Repeat … Times)",
            Code = @"// Dessine un triangle d'étoiles avec la boucle la plus simple : Répéter n Fois.
Algorithme TriangleEtoiles

Variables
    hauteur, largeur : entier
    ligne : chaine

Debut
    Ecrire(""Hauteur du triangle :"")
    Lire(hauteur)

    largeur <- 0
    // Répéter n Fois exécute le bloc exactement n fois : pas besoin de compteur.
    Repeter hauteur Fois
        largeur <- largeur + 1
        ligne <- """"                   // on repart d'une ligne vide
        // Une boucle peut en contenir une autre (boucles imbriquées).
        Repeter largeur Fois
            ligne <- ligne + ""*""      // + colle deux textes l'un après l'autre
        FinRepeter
        Ecrire(ligne)
    FinRepeter
Fin",
            Textes = new[]
            {
                (@"Dessine un triangle d'étoiles avec la boucle la plus simple : Répéter n Fois.", @"Draws a triangle of stars with the simplest loop: Repeat n Times."),
                (@"Hauteur du triangle :", @"Height of the triangle:"),
                (@"Répéter n Fois exécute le bloc exactement n fois : pas besoin de compteur.", @"Repeat n Times runs the block exactly n times: no counter needed."),
                (@"on repart d'une ligne vide", @"start again from an empty line"),
                (@"Une boucle peut en contenir une autre (boucles imbriquées).", @"A loop can contain another one (nested loops)."),
                (@"+ colle deux textes l'un après l'autre", @"+ joins two texts one after the other"),
            }
        };

        private static readonly Exemple _eleve_10 = new Exemple
        {
            TitreFr = @"eleve_10 — Notes d'une classe (Pour Chaque)",
            TitreEn = @"eleve_10 — Class marks (For Each)",
            Code = @"// Calcule la moyenne, la meilleure et la plus basse note d'une classe.
Algorithme NotesClasse

Variables
    nb : entier                       // nombre d'élèves, lu au clavier
    // La taille d'un tableau peut dépendre d'une variable : il est créé quand on l'utilise pour la première fois.
    notes : tableau[nb] de reel
    i : entier
    note, somme, meilleure, pire : reel

Debut
    Ecrire(""Nombre d'élèves :"")
    Lire(nb)
    Pour i allant de 0 à nb - 1 Faire
        Ecrire(""Note de l'élève "", i + 1, "" :"")
        Lire(notes[i])
    FinPour

    somme <- 0
    meilleure <- notes[0]
    pire <- notes[0]
    // Pour Chaque : « note » prend tour à tour la valeur de chaque case du tableau.
    Pour Chaque note Dans notes Faire
        somme <- somme + note
        meilleure <- Maximum(meilleure, note)
        pire <- Minimum(pire, note)
    FinPour

    // Longueur(tableau) donne le nombre de cases.
    Ecrire(""Moyenne : "", Arrondi(somme / Longueur(notes), 2))
    Ecrire(""Meilleure note : "", meilleure, "" ; plus basse : "", pire)
Fin",
            Textes = new[]
            {
                (@"Calcule la moyenne, la meilleure et la plus basse note d'une classe.", @"Computes the average, the best and the lowest mark of a class."),
                (@"nombre d'élèves, lu au clavier", @"number of students, read from the keyboard"),
                (@"La taille d'un tableau peut dépendre d'une variable : il est créé quand on l'utilise pour la première fois.", @"The size of an array can depend on a variable: it is created the first time it is used."),
                (@"Nombre d'élèves :", @"Number of students:"),
                (@"Note de l'élève", @"Mark of student"),
                (@"Pour Chaque : « note » prend tour à tour la valeur de chaque case du tableau.", @"For Each: ""note"" takes in turn the value of each cell of the array."),
                (@"Longueur(tableau) donne le nombre de cases.", @"Length(array) gives the number of cells."),
                (@"Moyenne :", @"Average:"),
                (@"Meilleure note :", @"Best mark:"),
                (@"plus basse :", @"lowest:"),
            }
        };

        private static readonly Exemple _eleve_11 = new Exemple
        {
            TitreFr = @"eleve_11 — Nombres premiers (Sortir et Continuer)",
            TitreEn = @"eleve_11 — Prime numbers (Break and Continue)",
            Code = @"// Affiche les nombres premiers jusqu'à une limite, en utilisant Sortir et Continuer.
Algorithme NombresPremiers

Variables
    limite, n, d : entier
    premier : booleen                 // « booleen » vaut Vrai ou Faux

Debut
    Ecrire(""Afficher les nombres premiers jusqu'à :"")
    Lire(limite)

    Pour n allant de 2 à limite Faire
        // Continuer passe directement au tour suivant : les nombres pairs (sauf 2) ne sont pas premiers.
        Si n > 2 ET EstPair(n) Alors
            Continuer
        FinSi
        premier <- Vrai
        Pour d allant de 3 à n - 1 pas 2 Faire
            Si d * d > n Alors
                Sortir                // plus besoin de chercher plus loin
            FinSi
            Si n mod d = 0 Alors      // mod donne le reste de la division
                premier <- Faux
                // Sortir quitte immédiatement la boucle la plus proche (ici la boucle sur d).
                Sortir
            FinSi
        FinPour
        Si premier Alors
            Ecrire(n)
        FinSi
    FinPour
Fin",
            Textes = new[]
            {
                (@"Affiche les nombres premiers jusqu'à une limite, en utilisant Sortir et Continuer.", @"Displays the prime numbers up to a limit, using Break and Continue."),
                (@"« booleen » vaut Vrai ou Faux", @"""boolean"" is True or False"),
                (@"Afficher les nombres premiers jusqu'à :", @"Display the prime numbers up to:"),
                (@"Continuer passe directement au tour suivant : les nombres pairs (sauf 2) ne sont pas premiers.", @"Continue jumps straight to the next round: even numbers (except 2) are not prime."),
                (@"plus besoin de chercher plus loin", @"no need to look any further"),
                (@"mod donne le reste de la division", @"mod gives the remainder of the division"),
                (@"Sortir quitte immédiatement la boucle la plus proche (ici la boucle sur d).", @"Break leaves the innermost loop immediately (here the loop on d)."),
            }
        };

        private static readonly Exemple _eleve_12 = new Exemple
        {
            TitreFr = @"eleve_12 — Échanger deux nombres (procédure)",
            TitreEn = @"eleve_12 — Swapping two numbers (procedure)",
            Code = @"// Une procédure regroupe des instructions sous un nom. Elle ne renvoie pas de valeur.
Algorithme EchangeProcedure

Variables
    x, y : entier

// Paramètres E/S (entrée/sortie) : passage PAR RÉFÉRENCE, la procédure modifie les variables de l'appelant.
// Sans E/S, un paramètre est passé PAR VALEUR : la procédure travaille sur une copie.
Procedure Echanger(E/S a : entier, E/S b : entier)
Variables
    temp : entier                     // variable locale : elle n'existe que dans la procédure
Debut
    temp <- a
    a <- b
    b <- temp
FinProcedure

// Passage par valeur : « n » est une copie, la variable de l'appelant ne change pas.
Procedure EssayerDeDoubler(E n : entier)
Debut
    n <- n * 2
    Ecrire(""  dans la procédure : n = "", n)
FinProcedure

// Procédure sans paramètre : on l'appelle simplement par son nom.
Procedure Separateur()
Debut
    Ecrire(""--------------------"")
FinProcedure

Debut
    x <- 3
    y <- 8
    Ecrire(""Avant : x = "", x, "", y = "", y)
    Separateur()
    Echanger(x, y)                    // appel de la procédure
    Ecrire(""Après : x = "", x, "", y = "", y)
    Separateur()
    EssayerDeDoubler(x)               // x est passé par valeur
    Ecrire(""x vaut toujours "", x)
Fin",
            Textes = new[]
            {
                (@"Une procédure regroupe des instructions sous un nom. Elle ne renvoie pas de valeur.", @"A procedure groups instructions under a name. It does not return a value."),
                (@"Paramètres E/S (entrée/sortie) : passage PAR RÉFÉRENCE, la procédure modifie les variables de l'appelant.", @"E/S (in/out) parameters: passed BY REFERENCE, the procedure changes the caller's variables."),
                (@"Sans E/S, un paramètre est passé PAR VALEUR : la procédure travaille sur une copie.", @"Without E/S, a parameter is passed BY VALUE: the procedure works on a copy."),
                (@"Passage par valeur : « n » est une copie, la variable de l'appelant ne change pas.", @"Pass by value: 'n' is a copy, the caller's variable does not change."),
                (@"dans la procédure : n =", @"inside the procedure: n ="),
                (@"x est passé par valeur", @"x is passed by value"),
                (@"x vaut toujours", @"x is still"),
                (@"variable locale : elle n'existe que dans la procédure", @"local variable: it only exists inside the procedure"),
                (@"Procédure sans paramètre : on l'appelle simplement par son nom.", @"Procedure without parameters: just call it by its name."),
                (@"Avant :", @"Before:"),
                (@"appel de la procédure", @"calling the procedure"),
                (@"Après :", @"After:"),
            }
        };

        private static readonly Exemple _eleve_13 = new Exemple
        {
            TitreFr = @"eleve_13 — Jeu : deviner un nombre",
            TitreEn = @"eleve_13 — Game: guess the number",
            Code = @"// L'ordinateur choisit un nombre au hasard ; le joueur doit le deviner en 7 essais au plus.
Algorithme DevinerNombre

Variables
    secret, proposition, essais : entier
    gagne : booleen

Debut
    // AleaEntre(a, b) donne un entier au hasard entre a et b (inclus).
    secret <- AleaEntre(1, 100)
    gagne <- Faux
    essais <- 0
    Ecrire(""J'ai choisi un nombre entre 1 et 100. À vous de jouer !"")

    Repeter 7 Fois
        essais <- essais + 1
        Ecrire(""Essai "", essais, "" : "")
        Lire(proposition)
        Si proposition = secret Alors
            gagne <- Vrai
            Sortir                    // trouvé : inutile de continuer
        SinonSi proposition < secret Alors
            Ecrire(""C'est plus."")
        Sinon
            Ecrire(""C'est moins."")
        FinSi
    FinRepeter

    Si gagne Alors
        Ecrire(""Bravo ! Trouvé en "", essais, "" essai(s)."")
    Sinon
        Ecrire(""Perdu ! Le nombre était "", secret)
    FinSi
Fin",
            Textes = new[]
            {
                (@"L'ordinateur choisit un nombre au hasard ; le joueur doit le deviner en 7 essais au plus.", @"The computer picks a random number; the player must guess it in at most 7 attempts."),
                (@"AleaEntre(a, b) donne un entier au hasard entre a et b (inclus).", @"RandomBetween(a, b) gives a random integer between a and b (included)."),
                (@"J'ai choisi un nombre entre 1 et 100. À vous de jouer !", @"I have chosen a number between 1 and 100. Your turn!"),
                (@"Essai", @"Attempt"),
                (@"trouvé : inutile de continuer", @"found: no need to continue"),
                (@"C'est plus.", @"Higher."),
                (@"C'est moins.", @"Lower."),
                (@"Bravo ! Trouvé en", @"Well done! Found in"),
                (@"essai(s).", @"attempt(s)."),
                (@"Perdu ! Le nombre était", @"You lost! The number was"),
            }
        };

        private static readonly Exemple _eleve_14 = new Exemple
        {
            TitreFr = @"eleve_14 — Jouer avec les textes",
            TitreEn = @"eleve_14 — Playing with texts",
            Code = @"// Les fonctions sur les textes : longueur, majuscules, recherche, remplacement, palindrome, code secret.
Algorithme JouerAvecTextes

Variables
    mot, code, lettre : chaine
    i, decalage : entier

Debut
    Ecrire(""Entrez un mot (en minuscules, sans accent) :"")
    Lire(mot)
    mot <- SansEspaces(mot)           // retire les espaces au début et à la fin

    Ecrire(""Longueur : "", Longueur(mot))
    Ecrire(""En majuscules : "", Majuscule(mot))
    Ecrire(""Première lettre : "", mot[0])       // les lettres sont numérotées à partir de 0
    Ecrire(""Trois premières lettres : "", SousChaine(mot, 0, 3))
    Ecrire(""Position de « a » : "", Position(mot, ""a""))       // -1 si absent
    Ecrire(""Contient « e » : "", Contient(mot, ""e""))
    Ecrire(""Les « a » remplacés par « @ » : "", Remplacer(mot, ""a"", ""@""))

    // Un palindrome se lit de la même façon dans les deux sens (radar, kayak…).
    Si Inverser(mot) = mot Alors
        Ecrire(mot, "" est un palindrome."")
    Sinon
        Ecrire(mot, "" à l'envers : "", Inverser(mot))
    FinSi

    // Code de César : chaque lettre est décalée de 3 places dans l'alphabet (a → d, b → e…).
    // CodeCar donne le numéro d'un caractère, Car fait l'inverse.
    decalage <- 3
    code <- """"
    Pour Chaque lettre Dans mot Faire
        i <- CodeCar(lettre) - CodeCar(""a"")               // 0 pour a, 1 pour b…
        code <- code + Car(CodeCar(""a"") + (i + decalage) mod 26)
    FinPour
    Ecrire(""Message codé : "", code)
Fin",
            Textes = new[]
            {
                (@"Les fonctions sur les textes : longueur, majuscules, recherche, remplacement, palindrome, code secret.", @"Text functions: length, upper case, search, replacement, palindrome, secret code."),
                (@"Entrez un mot (en minuscules, sans accent) :", @"Enter a word (lower case, no accents):"),
                (@"retire les espaces au début et à la fin", @"removes spaces at the start and the end"),
                (@"Longueur :", @"Length:"),
                (@"En majuscules :", @"In upper case:"),
                (@"Première lettre :", @"First letter:"),
                (@"les lettres sont numérotées à partir de 0", @"letters are numbered from 0"),
                (@"Trois premières lettres :", @"First three letters:"),
                (@"Position de « a » :", @"Position of 'a':"),
                (@"-1 si absent", @"-1 if not found"),
                (@"Contient « e » :", @"Contains 'e':"),
                (@"Les « a » remplacés par « @ » :", @"The 'a's replaced by '@':"),
                (@"Un palindrome se lit de la même façon dans les deux sens (radar, kayak…).", @"A palindrome reads the same both ways (radar, kayak…)."),
                (@"est un palindrome.", @"is a palindrome."),
                (@"à l'envers :", @"backwards:"),
                (@"Code de César : chaque lettre est décalée de 3 places dans l'alphabet (a → d, b → e…).", @"Caesar cipher: each letter is shifted 3 places in the alphabet (a → d, b → e…)."),
                (@"CodeCar donne le numéro d'un caractère, Car fait l'inverse.", @"Ord gives the number of a character, Chr does the opposite."),
                (@"0 pour a, 1 pour b…", @"0 for a, 1 for b…"),
                (@"Message codé :", @"Coded message:"),
            }
        };

        private static readonly Exemple _eleve_15 = new Exemple
        {
            TitreFr = @"eleve_15 — Dessiner dans un repère",
            TitreEn = @"eleve_15 — Drawing in a graph",
            Code = @"// Dessine une maison et une spirale de points dans l'onglet Graphique (comme le repère d'AlgoBox).
// TracerSegment(x1, y1, x2, y2) relie deux points ; TracerPoint(x, y) dessine un point. La couleur est facultative.
Algorithme DessinRepere

Variables
    i : entier
    angle, r : reel

Debut
    // Les murs de la maison : un carré de côté 4
    TracerSegment(0, 0, 4, 0, ""bleu"")
    TracerSegment(4, 0, 4, 4, ""bleu"")
    TracerSegment(4, 4, 0, 4, ""bleu"")
    TracerSegment(0, 4, 0, 0, ""bleu"")
    // Le toit : deux segments rouges
    TracerSegment(0, 4, 2, 6, ""rouge"")
    TracerSegment(2, 6, 4, 4, ""rouge"")
    // Une spirale de 40 points : le rayon grandit à chaque tour
    Pour i allant de 1 à 40 Faire
        angle <- i * 0.4
        r <- 0.1 * i
        TracerPoint(8 + r * Cos(angle), 3 + r * Sin(angle), ""vert"")
    FinPour
    Ecrire(""Dessin terminé : regardez l'onglet Graphique."")
Fin",
            Textes = new[]
            {
                (@"Dessine une maison et une spirale de points dans l'onglet Graphique (comme le repère d'AlgoBox).", @"Draws a house and a spiral of points in the Graph tab (like the AlgoBox graph)."),
                (@"TracerSegment(x1, y1, x2, y2) relie deux points ; TracerPoint(x, y) dessine un point. La couleur est facultative.", @"DrawSegment(x1, y1, x2, y2) joins two points; DrawPoint(x, y) draws a point. The colour is optional."),
                (@"Les murs de la maison : un carré de côté 4", @"The walls of the house: a square with side 4"),
                (@"Le toit : deux segments rouges", @"The roof: two red segments"),
                (@"Une spirale de 40 points : le rayon grandit à chaque tour", @"A spiral of 40 points: the radius grows on each round"),
                (@"Dessin terminé : regardez l'onglet Graphique.", @"Drawing finished: look at the Graph tab."),
            }
        };

        private static readonly Exemple _prof_01 = new Exemple
        {
            TitreFr = @"prof_01 — Racine carrée par dichotomie",
            TitreEn = @"prof_01 — Square root by bisection",
            Code = @"// Approche √2 en coupant l'intervalle en deux à chaque tour (méthode de dichotomie).
Algorithme Dichotomie

Variables
    a, b, milieu, precision : reel
    tours : entier

Debut
    a <- 0                    // √2 est entre 0…
    b <- 2                    // … et 2
    precision <- 0.0001
    tours <- 0
    // Tant que l'intervalle [a ; b] est trop large, on garde la moitié qui contient la solution.
    TantQue b - a > precision Faire
        milieu <- (a + b) / 2
        Si milieu * milieu < 2 Alors
            a <- milieu       // la solution est dans la moitié droite
        Sinon
            b <- milieu       // la solution est dans la moitié gauche
        FinSi
        tours <- tours + 1
    FinTantQue
    Ecrire(""Racine carrée de 2 ≈ "", Arrondi((a + b) / 2, 4), "" en "", tours, "" tours"")
    Ecrire(""Valeur exacte (fonction Racine) : "", Racine(2))
Fin",
            Textes = new[]
            {
                (@"Approche √2 en coupant l'intervalle en deux à chaque tour (méthode de dichotomie).", @"Approximates √2 by cutting the interval in half on each round (bisection method)."),
                (@"√2 est entre 0…", @"√2 lies between 0…"),
                (@"… et 2", @"… and 2"),
                (@"Tant que l'intervalle [a ; b] est trop large, on garde la moitié qui contient la solution.", @"While the interval [a ; b] is too wide, keep the half that contains the solution."),
                (@"la solution est dans la moitié droite", @"the solution is in the right half"),
                (@"la solution est dans la moitié gauche", @"the solution is in the left half"),
                (@"Racine carrée de 2 ≈", @"Square root of 2 ≈"),
                (@"en", @"in"),
                (@"tours", @"rounds"),
                (@"Valeur exacte (fonction Racine) :", @"Exact value (Sqrt function):"),
            }
        };

        private static readonly Exemple _prof_02 = new Exemple
        {
            TitreFr = @"prof_02 — Suite de Fibonacci",
            TitreEn = @"prof_02 — Fibonacci sequence",
            Code = @"// Chaque terme est la somme des deux précédents : 0, 1, 1, 2, 3, 5, 8…
Algorithme Fibonacci

Variables
    n, a, b, c : entier

Debut
    Ecrire(""Nombre de termes (au moins 2) :"")
    Lire(n)
    a <- 0                    // terme précédent
    b <- 1                    // terme courant
    Ecrire(a)
    Ecrire(b)
    // Les deux premiers termes sont déjà affichés : il en reste n - 2.
    Repeter n - 2 Fois
        c <- a + b
        Ecrire(c)
        a <- b                // on décale : l'ancien b devient a…
        b <- c                // … et le nouveau terme devient b
    FinRepeter
Fin",
            Textes = new[]
            {
                (@"Chaque terme est la somme des deux précédents : 0, 1, 1, 2, 3, 5, 8…", @"Each term is the sum of the two previous ones: 0, 1, 1, 2, 3, 5, 8…"),
                (@"Nombre de termes (au moins 2) :", @"Number of terms (at least 2):"),
                (@"terme précédent", @"previous term"),
                (@"terme courant", @"current term"),
                (@"Les deux premiers termes sont déjà affichés : il en reste n - 2.", @"The first two terms are already displayed: n - 2 remain."),
                (@"on décale : l'ancien b devient a…", @"shift: the old b becomes a…"),
                (@"… et le nouveau terme devient b", @"… and the new term becomes b"),
            }
        };

        private static readonly Exemple _prof_03 = new Exemple
        {
            TitreFr = @"prof_03 — Fiches d'élèves (structure)",
            TitreEn = @"prof_03 — Student records (structure)",
            Code = @"// Une structure regroupe plusieurs informations sur un même objet (ici un élève).
Algorithme FichesEleves

// Définition du type Eleve : chaque élève a un nom, un âge et une moyenne.
Structure Eleve
    nom : chaine
    age : entier
    moyenne : reel
FinStructure

Variables
    classe : tableau[3] de Eleve      // un tableau de structures
    e : Eleve
    i : entier

Debut
    // On accède à un champ avec un point : variable.champ
    classe[0].nom <- ""Awa""
    classe[0].age <- 15
    classe[0].moyenne <- 14.5
    classe[1].nom <- ""Paul""
    classe[1].age <- 16
    classe[1].moyenne <- 11
    classe[2].nom <- ""Inès""
    classe[2].age <- 15
    classe[2].moyenne <- 16.25

    Pour i allant de 0 à Longueur(classe) - 1 Faire
        e <- classe[i]                // copie de la fiche dans e
        Ecrire(e.nom, "" ("", e.age, "" ans) : "", e.moyenne)
    FinPour
Fin",
            Textes = new[]
            {
                (@"Une structure regroupe plusieurs informations sur un même objet (ici un élève).", @"A structure groups several pieces of information about the same object (here a student)."),
                (@"Définition du type Eleve : chaque élève a un nom, un âge et une moyenne.", @"Definition of the Eleve type: each student has a name, an age and an average."),
                (@"un tableau de structures", @"an array of structures"),
                (@"On accède à un champ avec un point : variable.champ", @"A field is accessed with a dot: variable.field"),
                (@"copie de la fiche dans e", @"copies the record into e"),
                (@"ans) :", @"years old):"),
            }
        };

        private static readonly Exemple _prof_04 = new Exemple
        {
            TitreFr = @"prof_04 — Recherche dichotomique dans un tableau",
            TitreEn = @"prof_04 — Binary search in an array",
            Code = @"// Cherche une valeur dans un tableau TRIÉ en divisant la zone de recherche par deux à chaque étape.
Algorithme RechercheDichotomique

Variables
    t : tableau[10] de entier
    i, cherche, debut, fin, milieu, position : entier

// Fonction qui renvoie la position de x dans t, ou -1 s'il n'y est pas.
// Le tableau est passé en paramètre avec sa taille n.
Fonction Rechercher(tab : tableau de entier, n : entier, x : entier) : entier
Variables
    g, d, m : entier
Debut
    g <- 0
    d <- n - 1
    TantQue g <= d Faire
        m <- (g + d) div 2            // div = division entière
        Si tab[m] = x Alors
            Retourne m                // trouvé : Retourne quitte la fonction immédiatement
        SinonSi tab[m] < x Alors
            g <- m + 1                // on cherche à droite
        Sinon
            d <- m - 1                // on cherche à gauche
        FinSi
    FinTantQue
    Retourne -1
FinFonction

Debut
    // Tableau trié : 3, 6, 9 … 30
    Pour i allant de 0 à 9 Faire
        t[i] <- 3 * (i + 1)
    FinPour
    Ecrire(""Valeur cherchée :"")
    Lire(cherche)
    position <- Rechercher(t, Longueur(t), cherche)
    Si position = -1 Alors
        Ecrire(cherche, "" n'est pas dans le tableau."")
    Sinon
        Ecrire(cherche, "" est dans la case "", position)
    FinSi
Fin",
            Textes = new[]
            {
                (@"Cherche une valeur dans un tableau TRIÉ en divisant la zone de recherche par deux à chaque étape.", @"Searches a value in a SORTED array by halving the search area at each step."),
                (@"Fonction qui renvoie la position de x dans t, ou -1 s'il n'y est pas.", @"Function that returns the position of x in t, or -1 if it is not there."),
                (@"Le tableau est passé en paramètre avec sa taille n.", @"The array is passed as a parameter with its size n."),
                (@"div = division entière", @"div = integer division"),
                (@"trouvé : Retourne quitte la fonction immédiatement", @"found: Return leaves the function immediately"),
                (@"on cherche à droite", @"search on the right"),
                (@"on cherche à gauche", @"search on the left"),
                (@"Tableau trié : 3, 6, 9 … 30", @"Sorted array: 3, 6, 9 … 30"),
                (@"Valeur cherchée :", @"Value to find:"),
                (@"n'est pas dans le tableau.", @"is not in the array."),
                (@"est dans la case", @"is in cell"),
            }
        };

        private static readonly Exemple _prof_05 = new Exemple
        {
            TitreFr = @"prof_05 — Fonctions mathématiques",
            TitreEn = @"prof_05 — Mathematical functions",
            Code = @"// Tour d'horizon des fonctions mathématiques intégrées.
Algorithme FonctionsMaths

Variables
    x, rayon : reel
    n : entier

Debut
    x <- 7.6
    Ecrire(""x = "", x)
    Ecrire(""Partie entière (vers le bas) : Ent(x) = "", Ent(x))
    Ecrire(""Arrondi vers le haut : Plafond(x) = "", Plafond(x))
    Ecrire(""Arrondi au plus proche : Arrondi(x) = "", Arrondi(x))
    Ecrire(""Valeur absolue : Absolu(-x) = "", Absolu(-x))
    Ecrire(""Puissance : 2^10 = "", Puissance(2, 10))
    Ecrire(""Racine carrée de 81 : "", Racine(81))

    // Pi() donne le nombre π. Aire d'un disque = π × r².
    rayon <- 3
    Ecrire(""Aire d'un disque de rayon 3 : "", Arrondi(Pi() * rayon ^ 2, 2))

    // EstPair / EstImpair répondent Vrai ou Faux.
    Pour n allant de 1 à 5 Faire
        Si EstPair(n) Alors
            Ecrire(n, "" est pair"")
        Sinon
            Ecrire(n, "" est impair"")
        FinSi
    FinPour

    // Division entière et reste : 17 = 5 × 3 + 2
    Ecrire(""17 div 5 = "", 17 div 5, "" ; 17 mod 5 = "", 17 mod 5)
Fin",
            Textes = new[]
            {
                (@"Tour d'horizon des fonctions mathématiques intégrées.", @"Overview of the built-in mathematical functions."),
                (@"Partie entière (vers le bas) : Ent(x) =", @"Floor: Floor(x) ="),
                (@"Arrondi vers le haut : Plafond(x) =", @"Rounded up: Ceil(x) ="),
                (@"Arrondi au plus proche : Arrondi(x) =", @"Rounded to the nearest: Round(x) ="),
                (@"Valeur absolue : Absolu(-x) =", @"Absolute value: Abs(-x) ="),
                (@"Puissance : 2^10 =", @"Power: 2^10 ="),
                (@"Racine carrée de 81 :", @"Square root of 81:"),
                (@"Pi() donne le nombre π. Aire d'un disque = π × r².", @"Pi() gives the number π. Area of a disc = π × r²."),
                (@"Aire d'un disque de rayon 3 :", @"Area of a disc of radius 3:"),
                (@"EstPair / EstImpair répondent Vrai ou Faux.", @"IsEven / IsOdd answer True or False."),
                (@"est pair", @"is even"),
                (@"est impair", @"is odd"),
                (@"Division entière et reste : 17 = 5 × 3 + 2", @"Integer division and remainder: 17 = 5 × 3 + 2"),
            }
        };

        private static readonly Exemple _prof_06 = new Exemple
        {
            TitreFr = @"prof_06 — Statistiques et probabilités (AlgoBox)",
            TitreEn = @"prof_06 — Statistics and probability (AlgoBox)",
            Code = @"// Les fonctions de statistiques et de probabilités, comme celles d'AlgoBox (ALGOBOX_MOYENNE, ALGOBOX_LOI_BINOMIALE…).
Algorithme StatistiquesProbabilites

Constantes
    N = 10

Variables
    serie : tableau[N] de entier
    i : entier

Debut
    // Une série de 10 valeurs
    Pour i allant de 0 à N - 1 Faire
        serie[i] <- (i * 7) mod 11 + 5
        Ecrire(""serie["", i, ""] = "", serie[i])
    FinPour

    // Statistiques sur tout le tableau (ou sur une partie : Somme(serie, 2, 5))
    Ecrire(""Somme : "", Somme(serie), "" ; moyenne : "", Moyenne(serie))
    Ecrire(""Médiane : "", Mediane(serie), "" ; Q1 = "", Quartile1(serie), "" ; Q3 = "", Quartile3(serie))
    Ecrire(""Écart-type : "", Arrondi(EcartType(serie), 3))
    Ecrire(""Minimum : "", MinTableau(serie), "" (case "", PosMin(serie), "") ; maximum : "", MaxTableau(serie))
    Ecrire(""Somme des cases 2 à 5 : "", Somme(serie, 2, 5))

    // Arithmétique
    Ecrire(""Pgcd(84, 60) = "", Pgcd(84, 60), "" ; Ppcm(4, 6) = "", Ppcm(4, 6), "" ; 7! = "", Factorielle(7))

    // Loi binomiale B(10 ; 0,5) : probabilité d'obtenir exactement 5 piles en 10 lancers
    Ecrire(""Nombre de façons de choisir 5 lancers parmi 10 : "", CoeffBinomial(10, 5))
    Ecrire(""P(X = 5) = "", Arrondi(LoiBinomiale(10, 0.5, 5), 4))

    // Loi normale centrée réduite : P(X < 1,96) ≈ 0,975 et sa réciproque
    Ecrire(""P(X < 1.96) = "", Arrondi(LoiNormaleCR(1.96), 4))
    Ecrire(""x tel que P(X < x) = 0,975 : "", Arrondi(InverseLoiNormaleCR(0.975), 3))
Fin",
            Textes = new[]
            {
                (@"Les fonctions de statistiques et de probabilités, comme celles d'AlgoBox (ALGOBOX_MOYENNE, ALGOBOX_LOI_BINOMIALE…).", @"The statistics and probability functions, like those of AlgoBox (ALGOBOX_MOYENNE, ALGOBOX_LOI_BINOMIALE…)."),
                (@"Une série de 10 valeurs", @"A series of 10 values"),
                (@"Statistiques sur tout le tableau (ou sur une partie : Somme(serie, 2, 5))", @"Statistics on the whole array (or on a part: Sum(serie, 2, 5))"),
                (@"Somme :", @"Sum:"),
                (@"moyenne :", @"mean:"),
                (@"Médiane :", @"Median:"),
                (@"Écart-type :", @"Standard deviation:"),
                (@"Minimum :", @"Minimum:"),
                (@"case", @"cell"),
                (@"maximum :", @"maximum:"),
                (@"Somme des cases 2 à 5 :", @"Sum of cells 2 to 5:"),
                (@"Arithmétique", @"Arithmetic"),
                (@"Pgcd", @"Gcd"),
                (@"Ppcm", @"Lcm"),
                (@"Loi binomiale B(10 ; 0,5) : probabilité d'obtenir exactement 5 piles en 10 lancers", @"Binomial distribution B(10, 0.5): probability of exactly 5 heads in 10 tosses"),
                (@"Nombre de façons de choisir 5 lancers parmi 10 :", @"Ways to choose 5 tosses among 10:"),
                (@"Loi normale centrée réduite : P(X < 1,96) ≈ 0,975 et sa réciproque", @"Standard normal distribution: P(X < 1.96) ≈ 0.975 and its inverse"),
                (@"x tel que P(X < x) = 0,975 :", @"x such that P(X < x) = 0.975:"),
            }
        };

        private static readonly Exemple _demarrage = new Exemple
        {
            TitreFr = @"Démarrage",
            TitreEn = @"Start",
            Code = @"// Bienvenue dans AlgoCraft ! Cet exemple montre une fonction et une procédure.
// Appuyez sur F5 (ou le bouton Exécuter) pour lancer l'algorithme.
Algorithme ExempleFonctionsProcedures

Variables
    a, b, res : entier

Debut
    // Initialisation des variables
    a <- 2
    b <- 3

    // Appel d'une fonction : elle renvoie une valeur, qu'on range dans res.
    res <- Somme(a, b)
    Ecrire(""Somme = "", res)                       // affiche : Somme = 5

    // Appel d'une procédure : elle modifie la variable qu'on lui passe.
    Incrementer(a)
    Ecrire(""a après Incrementer = "", a)   // affiche : a après Incrementer = 3
Fin

// Fonction : reçoit deux entiers et renvoie leur somme avec Retourne.
Fonction Somme(x : entier, y : entier) : entier
Variables
    c : entier                // variable locale à la fonction
Debut
    c <- x + y
    Retourne c
FinFonction

// Procédure : ajoute 1 à son paramètre. « E/S » = passage par référence : la variable de l'appelant est modifiée.
Procedure Incrementer(E/S n : entier)
Debut
    n <- n + 1
FinProcedure",
            Textes = new[]
            {
                (@"Bienvenue dans AlgoCraft ! Cet exemple montre une fonction et une procédure.", @"Welcome to AlgoCraft! This example shows a function and a procedure."),
                (@"Appuyez sur F5 (ou le bouton Exécuter) pour lancer l'algorithme.", @"Press F5 (or the Run button) to start the algorithm."),
                (@"Initialisation des variables", @"Initialising the variables"),
                (@"Appel d'une fonction : elle renvoie une valeur, qu'on range dans res.", @"Calling a function: it returns a value, stored in res."),
                (@"Somme =", @"Sum ="),
                (@"affiche : Somme = 5", @"displays: Sum = 5"),
                (@"Appel d'une procédure : elle modifie la variable qu'on lui passe.", @"Calling a procedure: it changes the variable passed to it."),
                (@"a après Incrementer =", @"a after Incrementer ="),
                (@"affiche : a après Incrementer = 3", @"displays: a after Incrementer = 3"),
                (@"Fonction : reçoit deux entiers et renvoie leur somme avec Retourne.", @"Function: receives two integers and returns their sum with Return."),
                (@"variable locale à la fonction", @"variable local to the function"),
                (@"Procédure : ajoute 1 à son paramètre. « E/S » = passage par référence : la variable de l'appelant est modifiée.", @"Procedure: adds 1 to its parameter. 'E/S' = pass by reference: the caller's variable is changed."),
            }
        };

        private static readonly Exemple[] _exemples =
        {
            _eleve_01, _eleve_02, _eleve_03, _eleve_04, _eleve_05, _eleve_06, _eleve_07, _eleve_08, _eleve_09, _eleve_10, _eleve_11, _eleve_12, _eleve_13, _eleve_14, _eleve_15, _prof_01, _prof_02, _prof_03, _prof_04, _prof_05, _prof_06
        };
    }
}

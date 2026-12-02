using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using AlgoCraft.Core.Lexique;

namespace AlgoCraft.Core.Outils
{
    /// <summary>
    /// Modèles de projet (Fichier › Nouveau projet, version 4.12). Un projet est un dossier qui contient un ou
    /// plusieurs algorithmes déjà commentés, un fichier LISEZ-MOI et le fichier de projet (.agcproj).
    /// Les modèles sont écrits en français ; la partie anglaise des commentaires et des textes est notée
    /// {{français||anglais}} et les mots-clés sont convertis par <see cref="TraducteurMotsCles"/>.
    /// </summary>
    public static class ModelesProjet
    {
        public sealed class Parametres
        {
            public string Nom = "MonProjet";
            public string Auteur = "";
            public string Description = "";
            public bool Anglais;
            /// <summary>Nombre d'exercices (modèle « Série d'exercices »).</summary>
            public int NbExercices = 3;
            public DateTime Date = DateTime.Today;
        }

        public sealed class Modele
        {
            public string Cle { get; init; }
            public string TitreFr { get; init; }
            public string TitreEn { get; init; }
            public string DescriptionFr { get; init; }
            public string DescriptionEn { get; init; }
            /// <summary>Symbole (police Segoe Fluent / MDL2) de la carte du modèle.</summary>
            public string Glyphe { get; init; }
            /// <summary>Le modèle tient compte du nombre d'exercices.</summary>
            public bool AvecNombre { get; init; }
            internal Func<Parametres, List<(string nom, string code)>> Fabrique { get; init; }

            public string Titre(bool en) => en ? TitreEn : TitreFr;
            public string Description(bool en) => en ? DescriptionEn : DescriptionFr;

            /// <summary>Fichiers .agc du projet (nom, contenu), le premier étant le fichier principal.</summary>
            public List<(string nom, string code)> Fichiers(Parametres p) => Fabrique(p);
        }

        private static readonly Regex Marque = new Regex(@"\{\{(.*?)\|\|(.*?)\}\}", RegexOptions.Singleline);

        /// <summary>Choisit la langue des parties notées {{fr||en}} puis convertit les mots-clés si besoin.</summary>
        public static string Langue(string modele, bool anglais)
        {
            string t = Marque.Replace(modele, m => anglais ? m.Groups[2].Value : m.Groups[1].Value);
            t = t.Replace("\r\n", "\n");
            return anglais ? TraducteurMotsCles.VersAnglais(t) : t;
        }

        /// <summary>Nom utilisable comme nom d'algorithme : lettres et chiffres, sans accents ni espaces.</summary>
        public static string Identifiant(string nom)
        {
            var d = (nom ?? "").Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            bool majuscule = true;
            foreach (char c in d)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                if (c < 128 && char.IsLetterOrDigit(c)) { sb.Append(majuscule ? char.ToUpperInvariant(c) : c); majuscule = false; }
                else majuscule = true;
            }
            if (sb.Length == 0) return "MonAlgorithme";
            if (char.IsDigit(sb[0])) sb.Insert(0, "Algo");
            return sb.ToString();
        }

        private static string EnTete(Parametres p, string role)
        {
            var sb = new StringBuilder();
            sb.Append("// ═══════════════════════════════════════════════════════════════\n");
            sb.Append($"// {{{{Projet||Project}}}} : {p.Nom}\n");
            if (!string.IsNullOrWhiteSpace(p.Auteur)) sb.Append($"// {{{{Auteur||Author}}}} : {p.Auteur.Trim()}\n");
            sb.Append($"// {{{{Date||Date}}}} : {p.Date:dd/MM/yyyy}\n");
            if (!string.IsNullOrWhiteSpace(p.Description))
                foreach (var l in p.Description.Replace("\r\n", "\n").Split('\n')) sb.Append($"// {l.TrimEnd()}\n");
            sb.Append($"// {role}\n");
            sb.Append("// ═══════════════════════════════════════════════════════════════\n");
            return sb.ToString();
        }

        private static List<(string, string)> Un(Parametres p, string role, string corps)
        {
            string id = Identifiant(p.Nom);
            string code = EnTete(p, role) + corps.Replace("{ID}", id);
            return new List<(string, string)> { (id + ".agc", Langue(code, p.Anglais)) };
        }

        public static readonly IReadOnlyList<Modele> Tous = new List<Modele>
        {
            new Modele
            {
                Cle = "vide", Glyphe = "",
                TitreFr = "Algorithme vide", TitreEn = "Empty algorithm",
                DescriptionFr = "Le squelette commenté d'un algorithme : nom, variables, Début … Fin. Pour partir de zéro.",
                DescriptionEn = "The commented skeleton of an algorithm: name, variables, Begin … End. To start from scratch.",
                Fabrique = p => Un(p, "{{Algorithme vide : complétez-le.||Empty algorithm: complete it.}}", """
                    Algorithme {ID}

                    // {{Section Variables : une ligne par variable, « nom : type » (entier, reel, chaine, booleen)||Variables section: one line per variable, 'name : type' (integer, real, string, boolean)}}
                    Variables
                        message : chaine

                    Debut
                        // {{Écrivez vos instructions ici, entre Debut et Fin||Write your instructions here, between Begin and End}}
                        message <- "{{Bonjour !||Hello!}}"
                        Ecrire(message)
                    Fin
                    """)
            },
            new Modele
            {
                Cle = "console", Glyphe = "",
                TitreFr = "Saisie → calcul → affichage", TitreEn = "Input → compute → display",
                DescriptionFr = "Le plan classique d'un exercice : lire des données au clavier, calculer, afficher le résultat.",
                DescriptionEn = "The classic plan of an exercise: read data from the keyboard, compute, display the result.",
                Fabrique = p => Un(p, "{{Lit deux nombres, calcule leur somme, leur produit et leur moyenne.||Reads two numbers, computes their sum, product and average.}}", """
                    Algorithme {ID}

                    Variables
                        a, b : reel            // {{les deux nombres saisis||the two numbers entered}}
                        somme, produit : reel  // {{les résultats||the results}}

                    Debut
                        // 1. {{Saisie des données||Data input}}
                        Ecrire("{{Premier nombre :||First number:}}")
                        Lire(a)
                        Ecrire("{{Second nombre :||Second number:}}")
                        Lire(b)

                        // 2. {{Calculs||Calculations}}
                        somme <- a + b
                        produit <- a * b

                        // 3. {{Affichage des résultats||Display the results}}
                        Ecrire("{{Somme :||Sum:}} ", somme)
                        Ecrire("{{Produit :||Product:}} ", produit)
                        Ecrire("{{Moyenne :||Average:}} ", Arrondi(somme / 2, 2))
                    Fin
                    """)
            },
            new Modele
            {
                Cle = "routines", Glyphe = "",
                TitreFr = "Fonctions et procédures", TitreEn = "Functions and procedures",
                DescriptionFr = "Un programme découpé en sous-programmes : une fonction qui calcule, une procédure qui affiche, un passage par référence.",
                DescriptionEn = "A program split into sub-programs: a function that computes, a procedure that displays, a parameter passed by reference.",
                Fabrique = p => Un(p, "{{Exemple de découpage en fonctions et procédures.||Example of splitting into functions and procedures.}}", """
                    Algorithme {ID}

                    Variables
                        n, resultat : entier

                    Debut
                        Ecrire("{{Entrez un entier :||Enter an integer:}}")
                        Lire(n)
                        // {{Appel d'une fonction : son résultat est rangé dans une variable||Function call: its result is stored in a variable}}
                        resultat <- Carre(n)
                        // {{Appel d'une procédure : elle s'écrit seule sur sa ligne||Procedure call: it is written alone on its line}}
                        AfficherCadre("{{Le carré de||The square of}} " + EnChaine(n) + " {{est||is}} " + EnChaine(resultat))
                        // {{Passage par référence : la procédure modifie la variable n||Pass by reference: the procedure changes the variable n}}
                        Doubler(n)
                        Ecrire("{{Après Doubler, n vaut||After Double, n is}} ", n)
                    Fin

                    // {{Fonction : reçoit x et renvoie x × x avec Retourne||Function: receives x and returns x × x with Return}}
                    Fonction Carre(x : entier) : entier
                        Retourne x * x
                    FinFonction

                    // {{Procédure : affiche un texte encadré (elle ne renvoie rien)||Procedure: displays a framed text (it returns nothing)}}
                    Procedure AfficherCadre(texte : chaine)
                        Ecrire("+--------------------------------+")
                        Ecrire("| ", texte)
                        Ecrire("+--------------------------------+")
                    FinProcedure

                    // {{Procédure avec un paramètre « var » : la variable de l'appelant est modifiée||Procedure with a 'var' parameter: the caller's variable is changed}}
                    Procedure Doubler(var x : entier)
                        x <- x * 2
                    FinProcedure
                    """)
            },
            new Modele
            {
                Cle = "tableaux", Glyphe = "",
                TitreFr = "Tableau et statistiques", TitreEn = "Array and statistics",
                DescriptionFr = "Remplit un tableau de notes, le parcourt avec Pour Chaque et calcule moyenne, médiane, minimum et maximum.",
                DescriptionEn = "Fills an array of marks, goes through it with For Each and computes average, median, minimum and maximum.",
                Fabrique = p => Un(p, "{{Statistiques sur un tableau de notes.||Statistics on an array of marks.}}", """
                    Algorithme {ID}

                    Constantes
                        N = 8   // {{nombre de notes||number of marks}}

                    Variables
                        notes : tableau[N] de entier   // {{cases numérotées de 0 à N - 1||cells numbered from 0 to N - 1}}
                        i : entier
                        note : entier

                    Debut
                        // {{Remplissage du tableau (notes tirées au hasard entre 0 et 20)||Filling the array (marks drawn at random between 0 and 20)}}
                        Pour i allant de 0 à N - 1 Faire
                            notes[i] <- AleaEntre(0, 20)
                        FinPour

                        // {{Affichage du tableau : Pour Chaque donne chaque case tour à tour||Display the array: For Each gives each cell in turn}}
                        Ecrire("{{Notes :||Marks:}}")
                        Pour Chaque note Dans notes Faire
                            Ecrire("  ", note)
                        FinPour

                        // {{Statistiques avec les fonctions intégrées||Statistics with the built-in functions}}
                        Ecrire("{{Moyenne :||Average:}} ", Arrondi(Moyenne(notes), 2))
                        Ecrire("{{Médiane :||Median:}} ", Mediane(notes))
                        Ecrire("{{Plus petite note :||Lowest mark:}} ", MinTableau(notes), " ({{case||cell}} ", PosMin(notes), ")")
                        Ecrire("{{Plus grande note :||Highest mark:}} ", MaxTableau(notes), " ({{case||cell}} ", PosMax(notes), ")")
                    Fin
                    """)
            },
            new Modele
            {
                Cle = "menu", Glyphe = "",
                TitreFr = "Menu interactif", TitreEn = "Interactive menu",
                DescriptionFr = "Un menu qui se répète jusqu'à ce que l'utilisateur choisisse « Quitter » : Répéter … Jusqu'à et Si … SinonSi.",
                DescriptionEn = "A menu repeated until the user chooses 'Quit': Repeat … Until and If … ElseIf.",
                Fabrique = p => Un(p, "{{Menu qui se répète jusqu'au choix 0.||Menu repeated until choice 0.}}", """
                    Algorithme {ID}

                    Variables
                        choix : entier
                        x : reel

                    Debut
                        // {{La boucle Répéter affiche le menu au moins une fois||The Repeat loop displays the menu at least once}}
                        Repeter
                            Ecrire("")
                            Ecrire("=== {{MENU||MENU}} ===")
                            Ecrire("1. {{Calculer un carré||Compute a square}}")
                            Ecrire("2. {{Calculer une racine carrée||Compute a square root}}")
                            Ecrire("0. {{Quitter||Quit}}")
                            Ecrire("{{Votre choix :||Your choice:}}")
                            Lire(choix)
                            // {{Chaque choix a son bloc ; Sinon traite les choix inconnus||Each choice has its block; Else handles unknown choices}}
                            Si choix = 1 Alors
                                Ecrire("{{Nombre :||Number:}}")
                                Lire(x)
                                Ecrire("{{Carré :||Square:}} ", x * x)
                            SinonSi choix = 2 Alors
                                Ecrire("{{Nombre positif :||Positive number:}}")
                                Lire(x)
                                Si x >= 0 Alors
                                    Ecrire("{{Racine :||Root:}} ", Arrondi(Racine(x), 4))
                                Sinon
                                    Ecrire("{{Impossible : le nombre est négatif.||Impossible: the number is negative.}}")
                                FinSi
                            SinonSi choix <> 0 Alors
                                Ecrire("{{Choix inconnu.||Unknown choice.}}")
                            FinSi
                        Jusqu'à choix = 0
                        Ecrire("{{Au revoir !||Goodbye!}}")
                    Fin
                    """)
            },
            new Modele
            {
                Cle = "jeu", Glyphe = "",
                TitreFr = "Jeu : deviner un nombre", TitreEn = "Game: guess a number",
                DescriptionFr = "L'ordinateur choisit un nombre au hasard ; le joueur le devine avec les indices « plus grand / plus petit ».",
                DescriptionEn = "The computer picks a random number; the player guesses it with 'higher / lower' hints.",
                Fabrique = p => Un(p, "{{Jeu du nombre secret.||Secret number game.}}", """
                    Algorithme {ID}

                    Variables
                        secret, proposition, essais : entier

                    Debut
                        // {{Le nombre secret est tiré au hasard entre 1 et 100||The secret number is drawn at random between 1 and 100}}
                        secret <- AleaEntre(1, 100)
                        essais <- 0
                        proposition <- 0
                        Ecrire("{{J'ai choisi un nombre entre 1 et 100. À vous de le trouver !||I picked a number between 1 and 100. Find it!}}")
                        // {{On recommence tant que le joueur n'a pas trouvé||We start again as long as the player has not found it}}
                        TantQue proposition <> secret Faire
                            Ecrire("{{Votre proposition :||Your guess:}}")
                            Lire(proposition)
                            essais <- essais + 1
                            Si proposition < secret Alors
                                Ecrire("{{C'est plus grand.||Higher.}}")
                            SinonSi proposition > secret Alors
                                Ecrire("{{C'est plus petit.||Lower.}}")
                            FinSi
                        FinTantQue
                        Ecrire("{{Bravo ! Trouvé en||Well done! Found in}} ", essais, " {{essai(s).||attempt(s).}}")
                    Fin
                    """)
            },
            new Modele
            {
                Cle = "graphique", Glyphe = "",
                TitreFr = "Tracer une courbe", TitreEn = "Plot a curve",
                DescriptionFr = "Trace la courbe d'une fonction dans l'onglet Graphique avec TracerSegment (comme le repère d'AlgoBox).",
                DescriptionEn = "Plots the curve of a function in the Graph tab with DrawSegment (like the AlgoBox graph).",
                Fabrique = p => Un(p, "{{Courbe de f(x) = x² - 2 entre -3 et 3.||Curve of f(x) = x² - 2 between -3 and 3.}}", """
                    Algorithme {ID}

                    Variables
                        i : entier
                        x, xPrecedent : reel

                    Debut
                        // {{Les axes : deux segments gris||The axes: two grey segments}}
                        TracerSegment(-3, 0, 3, 0, "gris")
                        TracerSegment(0, -3, 0, 7, "gris")
                        // {{La courbe : 60 petits segments entre deux points voisins||The curve: 60 small segments between two neighbouring points}}
                        Pour i allant de 1 à 60 Faire
                            xPrecedent <- -3 + (i - 1) * 0.1
                            x <- -3 + i * 0.1
                            TracerSegment(xPrecedent, F(xPrecedent), x, F(x), "bleu")
                        FinPour
                        // {{Les points où la courbe coupe l'axe des abscisses||The points where the curve crosses the x-axis}}
                        TracerPoint(Racine(2), 0, "rouge")
                        TracerPoint(-Racine(2), 0, "rouge")
                        Ecrire("{{Courbe tracée : ouvrez l'onglet Graphique.||Curve drawn: open the Graph tab.}}")
                    Fin

                    // {{La fonction à tracer||The function to plot}}
                    Fonction F(x : reel) : reel
                        Retourne x * x - 2
                    FinFonction
                    """)
            },
            new Modele
            {
                Cle = "exercices", Glyphe = "", AvecNombre = true,
                TitreFr = "Série d'exercices (TP)", TitreEn = "Set of exercises (lab)",
                DescriptionFr = "Un fichier par exercice, avec un en-tête pour l'énoncé et un squelette à compléter : idéal pour un TP.",
                DescriptionEn = "One file per exercise, with a header for the statement and a skeleton to complete: ideal for a lab session.",
                Fabrique = p =>
                {
                    var l = new List<(string, string)>();
                    int n = Math.Clamp(p.NbExercices, 1, 20);
                    for (int k = 1; k <= n; k++)
                    {
                        string id = (p.Anglais ? "Exercise" : "Exercice") + k;
                        string code = EnTete(p, $"{{{{Exercice||Exercise}}}} {k}") + """
                            // {{Énoncé :||Statement:}}
                            //   {{(recopiez ici l'énoncé de l'exercice)||(copy the statement of the exercise here)}}
                            Algorithme {ID}

                            Variables
                                // {{Déclarez ici les variables de l'exercice||Declare the variables of the exercise here}}
                                x : entier

                            Debut
                                // {{Votre solution||Your solution}}
                                x <- 0
                                Ecrire("{{Exercice||Exercise}} {K} : x = ", x)
                            Fin
                            """.Replace("{ID}", id).Replace("{K}", k.ToString());
                        l.Add((id + ".agc", Langue(code, p.Anglais)));
                    }
                    return l;
                }
            },
        };

        public static Modele Trouver(string cle) => Tous.FirstOrDefault(m => m.Cle == cle) ?? Tous[0];

        /// <summary>Texte du fichier LISEZ-MOI du projet.</summary>
        public static string LisezMoi(Parametres p, Modele m, IEnumerable<string> fichiers)
        {
            var sb = new StringBuilder();
            string T(string fr, string en) => p.Anglais ? en : fr;
            sb.AppendLine($"# {p.Nom}");
            sb.AppendLine();
            if (!string.IsNullOrWhiteSpace(p.Description)) { sb.AppendLine(p.Description.Trim()); sb.AppendLine(); }
            sb.AppendLine($"- {T("Modèle", "Template")} : {m.Titre(p.Anglais)}");
            if (!string.IsNullOrWhiteSpace(p.Auteur)) sb.AppendLine($"- {T("Auteur", "Author")} : {p.Auteur.Trim()}");
            sb.AppendLine($"- {T("Créé le", "Created on")} {p.Date:dd/MM/yyyy} {T("avec AlgoCraft", "with AlgoCraft")}");
            sb.AppendLine();
            sb.AppendLine($"## {T("Fichiers", "Files")}");
            foreach (var f in fichiers) sb.AppendLine($"- `{f}`");
            sb.AppendLine();
            sb.AppendLine($"## {T("Utilisation", "How to use")}");
            sb.AppendLine(T("Ouvrez le fichier .agcproj avec AlgoCraft (Fichier › Ouvrir un projet), puis F5 pour exécuter l'algorithme ouvert.",
                            "Open the .agcproj file with AlgoCraft (File › Open project), then F5 to run the open algorithm."));
            return sb.ToString();
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using AlgoCraft.Core.Diagnostics;
using AlgoCraft.Core.Syntaxe;

namespace AlgoCraft.Core.Semantique
{
    public enum GenreSymbole { Globale, Locale, Parametre, Constante }

    /// <summary>Variable, paramètre ou constante, avec son emplacement en mémoire pour l'interpréteur.</summary>
    public sealed class Symbole
    {
        public string Nom;
        public TypeAlgo Type;
        public GenreSymbole Genre;
        /// <summary>Emplacement : dans le tableau des globales, ou dans le cadre d'appel de la routine.</summary>
        public int Index;
        /// <summary>Routine propriétaire (null pour une globale ou une constante).</summary>
        public Routine Routine;
        public Position Position;
        public object ValeurConstante;
        public bool Implicite;
        /// <summary>Compteur caché de « Pour Chaque » / « Répéter n Fois » : absent des affichages de variables.</summary>
        public bool Cache;

        public bool EstGlobal => Genre == GenreSymbole.Globale || Genre == GenreSymbole.Constante;
        public override string ToString() => $"{Nom} : {Type}";
    }

    /// <summary>Fonction fournie par le langage (Racine, Maximum, Longueur…).</summary>
    public sealed class FonctionIntegree
    {
        /// <summary>Nom de référence, ex. « Racine ».</summary>
        public string Nom { get; }
        public string[] Alias { get; }
        public int AriteMin { get; }
        public int AriteMax { get; }
        public string Description { get; }
        /// <summary>Type du résultat selon le type des arguments (déjà vérifiés).</summary>
        public Func<TypeAlgo[], TypeAlgo> TypeResultat { get; }
        /// <summary>Type attendu pour chaque argument (null = n'importe quel scalaire).</summary>
        public Func<int, GenreType?> TypeArgument { get; }

        /// <summary>Statistiques : le premier argument est un tableau de nombres (à une dimension),
        /// suivi facultativement des indices de début et de fin (sinon : tout le tableau).</summary>
        public bool SurTableau { get; }
        /// <summary>Procédure intégrée (Pause, TracerPoint…) : s'appelle seule sur une ligne, ne renvoie rien.</summary>
        public bool EstProcedure { get; }
        /// <summary>Catégorie pour la palette et l'aide : Nombres, Hasard, Textes, Conversions, Statistiques, Probabilités, Dessin.</summary>
        public string Categorie { get; }

        /// <summary>Version 5 — fonction de liste / pile / file : le premier argument est une liste ;
        /// <see cref="TypeArgument"/> renvoie Entier pour un indice et Vide pour « un élément de la liste ».</summary>
        public bool SurListe { get; }
        /// <summary>La fonction modifie la liste passée en premier argument (Ajouter, Depiler…).</summary>
        public bool ModifieListe { get; }
        /// <summary>Version 5 — fonction de fichier texte (lecture / écriture dans le dossier de l'algorithme).</summary>
        public bool SurFichier => Categorie == "Fichiers";

        public FonctionIntegree(string nom, string[] alias, int min, int max, string description,
                                Func<TypeAlgo[], TypeAlgo> resultat, Func<int, GenreType?> argument,
                                bool surTableau = false, bool procedure = false, string categorie = null,
                                bool surListe = false, bool modifieListe = false)
        {
            Nom = nom; Alias = alias; AriteMin = min; AriteMax = max; Description = description;
            TypeResultat = resultat; TypeArgument = argument;
            SurTableau = surTableau; EstProcedure = procedure; Categorie = categorie;
            SurListe = surListe; ModifieListe = modifieListe;
        }

        public string Signature => Description;

        /// <summary>Description en anglais (noms anglais des fonctions : Sqrt, Max…), pour l'interface en anglais.</summary>
        public string DescriptionEn => FonctionsIntegrees.DescriptionsAnglaises.TryGetValue(Nom, out var d) ? d : Description;
    }

    public static class FonctionsIntegrees
    {
        private static readonly Func<int, GenreType?> Nombre = _ => GenreType.Reel;     // entier ou réel
        private static readonly Func<int, GenreType?> Texte = _ => GenreType.Chaine;
        private static TypeAlgo PlusLarge(TypeAlgo[] a) => a.All(t => t.Genre == GenreType.Entier) ? TypeAlgo.Entier : TypeAlgo.Reel;
        private static readonly Func<int, GenreType?> Entiers = _ => GenreType.Entier;
        private static TypeAlgo TypeCases(TypeAlgo[] a) => a.Length > 0 && a[0].EstTableau && a[0].Element != null ? a[0].Element : TypeAlgo.Reel;
        private static FonctionIntegree Stat(string nom, string[] alias, string description, Func<TypeAlgo[], TypeAlgo> resultat) =>
            new FonctionIntegree(nom, alias, 1, 3, description, resultat, i => GenreType.Entier, surTableau: true, categorie: "Statistiques");
        private static FonctionIntegree Proc(string nom, string[] alias, int min, int max, string description, Func<int, GenreType?> argument) =>
            new FonctionIntegree(nom, alias, min, max, description, _ => TypeAlgo.Vide, argument, procedure: true, categorie: "Dessin");

        // ── Version 5 : listes, piles, files ──
        private static TypeAlgo ElementListe(TypeAlgo[] a) => a.Length > 0 && a[0].EstTableau && a[0].Element != null ? a[0].Element : TypeAlgo.Erreur;
        private static FonctionIntegree ProcListe(string nom, string[] alias, int n, string description, Func<int, GenreType?> argument) =>
            new FonctionIntegree(nom, alias, n, n, description, _ => TypeAlgo.Vide, argument, procedure: true, categorie: "Listes", surListe: true, modifieListe: true);
        private static FonctionIntegree FonctionListe(string nom, string[] alias, int n, string description, Func<TypeAlgo[], TypeAlgo> resultat, bool modifie) =>
            new FonctionIntegree(nom, alias, n, n, description, resultat, i => GenreType.Vide, categorie: "Listes", surListe: true, modifieListe: modifie);

        public static readonly IReadOnlyList<FonctionIntegree> Toutes = new List<FonctionIntegree>
        {
            new FonctionIntegree("Racine", new[] { "racine", "racinecarree", "sqrt", "rac" }, 1, 1, "Racine(x) : racine carrée de x", _ => TypeAlgo.Reel, Nombre),
            new FonctionIntegree("Absolu", new[] { "absolu", "abs", "valeurabsolue" }, 1, 1, "Absolu(x) : valeur absolue", a => a[0], Nombre),
            new FonctionIntegree("Puissance", new[] { "puissance", "pow", "puiss" }, 2, 2, "Puissance(x, n) : x à la puissance n", _ => TypeAlgo.Reel, Nombre),
            new FonctionIntegree("Maximum", new[] { "maximum", "max" }, 2, 10, "Maximum(a, b, …) : la plus grande valeur", PlusLarge, Nombre),
            new FonctionIntegree("Minimum", new[] { "minimum", "min" }, 2, 10, "Minimum(a, b, …) : la plus petite valeur", PlusLarge, Nombre),
            new FonctionIntegree("Arrondi", new[] { "arrondi", "round", "arrondir", "algobox_arrondir" }, 1, 2, "Arrondi(x) ou Arrondi(x, décimales)",
                a => a.Length == 1 ? TypeAlgo.Entier : TypeAlgo.Reel, i => i == 0 ? GenreType.Reel : GenreType.Entier),
            new FonctionIntegree("Ent", new[] { "ent", "partieentiere", "floor", "plancher", "entier" }, 1, 1, "Ent(x) : partie entière (arrondi vers le bas)", _ => TypeAlgo.Entier, Nombre),
            new FonctionIntegree("Cos", new[] { "cos", "cosinus" }, 1, 1, "Cos(x) : cosinus (x en radians)", _ => TypeAlgo.Reel, Nombre),
            new FonctionIntegree("Sin", new[] { "sin", "sinus" }, 1, 1, "Sin(x) : sinus (x en radians)", _ => TypeAlgo.Reel, Nombre),
            new FonctionIntegree("Tan", new[] { "tan", "tangente" }, 1, 1, "Tan(x) : tangente (x en radians)", _ => TypeAlgo.Reel, Nombre),
            new FonctionIntegree("Logarithme", new[] { "logarithme", "log", "ln" }, 1, 1, "Logarithme(x) : logarithme népérien", _ => TypeAlgo.Reel, Nombre),
            new FonctionIntegree("Log10", new[] { "log10" }, 1, 1, "Log10(x) : logarithme décimal", _ => TypeAlgo.Reel, Nombre),
            new FonctionIntegree("Exponentielle", new[] { "exponentielle", "exp" }, 1, 1, "Exponentielle(x) : e puissance x", _ => TypeAlgo.Reel, Nombre),
            new FonctionIntegree("Modulo", new[] { "modulo" }, 2, 2, "Modulo(a, b) : reste de la division de a par b", PlusLarge, Nombre),
            new FonctionIntegree("Alea", new[] { "alea", "aleatoire", "random", "hasard" }, 0, 1, "Alea() : réel entre 0 et 1 ; Alea(n) : entier de 0 à n-1",
                a => a.Length == 0 ? TypeAlgo.Reel : TypeAlgo.Entier, _ => GenreType.Entier),
            new FonctionIntegree("AleaEntre", new[] { "aleaentre", "randombetween", "aleatoireentre", "algobox_alea_ent", "aleaent" }, 2, 2, "AleaEntre(a, b) : entier entre a et b inclus", _ => TypeAlgo.Entier, _ => GenreType.Entier),
            new FonctionIntegree("Longueur", new[] { "longueur", "length", "len", "taille" }, 1, 1, "Longueur(texte ou tableau) : nombre de caractères, ou de cases du tableau", _ => TypeAlgo.Entier, Texte),
            new FonctionIntegree("Majuscule", new[] { "majuscule", "majuscules", "upper", "enmajuscule" }, 1, 1, "Majuscule(texte)", _ => TypeAlgo.Chaine, Texte),
            new FonctionIntegree("Minuscule", new[] { "minuscule", "minuscules", "lower", "enminuscule" }, 1, 1, "Minuscule(texte)", _ => TypeAlgo.Chaine, Texte),
            new FonctionIntegree("SousChaine", new[] { "souschaine", "substring", "extraire", "sous_chaine" }, 3, 3, "SousChaine(texte, début, longueur) : début compté à partir de 0",
                _ => TypeAlgo.Chaine, i => i == 0 ? GenreType.Chaine : GenreType.Entier),
            new FonctionIntegree("EnEntier", new[] { "enentier", "convertirenentier", "versentier", "toint" }, 1, 1, "EnEntier(texte ou nombre) : conversion en entier", _ => TypeAlgo.Entier, _ => null),
            new FonctionIntegree("EnReel", new[] { "enreel", "convertirenreel", "versreel", "tofloat" }, 1, 1, "EnReel(texte ou nombre) : conversion en réel", _ => TypeAlgo.Reel, _ => null),
            new FonctionIntegree("EnChaine", new[] { "enchaine", "convertirenchaine", "verschaine", "tostring" }, 1, 1, "EnChaine(valeur) : conversion en texte", _ => TypeAlgo.Chaine, _ => null),
            // ── Ajoutées en version 4.1 ──
            new FonctionIntegree("Plafond", new[] { "plafond", "ceil", "ceiling", "arrondisup" }, 1, 1, "Plafond(x) : arrondi vers le haut (Plafond(2.1) = 3)", _ => TypeAlgo.Entier, Nombre),
            new FonctionIntegree("EstPair", new[] { "estpair", "iseven" }, 1, 1, "EstPair(n) : Vrai si l'entier n est pair", _ => TypeAlgo.Booleen, _ => GenreType.Entier),
            new FonctionIntegree("EstImpair", new[] { "estimpair", "isodd" }, 1, 1, "EstImpair(n) : Vrai si l'entier n est impair", _ => TypeAlgo.Booleen, _ => GenreType.Entier),
            new FonctionIntegree("Pi", new[] { "pi" }, 0, 0, "Pi() : le nombre π (3.14159…)", _ => TypeAlgo.Reel, Nombre),
            new FonctionIntegree("Position", new[] { "position", "indexof" }, 2, 2, "Position(texte, motif) : position du motif dans le texte (à partir de 0), ou -1 s'il n'y est pas",
                _ => TypeAlgo.Entier, Texte),
            new FonctionIntegree("Contient", new[] { "contient", "contains" }, 2, 2, "Contient(texte, motif) : Vrai si le motif apparaît dans le texte", _ => TypeAlgo.Booleen, Texte),
            new FonctionIntegree("Remplacer", new[] { "remplacer", "replace" }, 3, 3, "Remplacer(texte, ancien, nouveau) : remplace chaque « ancien » par « nouveau »", _ => TypeAlgo.Chaine, Texte),
            new FonctionIntegree("Inverser", new[] { "inverser", "reverse", "renverser" }, 1, 1, "Inverser(texte) : le texte écrit à l'envers", _ => TypeAlgo.Chaine, Texte),
            new FonctionIntegree("SansEspaces", new[] { "sansespaces", "trim", "supprimerespaces" }, 1, 1, "SansEspaces(texte) : retire les espaces au début et à la fin", _ => TypeAlgo.Chaine, Texte),
            new FonctionIntegree("CodeCar", new[] { "codecar", "ord", "asc", "codeascii" }, 1, 1, "CodeCar(c) : code (ASCII / Unicode) du premier caractère de c", _ => TypeAlgo.Entier, Texte),
            new FonctionIntegree("Car", new[] { "car", "chr", "caractereducode" }, 1, 1, "Car(n) : le caractère dont le code est n (Car(65) = \"A\")", _ => TypeAlgo.Chaine, _ => GenreType.Entier),

            // ── Ajoutées en version 4.12 : trigonométrie réciproque, arithmétique ──
            new FonctionIntegree("Acos", new[] { "acos", "arccos", "arccosinus" }, 1, 1, "Acos(x) : arc cosinus de x (résultat en radians, x entre -1 et 1)", _ => TypeAlgo.Reel, Nombre),
            new FonctionIntegree("Asin", new[] { "asin", "arcsin", "arcsinus" }, 1, 1, "Asin(x) : arc sinus de x (résultat en radians, x entre -1 et 1)", _ => TypeAlgo.Reel, Nombre),
            new FonctionIntegree("Atan", new[] { "atan", "arctan", "arctangente" }, 1, 1, "Atan(x) : arc tangente de x (résultat en radians)", _ => TypeAlgo.Reel, Nombre),
            new FonctionIntegree("Signe", new[] { "signe", "sign", "sgn" }, 1, 1, "Signe(x) : -1 si x est négatif, 0 s'il est nul, 1 s'il est positif", _ => TypeAlgo.Entier, Nombre),
            new FonctionIntegree("Pgcd", new[] { "pgcd", "gcd" }, 2, 2, "Pgcd(a, b) : plus grand commun diviseur de deux entiers", _ => TypeAlgo.Entier, Entiers),
            new FonctionIntegree("Ppcm", new[] { "ppcm", "lcm" }, 2, 2, "Ppcm(a, b) : plus petit commun multiple de deux entiers", _ => TypeAlgo.Entier, Entiers),
            new FonctionIntegree("EstPremier", new[] { "estpremier", "isprime" }, 1, 1, "EstPremier(n) : Vrai si l'entier n est un nombre premier", _ => TypeAlgo.Booleen, Entiers),
            new FonctionIntegree("Factorielle", new[] { "factorielle", "factorial", "fact", "algobox_factorielle" }, 1, 1, "Factorielle(n) : n! = 1 × 2 × … × n (n entre 0 et 170)", _ => TypeAlgo.Reel, Entiers),
            // ── Probabilités (comme AlgoBox) ──
            new FonctionIntegree("CoeffBinomial", new[] { "coeffbinomial", "binomial", "combinaisons", "nbcombinaisons", "algobox_coeff_binomial", "algobox_nb_combinaisons" }, 2, 2,
                "CoeffBinomial(n, k) : nombre de façons de choisir k objets parmi n", _ => TypeAlgo.Reel, Entiers, categorie: "Probabilités"),
            new FonctionIntegree("LoiBinomiale", new[] { "loibinomiale", "binomialpdf", "algobox_loi_binomiale" }, 3, 3,
                "LoiBinomiale(n, p, k) : P(X = k) quand X suit la loi binomiale B(n, p)", _ => TypeAlgo.Reel, i => i == 1 ? GenreType.Reel : GenreType.Entier, categorie: "Probabilités"),
            new FonctionIntegree("LoiNormaleCR", new[] { "loinormalecr", "stdnormalcdf", "algobox_loi_normale_cr" }, 1, 1,
                "LoiNormaleCR(x) : P(X < x) quand X suit la loi normale centrée réduite N(0, 1)", _ => TypeAlgo.Reel, Nombre, categorie: "Probabilités"),
            new FonctionIntegree("LoiNormale", new[] { "loinormale", "normalcdf", "algobox_loi_normale" }, 3, 3,
                "LoiNormale(espérance, écart-type, x) : P(X < x) quand X suit la loi normale N(espérance, écart-type²)", _ => TypeAlgo.Reel, Nombre, categorie: "Probabilités"),
            new FonctionIntegree("InverseLoiNormaleCR", new[] { "inverseloinormalecr", "invstdnormal", "algobox_inverse_loi_normale_cr" }, 1, 1,
                "InverseLoiNormaleCR(p) : le nombre x tel que P(X < x) = p, pour la loi normale centrée réduite (0 < p < 1)", _ => TypeAlgo.Reel, Nombre, categorie: "Probabilités"),
            new FonctionIntegree("InverseLoiNormale", new[] { "inverseloinormale", "invnormal", "algobox_inverse_loi_normale" }, 3, 3,
                "InverseLoiNormale(espérance, écart-type, p) : le nombre x tel que P(X < x) = p", _ => TypeAlgo.Reel, Nombre, categorie: "Probabilités"),
            // ── Statistiques sur un tableau (comme AlgoBox) : tableau, puis indices de début et de fin (facultatifs) ──
            Stat("Somme", new[] { "somme", "sum", "algobox_somme" }, "Somme(t) ou Somme(t, début, fin) : somme des cases du tableau", TypeCases),
            Stat("Moyenne", new[] { "moyenne", "mean", "average", "algobox_moyenne" }, "Moyenne(t) ou Moyenne(t, début, fin) : moyenne des cases", _ => TypeAlgo.Reel),
            Stat("Variance", new[] { "variance", "algobox_variance" }, "Variance(t) ou Variance(t, début, fin) : variance des cases", _ => TypeAlgo.Reel),
            Stat("EcartType", new[] { "ecarttype", "stddev", "algobox_ecart_type" }, "EcartType(t) ou EcartType(t, début, fin) : écart-type des cases", _ => TypeAlgo.Reel),
            Stat("Mediane", new[] { "mediane", "median", "algobox_mediane" }, "Mediane(t) ou Mediane(t, début, fin) : médiane des cases", _ => TypeAlgo.Reel),
            Stat("Quartile1", new[] { "quartile1", "algobox_quartile1" }, "Quartile1(t) ou Quartile1(t, début, fin) : premier quartile (méthode des calculatrices)", _ => TypeAlgo.Reel),
            Stat("Quartile3", new[] { "quartile3", "algobox_quartile3" }, "Quartile3(t) ou Quartile3(t, début, fin) : troisième quartile (méthode des calculatrices)", _ => TypeAlgo.Reel),
            Stat("Quartile1Bis", new[] { "quartile1bis", "algobox_quartile1_bis" }, "Quartile1Bis(t) ou Quartile1Bis(t, début, fin) : premier quartile (définition officielle)", _ => TypeAlgo.Reel),
            Stat("Quartile3Bis", new[] { "quartile3bis", "algobox_quartile3_bis" }, "Quartile3Bis(t) ou Quartile3Bis(t, début, fin) : troisième quartile (définition officielle)", _ => TypeAlgo.Reel),
            Stat("MinTableau", new[] { "mintableau", "arraymin", "algobox_minimum" }, "MinTableau(t) ou MinTableau(t, début, fin) : plus petite case", TypeCases),
            Stat("MaxTableau", new[] { "maxtableau", "arraymax", "algobox_maximum" }, "MaxTableau(t) ou MaxTableau(t, début, fin) : plus grande case", TypeCases),
            Stat("PosMin", new[] { "posmin", "argmin", "algobox_pos_minimum" }, "PosMin(t) ou PosMin(t, début, fin) : indice de la plus petite case", _ => TypeAlgo.Entier),
            Stat("PosMax", new[] { "posmax", "argmax", "algobox_pos_maximum" }, "PosMax(t) ou PosMax(t, début, fin) : indice de la plus grande case", _ => TypeAlgo.Entier),
            // ── Procédures intégrées (comme AlgoBox) ──
            new FonctionIntegree("Pause", new[] { "pause" }, 0, 0, "Pause() : suspend l'exécution jusqu'à ce que l'utilisateur appuie sur Entrée",
                _ => TypeAlgo.Vide, Nombre, procedure: true, categorie: "Instructions"),
            Proc("TracerPoint", new[] { "tracerpoint", "drawpoint", "tracer_point" }, 2, 3,
                "TracerPoint(x, y) ou TracerPoint(x, y, couleur) : dessine un point dans le repère (onglet Graphique)", i => i == 2 ? GenreType.Chaine : GenreType.Reel),
            Proc("TracerSegment", new[] { "tracersegment", "drawsegment", "drawline", "tracer_segment" }, 4, 5,
                "TracerSegment(x1, y1, x2, y2) ou TracerSegment(x1, y1, x2, y2, couleur) : dessine un segment dans le repère", i => i == 4 ? GenreType.Chaine : GenreType.Reel),
            Proc("EffacerDessin", new[] { "effacerdessin", "cleardrawing", "effacer_dessin" }, 0, 0, "EffacerDessin() : efface le repère de l'onglet Graphique", Nombre),

            // ── Version 5 : listes (taille variable), piles (dernier entré, premier sorti), files (premier entré, premier sorti) ──
            ProcListe("Ajouter", new[] { "ajouter", "append", "add" }, 2, "Ajouter(liste, x) : ajoute x à la fin de la liste", i => GenreType.Vide),
            ProcListe("Inserer", new[] { "inserer", "insert" }, 3, "Inserer(liste, i, x) : insère x à la position i (les éléments suivants se décalent)", i => i == 1 ? GenreType.Entier : GenreType.Vide),
            ProcListe("Supprimer", new[] { "supprimer", "removeat" }, 2, "Supprimer(liste, i) : retire l'élément de la position i", i => GenreType.Entier),
            ProcListe("Vider", new[] { "vider", "clear" }, 1, "Vider(liste) : retire tous les éléments", i => GenreType.Vide),
            ProcListe("Empiler", new[] { "empiler", "push" }, 2, "Empiler(pile, x) : pose x au sommet de la pile", i => GenreType.Vide),
            FonctionListe("Depiler", new[] { "depiler", "pop" }, 1, "Depiler(pile) : retire et renvoie l'élément du sommet", ElementListe, modifie: true),
            FonctionListe("Sommet", new[] { "sommet", "peek", "top" }, 1, "Sommet(pile) : élément du sommet, sans le retirer", ElementListe, modifie: false),
            ProcListe("Enfiler", new[] { "enfiler", "enqueue" }, 2, "Enfiler(file, x) : ajoute x à la fin de la file", i => GenreType.Vide),
            FonctionListe("Defiler", new[] { "defiler", "dequeue" }, 1, "Defiler(file) : retire et renvoie le premier élément de la file", ElementListe, modifie: true),
            FonctionListe("Tete", new[] { "tete", "front" }, 1, "Tete(file) : premier élément de la file, sans le retirer", ElementListe, modifie: false),
            FonctionListe("EstVide", new[] { "estvide", "isempty" }, 1, "EstVide(liste) : Vrai si la liste (pile, file) ne contient aucun élément", _ => TypeAlgo.Booleen, modifie: false),
            FonctionListe("IndiceDe", new[] { "indicede", "find" }, 2, "IndiceDe(liste, x) : position de x dans la liste (à partir de 0), ou -1", _ => TypeAlgo.Entier, modifie: false),

            // ── Version 5 : fichiers texte, lus et écrits dans le dossier de l'algorithme (et ses sous-dossiers) ──
            new FonctionIntegree("LireFichier", new[] { "lirefichier", "readfile" }, 1, 1, "LireFichier(\"nom.txt\") : tout le contenu du fichier texte", _ => TypeAlgo.Chaine, Texte, categorie: "Fichiers"),
            new FonctionIntegree("LignesFichier", new[] { "lignesfichier", "readlines" }, 1, 1, "LignesFichier(\"nom.txt\") : liste des lignes du fichier texte", _ => TypeAlgo.Liste(TypeAlgo.Chaine), Texte, categorie: "Fichiers"),
            new FonctionIntegree("EcrireFichier", new[] { "ecrirefichier", "writefile" }, 2, 2, "EcrireFichier(\"nom.txt\", texte) : remplace le contenu du fichier par le texte", _ => TypeAlgo.Vide, Texte, procedure: true, categorie: "Fichiers"),
            new FonctionIntegree("AjouterFichier", new[] { "ajouterfichier", "appendfile" }, 2, 2, "AjouterFichier(\"nom.txt\", texte) : ajoute le texte (et un retour à la ligne) à la fin du fichier", _ => TypeAlgo.Vide, Texte, procedure: true, categorie: "Fichiers"),
            new FonctionIntegree("FichierExiste", new[] { "fichierexiste", "fileexists" }, 1, 1, "FichierExiste(\"nom.txt\") : Vrai si le fichier existe", _ => TypeAlgo.Booleen, Texte, categorie: "Fichiers"),
        };

        /// <summary>Catégorie d'une fonction pour la palette (calculée quand elle n'est pas donnée).</summary>
        public static string CategorieDe(FonctionIntegree f) => f.Categorie ?? f.Nom switch
        {
            "Alea" or "AleaEntre" => "Hasard",
            "Longueur" or "Majuscule" or "Minuscule" or "SousChaine" or "Position" or "Contient" or "Remplacer" or "Inverser" or "SansEspaces" or "CodeCar" or "Car" => "Textes",
            "EnEntier" or "EnReel" or "EnChaine" => "Conversions",
            _ => "Nombres",
        };

        /// <summary>Descriptions anglaises, par nom de référence.</summary>
        internal static readonly Dictionary<string, string> DescriptionsAnglaises = new Dictionary<string, string>
        {
            ["Racine"] = "Sqrt(x) : square root of x",
            ["Absolu"] = "Abs(x) : absolute value",
            ["Puissance"] = "Pow(x, n) : x to the power n",
            ["Maximum"] = "Max(a, b, …) : the largest value",
            ["Minimum"] = "Min(a, b, …) : the smallest value",
            ["Arrondi"] = "Round(x) or Round(x, decimals)",
            ["Ent"] = "Floor(x) : integer part (rounded down)",
            ["Cos"] = "Cos(x) : cosine (x in radians)",
            ["Sin"] = "Sin(x) : sine (x in radians)",
            ["Tan"] = "Tan(x) : tangent (x in radians)",
            ["Logarithme"] = "Log(x) : natural logarithm",
            ["Log10"] = "Log10(x) : base-10 logarithm",
            ["Exponentielle"] = "Exp(x) : e to the power x",
            ["Modulo"] = "Modulo(a, b) : remainder of a divided by b",
            ["Alea"] = "Random() : real between 0 and 1 ; Random(n) : integer from 0 to n-1",
            ["AleaEntre"] = "RandomBetween(a, b) : integer between a and b included",
            ["Longueur"] = "Length(text or array) : number of characters, or of cells in the array",
            ["Majuscule"] = "Upper(text) : text in upper case",
            ["Minuscule"] = "Lower(text) : text in lower case",
            ["SousChaine"] = "Substring(text, start, length) : start counted from 0",
            ["EnEntier"] = "ToInt(text or number) : conversion to integer",
            ["EnReel"] = "ToFloat(text or number) : conversion to real",
            ["EnChaine"] = "ToString(value) : conversion to text",
            ["Plafond"] = "Ceil(x) : rounded up (Ceil(2.1) = 3)",
            ["EstPair"] = "IsEven(n) : True if the integer n is even",
            ["EstImpair"] = "IsOdd(n) : True if the integer n is odd",
            ["Pi"] = "Pi() : the number π (3.14159…)",
            ["Position"] = "IndexOf(text, pattern) : position of the pattern in the text (from 0), or -1 if absent",
            ["Contient"] = "Contains(text, pattern) : True if the pattern appears in the text",
            ["Remplacer"] = "Replace(text, old, new) : replaces each « old » with « new »",
            ["Inverser"] = "Reverse(text) : the text written backwards",
            ["SansEspaces"] = "Trim(text) : removes spaces at the start and the end",
            ["CodeCar"] = "Ord(c) : code (ASCII / Unicode) of the first character of c",
            ["Car"] = "Chr(n) : the character whose code is n (Chr(65) = \"A\")",
            ["Acos"] = "Acos(x) : arc cosine of x (result in radians, x between -1 and 1)",
            ["Asin"] = "Asin(x) : arc sine of x (result in radians, x between -1 and 1)",
            ["Atan"] = "Atan(x) : arc tangent of x (result in radians)",
            ["Signe"] = "Sign(x) : -1 if x is negative, 0 if it is zero, 1 if it is positive",
            ["Pgcd"] = "Gcd(a, b) : greatest common divisor of two integers",
            ["Ppcm"] = "Lcm(a, b) : least common multiple of two integers",
            ["EstPremier"] = "IsPrime(n) : True if the integer n is a prime number",
            ["Factorielle"] = "Factorial(n) : n! = 1 × 2 × … × n (n between 0 and 170)",
            ["CoeffBinomial"] = "Binomial(n, k) : number of ways to choose k objects among n",
            ["LoiBinomiale"] = "BinomialPdf(n, p, k) : P(X = k) when X follows the binomial distribution B(n, p)",
            ["LoiNormaleCR"] = "StdNormalCdf(x) : P(X < x) when X follows the standard normal distribution N(0, 1)",
            ["LoiNormale"] = "NormalCdf(mean, standard deviation, x) : P(X < x) for the normal distribution",
            ["InverseLoiNormaleCR"] = "InvStdNormal(p) : the number x such that P(X < x) = p, standard normal distribution (0 < p < 1)",
            ["InverseLoiNormale"] = "InvNormal(mean, standard deviation, p) : the number x such that P(X < x) = p",
            ["Somme"] = "Sum(t) or Sum(t, start, end) : sum of the cells of the array",
            ["Moyenne"] = "Mean(t) or Mean(t, start, end) : average of the cells",
            ["Variance"] = "Variance(t) or Variance(t, start, end) : variance of the cells",
            ["EcartType"] = "StdDev(t) or StdDev(t, start, end) : standard deviation of the cells",
            ["Mediane"] = "Median(t) or Median(t, start, end) : median of the cells",
            ["Quartile1"] = "Quartile1(t) or Quartile1(t, start, end) : first quartile (calculator method)",
            ["Quartile3"] = "Quartile3(t) or Quartile3(t, start, end) : third quartile (calculator method)",
            ["Quartile1Bis"] = "Quartile1Bis(t) or Quartile1Bis(t, start, end) : first quartile (official definition)",
            ["Quartile3Bis"] = "Quartile3Bis(t) or Quartile3Bis(t, start, end) : third quartile (official definition)",
            ["MinTableau"] = "ArrayMin(t) or ArrayMin(t, start, end) : smallest cell",
            ["MaxTableau"] = "ArrayMax(t) or ArrayMax(t, start, end) : largest cell",
            ["PosMin"] = "ArgMin(t) or ArgMin(t, start, end) : index of the smallest cell",
            ["PosMax"] = "ArgMax(t) or ArgMax(t, start, end) : index of the largest cell",
            ["Pause"] = "Pause() : suspends execution until the user presses Enter",
            ["TracerPoint"] = "DrawPoint(x, y) or DrawPoint(x, y, colour) : draws a point in the graph (Graph tab)",
            ["TracerSegment"] = "DrawSegment(x1, y1, x2, y2) or DrawSegment(x1, y1, x2, y2, colour) : draws a segment in the graph",
            ["EffacerDessin"] = "ClearDrawing() : clears the graph of the Graph tab",
            ["Ajouter"] = "Append(list, x) : adds x at the end of the list",
            ["Inserer"] = "Insert(list, i, x) : inserts x at position i (the next elements move along)",
            ["Supprimer"] = "RemoveAt(list, i) : removes the element at position i",
            ["Vider"] = "Clear(list) : removes every element",
            ["Empiler"] = "Push(stack, x) : puts x on top of the stack",
            ["Depiler"] = "Pop(stack) : removes and returns the top element",
            ["Sommet"] = "Peek(stack) : top element, without removing it",
            ["Enfiler"] = "Enqueue(queue, x) : adds x at the end of the queue",
            ["Defiler"] = "Dequeue(queue) : removes and returns the first element of the queue",
            ["Tete"] = "Front(queue) : first element of the queue, without removing it",
            ["EstVide"] = "IsEmpty(list) : True if the list (stack, queue) has no element",
            ["IndiceDe"] = "Find(list, x) : position of x in the list (from 0), or -1",
            ["LireFichier"] = "ReadFile(\"name.txt\") : the whole content of the text file",
            ["LignesFichier"] = "ReadLines(\"name.txt\") : list of the lines of the text file",
            ["EcrireFichier"] = "WriteFile(\"name.txt\", text) : replaces the content of the file with the text",
            ["AjouterFichier"] = "AppendFile(\"name.txt\", text) : adds the text (and a line break) at the end of the file",
            ["FichierExiste"] = "FileExists(\"name.txt\") : True if the file exists",
        };

        private static readonly Dictionary<string, FonctionIntegree> _parNom =
            Toutes.SelectMany(f => f.Alias.Select(a => (a, f))).ToDictionary(x => x.a, x => x.f);

        public static FonctionIntegree Trouver(string nom)
        {
            _parNom.TryGetValue(Lexique.AnalyseurLexical.Normaliser(nom), out var f);
            return f;
        }

        public static IEnumerable<string> Noms => Toutes.Select(f => f.Nom);
    }
}

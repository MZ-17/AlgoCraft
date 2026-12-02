using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AlgoCraft.Core.Diagnostics;

namespace AlgoCraft.Core.Lexique
{
    /// <summary>
    /// Traduit les mots-clés d'un algorithme du français vers l'anglais (et inversement) sans toucher
    /// aux noms de l'utilisateur, aux textes entre guillemets ni aux commentaires.
    ///
    /// Contrairement à l'ancien remplacement mot à mot par expressions régulières, la traduction s'appuie
    /// sur l'analyseur lexical : seuls les jetons qui jouent le rôle d'un mot-clé sont remplacés, en tenant
    /// compte du contexte (« Fin Si », « Tant que », « allant de … à … » dans une boucle Pour,
    /// « tableau[n] de entier », « Retour &lt;- x », appel d'une fonction intégrée, variable nommée « debut »…).
    /// Le résultat est un algorithme valide qui donne exactement la même exécution que l'original.
    /// </summary>
    public static class TraducteurMotsCles
    {
        // ── Correspondances (forme normalisée → forme écrite) ──────────────
        private static readonly Dictionary<string, string> FrVersEn = new Dictionary<string, string>
        {
            ["algorithme"] = "Algorithm", ["algo"] = "Algorithm", ["programme"] = "Program",
            ["variables"] = "Variables", ["constantes"] = "Constants", ["constante"] = "Constant",
            ["debut"] = "Begin", ["fin"] = "End", ["debutfonction"] = "Begin", ["debutprocedure"] = "Begin",
            ["si"] = "If", ["alors"] = "Then", ["sinon"] = "Else", ["sinonsi"] = "ElseIf", ["finsi"] = "EndIf", ["fsi"] = "EndIf",
            ["pour"] = "For", ["faire"] = "Do", ["finpour"] = "EndFor", ["fpour"] = "EndFor", ["suivant"] = "Next",
            ["tantque"] = "While", ["fintantque"] = "EndWhile", ["fintq"] = "EndWhile", ["ftq"] = "EndWhile",
            ["repeter"] = "Repeat", ["jusqua"] = "Until", ["jusque"] = "Until",
            ["chaque"] = "Each", ["dans"] = "In", ["fois"] = "Times", ["finrepeter"] = "EndRepeat", ["frepeter"] = "EndRepeat",
            ["sortir"] = "Break", ["quitter"] = "Break", ["continuer"] = "Continue",
            ["fonction"] = "Function", ["finfonction"] = "EndFunction", ["ffonction"] = "EndFunction",
            ["procedure"] = "Procedure", ["finprocedure"] = "EndProcedure", ["fprocedure"] = "EndProcedure",
            ["retourne"] = "Return", ["retourner"] = "Return", ["renvoyer"] = "Return", ["renvoie"] = "Return", ["retour"] = "Return",
            ["structure"] = "Struct", ["finstructure"] = "EndStruct", ["enregistrement"] = "Record", ["finenregistrement"] = "EndRecord",
            ["fintype"] = "EndType", ["appeler"] = "Call",
            ["ecrire"] = "Print", ["afficher"] = "Print", ["lire"] = "Read", ["saisir"] = "Read",
            ["entier"] = "integer", ["entiers"] = "integer", ["reel"] = "real", ["reels"] = "real",
            ["chaine"] = "string", ["chaines"] = "string", ["texte"] = "string",
            ["booleen"] = "boolean", ["booleens"] = "boolean", ["logique"] = "boolean",
            ["caractere"] = "char", ["caracteres"] = "char", ["tableau"] = "array",
            // Version 5 : importation de fichiers, listes, piles, files
            ["importer"] = "Import", ["inclure"] = "Include", ["utiliser"] = "Import",
            ["liste"] = "list", ["pile"] = "stack",
            ["et"] = "and", ["ou"] = "or", ["non"] = "not", ["vrai"] = "True", ["faux"] = "False",
        };

        private static readonly Dictionary<string, string> EnVersFr = new Dictionary<string, string>
        {
            ["algorithm"] = "Algorithme", ["program"] = "Algorithme",
            ["variables"] = "Variables", ["vars"] = "Variables", ["constants"] = "Constantes", ["constant"] = "Constante", ["const"] = "Constantes",
            ["begin"] = "Debut", ["start"] = "Debut", ["end"] = "Fin",
            ["if"] = "Si", ["then"] = "Alors", ["else"] = "Sinon", ["elseif"] = "SinonSi", ["elsif"] = "SinonSi", ["endif"] = "FinSi",
            ["for"] = "Pour", ["do"] = "Faire", ["endfor"] = "FinPour", ["next"] = "FinPour",
            ["while"] = "TantQue", ["endwhile"] = "FinTantQue", ["wend"] = "FinTantQue",
            ["repeat"] = "Repeter", ["until"] = "Jusqu'à",
            ["each"] = "Chaque", ["in"] = "Dans", ["times"] = "Fois", ["endrepeat"] = "FinRepeter",
            ["break"] = "Sortir", ["continue"] = "Continuer",
            ["function"] = "Fonction", ["endfunction"] = "FinFonction",
            ["procedure"] = "Procedure", ["endprocedure"] = "FinProcedure",
            ["return"] = "Retourne", ["returns"] = "Retourne",
            ["struct"] = "Structure", ["endstruct"] = "FinStructure", ["endstructure"] = "FinStructure",
            ["record"] = "Structure", ["endrecord"] = "FinStructure", ["endtype"] = "FinType", ["call"] = "Appeler",
            ["print"] = "Ecrire", ["write"] = "Ecrire", ["writeln"] = "Ecrire", ["println"] = "Ecrire", ["printf"] = "Ecrire",
            ["read"] = "Lire", ["readln"] = "Lire", ["input"] = "Lire", ["scanf"] = "Lire",
            ["integer"] = "entier", ["int"] = "entier", ["long"] = "entier", ["real"] = "reel", ["float"] = "reel", ["double"] = "reel", ["decimal"] = "reel",
            ["string"] = "chaine", ["boolean"] = "booleen", ["bool"] = "booleen", ["char"] = "caractere", ["array"] = "tableau",
            ["import"] = "Importer", ["include"] = "Importer", ["list"] = "liste", ["stack"] = "pile", ["queue"] = "file",
            ["and"] = "et", ["or"] = "ou", ["not"] = "non", ["true"] = "Vrai", ["false"] = "Faux",
        };

        /// <summary>Fermetures en deux mots : « Fin Si », « End If »… (mot suivant normalisé → fermeture).</summary>
        private static readonly Dictionary<string, (string fr, string en)> Fermetures = new Dictionary<string, (string, string)>
        {
            ["si"] = ("FinSi", "EndIf"), ["if"] = ("FinSi", "EndIf"),
            ["pour"] = ("FinPour", "EndFor"), ["for"] = ("FinPour", "EndFor"),
            ["tantque"] = ("FinTantQue", "EndWhile"), ["tant"] = ("FinTantQue", "EndWhile"), ["while"] = ("FinTantQue", "EndWhile"),
            ["repeter"] = ("FinRepeter", "EndRepeat"), ["repeat"] = ("FinRepeter", "EndRepeat"),
            ["fonction"] = ("FinFonction", "EndFunction"), ["function"] = ("FinFonction", "EndFunction"),
            ["procedure"] = ("FinProcedure", "EndProcedure"),
            ["structure"] = ("FinStructure", "EndStruct"), ["struct"] = ("FinStructure", "EndStruct"),
            ["enregistrement"] = ("FinStructure", "EndStruct"), ["record"] = ("FinStructure", "EndStruct"),
            ["type"] = ("FinType", "EndType"),
        };

        /// <summary>Fonctions intégrées : nom français ↔ nom anglais (traduites seulement devant « ( »).</summary>
        private static readonly (string fr, string en)[] Fonctions =
        {
            ("Racine", "Sqrt"), ("Absolu", "Abs"), ("Puissance", "Pow"), ("Maximum", "Max"), ("Minimum", "Min"),
            ("Arrondi", "Round"), ("Ent", "Floor"), ("Logarithme", "Log"), ("Exponentielle", "Exp"),
            ("Alea", "Random"), ("AleaEntre", "RandomBetween"), ("Longueur", "Length"), ("Majuscule", "Upper"),
            ("Minuscule", "Lower"), ("SousChaine", "Substring"), ("EnEntier", "ToInt"), ("EnReel", "ToFloat"), ("EnChaine", "ToString"),
            ("Plafond", "Ceil"), ("EstPair", "IsEven"), ("EstImpair", "IsOdd"), ("Position", "IndexOf"), ("Contient", "Contains"),
            ("Remplacer", "Replace"), ("Inverser", "Reverse"), ("SansEspaces", "Trim"), ("CodeCar", "Ord"), ("Car", "Chr"),
            // Version 4.12
            ("Signe", "Sign"), ("Pgcd", "Gcd"), ("Ppcm", "Lcm"), ("EstPremier", "IsPrime"), ("Factorielle", "Factorial"),
            ("CoeffBinomial", "Binomial"), ("LoiBinomiale", "BinomialPdf"), ("LoiNormaleCR", "StdNormalCdf"), ("LoiNormale", "NormalCdf"),
            ("InverseLoiNormaleCR", "InvStdNormal"), ("InverseLoiNormale", "InvNormal"), ("Somme", "Sum"), ("Moyenne", "Mean"),
            ("EcartType", "StdDev"), ("Mediane", "Median"), ("MinTableau", "ArrayMin"), ("MaxTableau", "ArrayMax"),
            ("PosMin", "ArgMin"), ("PosMax", "ArgMax"), ("TracerPoint", "DrawPoint"), ("TracerSegment", "DrawSegment"), ("EffacerDessin", "ClearDrawing"),
            // Version 5 : listes, piles, files et fichiers texte
            ("Ajouter", "Append"), ("Inserer", "Insert"), ("Supprimer", "RemoveAt"), ("Vider", "Clear"), ("Empiler", "Push"),
            ("Depiler", "Pop"), ("Sommet", "Peek"), ("Enfiler", "Enqueue"), ("Defiler", "Dequeue"), ("Tete", "Front"),
            ("EstVide", "IsEmpty"), ("IndiceDe", "Find"), ("LireFichier", "ReadFile"), ("LignesFichier", "ReadLines"),
            ("EcrireFichier", "WriteFile"), ("AjouterFichier", "AppendFile"), ("FichierExiste", "FileExists"),
        };

        private static readonly Dictionary<string, string> FonctionsFrVersEn = Fonctions.ToDictionary(f => AnalyseurLexical.Normaliser(f.fr), f => f.en);
        private static readonly Dictionary<string, string> FonctionsEnVersFr = Fonctions.ToDictionary(f => AnalyseurLexical.Normaliser(f.en), f => f.fr);

        public static string VersAnglais(string source) => Traduire(source, versAnglais: true);
        public static string VersFrancais(string source) => Traduire(source, versAnglais: false);

        private sealed class Remplacement
        {
            public int Debut, Longueur;
            public string Texte;
        }

        public static string Traduire(string source, bool versAnglais)
        {
            if (string.IsNullOrEmpty(source)) return source;
            List<Jeton> jetons;
            AnalyseurLexical lexique;
            try { lexique = new AnalyseurLexical(source); jetons = lexique.Executer(); }
            catch (ErreurAlgo) { return source; }   // texte illisible : on n'y touche pas

            // Noms déclarés par l'utilisateur (variables, routines, champs…) : jamais traduits
            var (nomsUtilisateur, nomsRoutines) = NomsDeclares(source);

            // Début de chaque ligne dans le texte source, pour convertir (ligne, colonne) en position
            var debutsLignes = new List<int> { 0 };
            for (int i = 0; i < source.Length; i++) if (source[i] == '\n') debutsLignes.Add(i + 1);
            int Offset(Jeton j) => debutsLignes[Math.Min(j.Position.Ligne, debutsLignes.Count) - 1] + j.Position.Colonne - 1;
            int Longueur(Jeton j, int off)
            {
                if (string.CompareOrdinal(source, off, j.Texte, 0, j.Texte.Length) == 0) return j.Texte.Length;
                // « d'entier » : le jeton « de » vient des deux caractères « d' »
                if (j.Norme == "de" && off + 1 < source.Length && (source[off + 1] == '\'' || source[off + 1] == '’')) return 2;
                return j.Texte.Length;
            }

            var remplacements = new List<Remplacement>();
            var dico = versAnglais ? FrVersEn : EnVersFr;
            var fonctions = versAnglais ? FonctionsFrVersEn : FonctionsEnVersFr;

            // Découpage en lignes logiques (jusqu'à FinLigne)
            int debutLigne = 0;
            for (int k = 0; k <= jetons.Count; k++)
            {
                if (k < jetons.Count && jetons[k].Type != TypeJeton.FinLigne && jetons[k].Type != TypeJeton.FinFichier) continue;
                TraduireLigne(jetons, debutLigne, k, versAnglais, dico, fonctions, nomsUtilisateur, nomsRoutines, remplacements, Offset, Longueur);
                debutLigne = k + 1;
            }

            // Commentaires connus (exemples, modèles insérés…) : traduits aussi
            foreach (var c in lexique.Commentaires)
            {
                string traduction = TraductionCommentaires.Traduire(c.Texte, versAnglais);
                if (traduction == null || c.Ligne < 1 || c.Ligne > debutsLignes.Count) continue;
                int debut = debutsLignes[c.Ligne - 1];
                int finLigne = source.IndexOf('\n', debut);
                if (finLigne < 0) finLigne = source.Length;
                // Le texte du commentaire se trouve après sa marque (// # /*) sur la ligne
                int pos = source.LastIndexOf(c.Texte, finLigne - 1, finLigne - debut, StringComparison.Ordinal);
                if (pos < 0) continue;
                remplacements.Add(new Remplacement { Debut = pos, Longueur = c.Texte.Length, Texte = traduction });
            }

            // Application de la fin vers le début (les positions restent valides)
            var sb = new StringBuilder(source);
            foreach (var r in remplacements.OrderByDescending(r => r.Debut))
            {
                sb.Remove(r.Debut, r.Longueur);
                sb.Insert(r.Debut, r.Texte);
            }
            return sb.ToString();
        }

        private static void TraduireLigne(List<Jeton> jetons, int debut, int fin, bool versAnglais,
            Dictionary<string, string> dico, Dictionary<string, string> fonctions, HashSet<string> nomsUtilisateur, HashSet<string> nomsRoutines,
            List<Remplacement> remplacements, Func<Jeton, int> offset, Func<Jeton, int, int> longueur)
        {
            if (debut >= fin) return;
            Jeton J(int i) => i >= debut && i < fin ? jetons[i] : null;
            bool EstMot(int i, params string[] n) => J(i) is Jeton j && j.Type == TypeJeton.Mot && n.Contains(j.Norme);
            bool EstSym(int i, string s) => J(i) is Jeton j && j.Type == TypeJeton.Symbole && j.Norme == s;

            void Remplacer(int premier, int dernier, string texte)
            {
                int o1 = offset(jetons[premier]);
                int o2 = offset(jetons[dernier]) + longueur(jetons[dernier], offset(jetons[dernier]));
                remplacements.Add(new Remplacement { Debut = o1, Longueur = o2 - o1, Texte = texte });
            }

            string premierMot = J(debut)?.Type == TypeJeton.Mot ? J(debut).Norme : null;
            bool lignePour = premierMot == "pour" || premierMot == "for";
            // Une variable qui porte le nom d'un mot-clé : « debut <- 0 », « fin[i] <- 1 »
            bool premierEstVariable = EstSym(debut + 1, "<-") || EstSym(debut + 1, "[") || EstSym(debut + 1, ".")
                                      || EstSym(debut + 1, ",") || EstSym(debut + 1, ":");

            int indexDe = -1;   // dans une ligne Pour : position du « de » / « from »
            bool aFait = false; // le séparateur « à » / « to » n'apparaît qu'une fois
            for (int i = debut; i < fin; i++)
            {
                var j = jetons[i];
                if (j.Type != TypeJeton.Mot) continue;
                string n = j.Norme;

                // Jamais : champ après un point, nom déclaré par l'utilisateur, variable homonyme d'un mot-clé
                if (EstSym(i - 1, ".")) continue;
                if (i == debut && premierEstVariable && n != "retour" && n != "retourne" && n != "return") continue;
                bool suiviAffectation = EstSym(i + 1, "<-") || (EstSym(i + 1, "[") && n != "tableau" && n != "array");
                if (suiviAffectation && n != "retour") continue;
                bool estNomUtilisateur = nomsUtilisateur.Contains(n);

                // Version 5 : type liste / pile / file (même si une variable porte ce nom) : « pile : pile de chaine »
                // → « pile : stack of string » ; « file de Tache » (file d'attente) → « queue of Tache »
                if (i > debut && (EstSym(i - 1, ":") || EstSym(i - 1, ",") && EstMot(i + 1, "de", "of")) && EstMot(i + 1, "de", "of"))
                {
                    string type = versAnglais
                        ? (n == "liste" ? "list" : n == "pile" ? "stack" : n == "file" ? "queue" : null)
                        : (n == "list" ? "liste" : n == "stack" ? "pile" : n == "queue" ? "file" : null);
                    if (type != null) { Remplacer(i, i + 1, type + (versAnglais ? " of" : " de")); i++; continue; }
                }

                // ── Fonctions intégrées : seulement devant « ( » et si l'utilisateur n'a pas de routine de ce nom
                if (EstSym(i + 1, "(") && fonctions.TryGetValue(n, out var fct) && !estNomUtilisateur)
                {
                    Remplacer(i, i, fct);
                    continue;
                }
                // ── Mots propres à la boucle Pour : « allant de … à … pas … » / « from … to … step … »
                if (lignePour && i > debut + 1)
                {
                    string t = null;
                    if (versAnglais)
                    {
                        if (n == "allant" && EstMot(i + 1, "de")) { Remplacer(i, i + 1, "from"); indexDe = i + 1; i++; continue; }
                        if ((n == "de" || n == "depuis") && indexDe < 0) { t = "from"; indexDe = i; }
                        else if ((n == "a" || n == "jusqua") && !aFait && indexDe >= 0 && i > indexDe + 1 && FinitUneValeur(J(i - 1))) { t = "to"; aFait = true; }
                        else if (n == "pas" && aFait && FinitUneValeur(J(i - 1))) t = "step";
                        else if (n == "faire") t = "Do";
                    }
                    else
                    {
                        if (n == "from" && indexDe < 0) { t = "allant de"; indexDe = i; }
                        else if (n == "to" && !aFait && indexDe >= 0 && FinitUneValeur(J(i - 1))) { t = "à"; aFait = true; }
                        else if (n == "step" && aFait && FinitUneValeur(J(i - 1))) t = "pas";
                        else if (n == "do") t = "Faire";
                    }
                    if (t != null) { Remplacer(i, i, t); continue; }
                }

                // Nom de l'utilisateur : jamais traduit, sauf en tête de ligne (« Fin », « Debut » restent des mots-clés
                // même si une variable s'appelle ainsi) — mais une routine de l'utilisateur reste un appel.
                if (estNomUtilisateur && !(i == debut && !premierEstVariable && !nomsRoutines.Contains(n))) continue;

                // ── Fermetures en deux mots : « Fin Si », « End If », « Fin Tant Que »
                if ((n == "fin" || n == "end") && J(i + 1) is Jeton suiv && suiv.Type == TypeJeton.Mot && Fermetures.TryGetValue(suiv.Norme, out var ferm))
                {
                    int dernier = i + 1;
                    if ((suiv.Norme == "tant") && EstMot(i + 2, "que")) dernier = i + 2;
                    Remplacer(i, dernier, versAnglais ? ferm.en : ferm.fr);
                    i = dernier;
                    continue;
                }
                // « Sinon Si » / « Else If »
                if ((n == "sinon" || n == "else") && EstMot(i + 1, "si", "if"))
                {
                    Remplacer(i, i + 1, versAnglais ? "ElseIf" : "SinonSi");
                    i++;
                    continue;
                }
                // « Tant que »
                if (n == "tant" && EstMot(i + 1, "que"))
                {
                    Remplacer(i, i + 1, versAnglais ? "While" : "TantQue");
                    i++;
                    continue;
                }
                // « Jusqu'à ce que » → « Until »
                if (versAnglais && (n == "jusqua" || n == "jusque") && !lignePour)
                {
                    int dernier = i;
                    if (EstMot(i + 1, "ce") && EstMot(i + 2, "que")) dernier = i + 2;
                    else if (EstMot(i + 1, "a")) dernier = i + 1;   // « jusque à »
                    Remplacer(i, dernier, "Until");
                    i = dernier;
                    continue;
                }
                // « Retour <- x » → « Return x »
                if (n == "retour" && EstSym(i + 1, "<-"))
                {
                    Remplacer(i, i + 1, versAnglais ? "Return" : "Retourne");
                    i++;
                    continue;
                }

                // « tableau[3] de entier » / « array[3] of integer »
                if (versAnglais && n == "de" && EstSym(i - 1, "]")) { Remplacer(i, i, "of"); continue; }
                if (!versAnglais && n == "of" && EstSym(i - 1, "]")) { Remplacer(i, i, "de"); continue; }

                // ── Mots-clés simples
                if (dico.TryGetValue(n, out var traduit))
                {
                    // Les types ne sont traduits qu'en position de type (après « : », « de »/« of » ou « tableau »)
                    if (EstType(n) && !(EstSym(i - 1, ":") || EstMot(i - 1, "de", "of") || EstSym(i - 1, ",") || EstSym(i - 1, "]")))
                        continue;
                    Remplacer(i, i, AccorderCasse(j.Texte, traduit));
                }
            }
        }

        private static readonly HashSet<string> Types = new HashSet<string>
        {
            "entier", "entiers", "reel", "reels", "chaine", "chaines", "texte", "booleen", "booleens", "logique", "caractere", "caracteres",
            "integer", "int", "long", "real", "float", "double", "decimal", "string", "boolean", "bool", "char"
        };

        private static bool EstType(string n) => Types.Contains(n);

        private static bool FinitUneValeur(Jeton j) =>
            j != null && (j.Type == TypeJeton.Mot || j.Type == TypeJeton.Entier || j.Type == TypeJeton.Reel ||
                          (j.Type == TypeJeton.Symbole && (j.Norme == ")" || j.Norme == "]")));

        /// <summary>Garde l'écriture en minuscules si l'original l'était (« et » → « and », « Et » → « And »).</summary>
        private static string AccorderCasse(string original, string traduit)
        {
            if (original.Length > 0 && char.IsLower(original[0]) && traduit.Length > 0 && char.IsUpper(traduit[0]) && !traduit.Skip(1).Any(char.IsUpper))
                return traduit.ToLowerInvariant();
            if (original.Length > 1 && original.All(c => !char.IsLetter(c) || char.IsUpper(c)) && traduit.Length > 1)
                return traduit.ToUpperInvariant();
            return traduit;
        }

        /// <summary>Noms déclarés dans l'algorithme (si l'analyse réussit) : variables, constantes, routines, paramètres, structures, champs.</summary>
        private static (HashSet<string> noms, HashSet<string> routines) NomsDeclares(string source)
        {
            var noms = new HashSet<string>();
            var routines = new HashSet<string>();
            try
            {
                var r = Compilateur.Analyser(source);
                var p = r.Programme;
                if (p == null) return (noms, routines);
                foreach (var v in p.Variables) noms.Add(AnalyseurLexical.Normaliser(v.Nom));
                foreach (var c in p.Constantes) noms.Add(AnalyseurLexical.Normaliser(c.Nom));
                foreach (var s in p.Structures)
                {
                    noms.Add(AnalyseurLexical.Normaliser(s.Nom));
                    foreach (var champ in s.Champs) noms.Add(AnalyseurLexical.Normaliser(champ.Nom));
                }
                foreach (var rt in p.Routines)
                {
                    noms.Add(AnalyseurLexical.Normaliser(rt.Nom));
                    routines.Add(AnalyseurLexical.Normaliser(rt.Nom));
                    foreach (var x in rt.Parametres) noms.Add(AnalyseurLexical.Normaliser(x.Nom));
                    foreach (var x in rt.Locales) noms.Add(AnalyseurLexical.Normaliser(x.Nom));
                }
            }
            catch (Exception)
            {
                // Analyse impossible : on s'appuie seulement sur le contexte des jetons
            }
            return (noms, routines);
        }
    }
}

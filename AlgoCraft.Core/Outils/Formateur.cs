using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AlgoCraft.Core.Lexique;

namespace AlgoCraft.Core.Outils
{
    /// <summary>
    /// Mise en forme d'un algorithme (Édition › Formater le code, Ctrl+Maj+F) :
    /// indentation selon les blocs, espaces autour des opérateurs et après les virgules,
    /// casse habituelle des mots-clés (si → Si, finpour → FinPour), espaces de fin de ligne retirés,
    /// pas plus d'une ligne vide d'affilée. Les textes entre guillemets et les commentaires ne sont pas modifiés.
    /// Sécurité : si la suite de jetons du résultat diffère de celle du code d'origine, le code est rendu tel quel.
    /// </summary>
    public static class Formateur
    {
        public sealed class Options
        {
            public int Indentation { get; init; } = 4;
            public bool Espaces { get; init; } = true;
            public bool CasseMotsCles { get; init; } = true;
        }

        public static string Formater(string source, Options options = null)
        {
            options ??= new Options();
            if (string.IsNullOrEmpty(source)) return source ?? "";
            string fin = source.Contains("\r\n") ? "\r\n" : "\n";
            bool finaleVide = source.EndsWith("\n");
            var lignes = source.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n').ToList();
            if (finaleVide) lignes.RemoveAt(lignes.Count - 1);

            var resultat = new List<string>();
            int niveau = 0;
            bool dansDeclarations = false, dansCommentaireBloc = false;
            int vides = 0;

            foreach (string brute in lignes)
            {
                string ligne = brute.TrimEnd();
                if (dansCommentaireBloc)
                {
                    resultat.Add(ligne);
                    if (ligne.Contains("*/")) dansCommentaireBloc = false;
                    vides = 0;
                    continue;
                }
                string texte = ligne.Trim();
                if (texte.Length == 0)
                {
                    if (++vides <= 1 && resultat.Count > 0) resultat.Add("");
                    continue;
                }
                vides = 0;

                var g = Classer(texte, niveau);
                bool entete = EstEnteteDeclarations(texte);
                if (g != GenreLigne.Neutre || entete) dansDeclarations = false;
                // Une instruction (« r <- x * x ») termine la section de déclarations d'une fonction sans « Début »
                if (dansDeclarations && !EstDeclaration(texte) && !texte.StartsWith("//") && !texte.StartsWith("#")) dansDeclarations = false;
                if (g == GenreLigne.Fermant) niveau = Math.Max(0, niveau - 1);
                int n = g == GenreLigne.Intermediaire || g == GenreLigne.Aligne ? Math.Max(0, niveau - 1) : niveau;
                if (dansDeclarations) n++;

                string code = options.Espaces ? Espacer(texte) : texte;
                if (options.CasseMotsCles) code = CorrigerCasse(code);
                resultat.Add(new string(' ', n * options.Indentation) + code);

                if (g == GenreLigne.Ouvrant) niveau++;
                if (entete) dansDeclarations = true;
                if (CommenceCommentaireBloc(texte)) dansCommentaireBloc = true;
            }
            while (resultat.Count > 0 && resultat[resultat.Count - 1].Length == 0) resultat.RemoveAt(resultat.Count - 1);

            string sortie = string.Join(fin, resultat) + (finaleVide ? fin : "");
            return MemesJetons(source, sortie) ? sortie : source;
        }

        /// <summary>Vrai si les deux codes ont exactement les mêmes jetons (même sens) : seule la présentation a changé.</summary>
        public static bool MemesJetons(string a, string b)
        {
            try
            {
                var ja = AnalyseurLexical.Decouper(a).Where(j => j.Type != TypeJeton.FinLigne).ToList();
                var jb = AnalyseurLexical.Decouper(b).Where(j => j.Type != TypeJeton.FinLigne).ToList();
                if (ja.Count != jb.Count) return false;
                for (int i = 0; i < ja.Count; i++)
                    if (ja[i].Type != jb[i].Type || ja[i].Norme != jb[i].Norme || (ja[i].Type == TypeJeton.Chaine && ja[i].Texte != jb[i].Texte))
                        return false;
                return true;
            }
            catch (Exception)
            {
                // Code qui ne se découpe pas (chaîne non fermée…) : on compare le texte sans les blancs
                static string SansBlancs(string s) => new string(s.Where(c => !char.IsWhiteSpace(c)).ToArray()).ToLowerInvariant();
                return SansBlancs(a) == SansBlancs(b);
            }
        }

        // ── Blocs ──────────────────────────────────────────────────────────

        public enum GenreLigne { Neutre, Ouvrant, Fermant, Intermediaire, Aligne }

        private static readonly HashSet<string> Ouvrants = new HashSet<string>
        {
            "si", "if", "pour", "for", "tantque", "while", "repeter", "repeat",
            "fonction", "function", "procedure", "structure", "struct", "type", "debut", "begin"
        };
        private static readonly HashSet<string> Fermants = new HashSet<string>
        {
            "finsi", "endif", "finpour", "endfor", "fintantque", "endwhile", "jusqua", "until", "finrepeter", "endrepeat",
            "finfonction", "endfunction", "finprocedure", "endprocedure", "finstructure", "endstruct", "fintype", "fin", "end"
        };
        private static readonly HashSet<string> Intermediaires = new HashSet<string> { "sinon", "sinonsi", "else", "elseif" };
        private static readonly HashSet<string> Alignes = new HashSet<string> { "debutfonction", "debutprocedure", "beginfunction", "beginprocedure" };
        private static readonly HashSet<string> EntetesDeclarations = new HashSet<string> { "variables", "variable", "constantes", "constante", "const", "var" };

        /// <summary>Rôle de la ligne dans les blocs ; « Début » d'une fonction (niveau &gt; 0) n'ouvre pas de bloc.</summary>
        public static GenreLigne Classer(string ligne, int niveau = 0)
        {
            string t = ligne.TrimStart();
            if (t.Length == 0 || t.StartsWith("//") || t.StartsWith("#") || t.StartsWith("/*")) return GenreLigne.Neutre;
            int j = 0;
            while (j < t.Length && (char.IsLetter(t[j]) || t[j] == '\'' || t[j] == '’' || t[j] == '_')) j++;
            if (j == 0) return GenreLigne.Neutre;
            string mot = Normaliser(t.Substring(0, j));
            string reste = t.Substring(j).TrimStart();
            if (reste.StartsWith("<-") || reste.StartsWith("←") || reste.StartsWith(":=") || reste.StartsWith("[") ||
                reste.StartsWith("=") || reste.StartsWith(":") && !reste.StartsWith(":="))
                return GenreLigne.Neutre;   // affectation ou déclaration d'une variable nommée « debut », « fin »…
            if (Fermants.Contains(mot)) return GenreLigne.Fermant;
            if (Intermediaires.Contains(mot)) return GenreLigne.Intermediaire;
            if (Alignes.Contains(mot)) return GenreLigne.Aligne;
            if (mot == "tant" && Normaliser(reste).StartsWith("que")) return GenreLigne.Ouvrant;
            if ((mot == "debut" || mot == "begin") && niveau > 0) return GenreLigne.Neutre;
            if (Ouvrants.Contains(mot)) return GenreLigne.Ouvrant;
            return GenreLigne.Neutre;
        }

        private static bool EstEnteteDeclarations(string texte)
        {
            string t = texte.TrimEnd(':', ' ');
            return EntetesDeclarations.Contains(Normaliser(t));
        }

        private static readonly System.Text.RegularExpressions.Regex Declaration =
            new System.Text.RegularExpressions.Regex(@"^[\p{L}_][\w]*(\s*,\s*[\p{L}_][\w]*)*\s*(:(?!=)|=(?!=))");

        /// <summary>Ligne de déclaration : « a, b : entier » ou constante « N = 10 ».</summary>
        private static bool EstDeclaration(string texte) => Declaration.IsMatch(texte);

        private static bool CommenceCommentaireBloc(string texte)
        {
            int debut = IndexHorsChaine(texte, "/*");
            return debut >= 0 && texte.IndexOf("*/", debut + 2, StringComparison.Ordinal) < 0;
        }

        private static int IndexHorsChaine(string texte, string motif)
        {
            bool chaine = false;
            for (int i = 0; i + motif.Length <= texte.Length; i++)
            {
                if (texte[i] == '"') chaine = !chaine;
                else if (!chaine && string.CompareOrdinal(texte, i, motif, 0, motif.Length) == 0) return i;
            }
            return -1;
        }

        internal static string Normaliser(string mot) => AnalyseurLexical.Normaliser(mot).Replace("'", "").Replace("’", "");

        // ── Espaces ────────────────────────────────────────────────────────

        private enum GenreMorceau { Mot, Nombre, Chaine, Operateur, Ouvrante, Fermante, Virgule, PointVirgule, DeuxPoints, Point, Autre }

        private sealed class Morceau
        {
            public GenreMorceau Genre;
            public string Texte;
            public override string ToString() => Texte;
        }

        private static readonly string[] OperateursLongs = { "<-", "<=", ">=", "<>", "!=", ":=", "==", "..", "**", "->" };
        private static readonly HashSet<string> MotsAvantUnaire = new HashSet<string>
        {
            "pas", "de", "a", "step", "to", "from", "downto", "retourne", "retourner", "renvoyer", "return", "jusqua", "until",
            "si", "if", "tantque", "while", "que", "alors", "then", "sinonsi", "elseif", "et", "ou", "non", "and", "or", "not",
            "mod", "div", "ecrire", "afficher", "print", "write"
        };
        private static readonly HashSet<string> MotsAvantParenthese = new HashSet<string>
        {
            "si", "if", "tantque", "while", "que", "et", "ou", "non", "and", "or", "not", "xor", "retourne", "retourner", "return",
            "renvoyer", "jusqua", "until", "mod", "div", "alors", "then", "de", "a", "pas", "step", "to", "from", "sinonsi", "elseif"
        };

        /// <summary>Réécrit les espaces du code d'une ligne (sans toucher aux chaînes ni au commentaire final).</summary>
        public static string Espacer(string ligne)
        {
            int finCode = DebutCommentaire(ligne);
            string code = ligne.Substring(0, finCode).TrimEnd();
            string commentaire = finCode < ligne.Length ? ligne.Substring(finCode).TrimEnd() : "";
            var morceaux = Decouper(code);
            if (morceaux == null) return ligne.TrimEnd();   // chaîne non fermée : on ne touche à rien

            var sb = new StringBuilder();
            for (int i = 0; i < morceaux.Count; i++)
            {
                var m = morceaux[i];
                if (i > 0 && Espace(morceaux, i)) sb.Append(' ');
                sb.Append(m.Texte);
            }
            string res = sb.ToString();
            if (commentaire.Length > 0) res = res.Length > 0 ? res + " " + commentaire : commentaire;
            return res;
        }

        private static bool EstUnaire(List<Morceau> m, int i)
        {
            if (m[i].Genre != GenreMorceau.Operateur || (m[i].Texte != "-" && m[i].Texte != "+")) return false;
            if (i == 0) return true;
            var p = m[i - 1];
            return p.Genre switch
            {
                GenreMorceau.Operateur or GenreMorceau.Ouvrante or GenreMorceau.Virgule or GenreMorceau.PointVirgule or GenreMorceau.DeuxPoints => true,
                GenreMorceau.Mot => MotsAvantUnaire.Contains(Normaliser(p.Texte)),
                _ => false
            };
        }

        /// <summary>Faut-il une espace entre le morceau i-1 et le morceau i ?</summary>
        private static bool Espace(List<Morceau> m, int i)
        {
            var a = m[i - 1];
            var b = m[i];
            // Après un signe unaire : rien (« -1 », « x <- -y »)
            if (i >= 1 && EstUnaire(m, i - 1)) return false;
            switch (b.Genre)
            {
                case GenreMorceau.Virgule:
                case GenreMorceau.PointVirgule:
                case GenreMorceau.Fermante:
                case GenreMorceau.Point:
                    return false;
                case GenreMorceau.Ouvrante:
                    if (a.Genre == GenreMorceau.Ouvrante) return false;
                    if (b.Texte == "[") return !(a.Genre == GenreMorceau.Mot || a.Genre == GenreMorceau.Fermante || a.Genre == GenreMorceau.Chaine) ||
                                               MotsAvantParenthese.Contains(Normaliser(a.Texte));
                    if (a.Genre == GenreMorceau.Mot) return MotsAvantParenthese.Contains(Normaliser(a.Texte));
                    return a.Genre != GenreMorceau.Point;
            }
            switch (a.Genre)
            {
                case GenreMorceau.Ouvrante:
                case GenreMorceau.Point:
                    return false;
            }
            return true;
        }

        private static int DebutCommentaire(string ligne)
        {
            char fermeture = '\0';
            for (int i = 0; i < ligne.Length; i++)
            {
                char c = ligne[i];
                if (fermeture != '\0')
                {
                    if (c == '\\' && i + 1 < ligne.Length) { i++; continue; }
                    if (c == fermeture || (fermeture == '"' && (c == '”'))) fermeture = '\0';
                    continue;
                }
                if (c == '"' || c == '“') { fermeture = '"'; continue; }
                if (c == '«') { fermeture = '»'; continue; }
                if (c == '#' || (c == '/' && i + 1 < ligne.Length && (ligne[i + 1] == '/' || ligne[i + 1] == '*'))) return i;
            }
            return ligne.Length;
        }

        private static List<Morceau> Decouper(string code)
        {
            var res = new List<Morceau>();
            int i = 0, n = code.Length;
            while (i < n)
            {
                char c = code[i];
                if (char.IsWhiteSpace(c)) { i++; continue; }
                int j = i;
                if (c == '"' || c == '“' || c == '«')
                {
                    char fermeture = c == '«' ? '»' : '"';
                    j++;
                    bool ferme = false;
                    while (j < n)
                    {
                        if (code[j] == '\\' && j + 1 < n && code[j + 1] == '"') { j += 2; continue; }
                        if (fermeture == '"' && code[j] == '"' && j + 1 < n && code[j + 1] == '"') { j += 2; continue; }
                        if (code[j] == fermeture || (fermeture == '"' && code[j] == '”')) { j++; ferme = true; break; }
                        j++;
                    }
                    if (!ferme) return null;
                    res.Add(new Morceau { Genre = GenreMorceau.Chaine, Texte = code.Substring(i, j - i) });
                    i = j; continue;
                }
                if (char.IsDigit(c))
                {
                    while (j < n && (char.IsDigit(code[j]) || (code[j] == '.' && j + 1 < n && char.IsDigit(code[j + 1])) ||
                                     ((code[j] == 'e' || code[j] == 'E') && j + 1 < n && char.IsDigit(code[j + 1])))) j++;
                    res.Add(new Morceau { Genre = GenreMorceau.Nombre, Texte = code.Substring(i, j - i) });
                    i = j; continue;
                }
                if (char.IsLetter(c) || c == '_')
                {
                    while (j < n && (char.IsLetterOrDigit(code[j]) || code[j] == '_' ||
                                     ((code[j] == '\'' || code[j] == '’') && j + 1 < n && char.IsLetter(code[j + 1])))) j++;
                    // « E/S » (paramètre en entrée/sortie) : un seul morceau
                    if (j - i == 1 && (c == 'E' || c == 'e') && j + 1 < n && code[j] == '/' && (code[j + 1] == 'S' || code[j + 1] == 's')) j += 2;
                    res.Add(new Morceau { Genre = GenreMorceau.Mot, Texte = code.Substring(i, j - i) });
                    i = j; continue;
                }
                string op = OperateursLongs.FirstOrDefault(o => string.CompareOrdinal(code, i, o, 0, o.Length) == 0);
                if (op != null)
                {
                    res.Add(new Morceau { Genre = op == ".." ? GenreMorceau.Point : GenreMorceau.Operateur, Texte = op });
                    i += op.Length; continue;
                }
                var genre = c switch
                {
                    '(' or '[' or '{' => GenreMorceau.Ouvrante,
                    ')' or ']' or '}' => GenreMorceau.Fermante,
                    ',' => GenreMorceau.Virgule,
                    ';' => GenreMorceau.PointVirgule,
                    ':' => GenreMorceau.DeuxPoints,
                    '.' => GenreMorceau.Point,
                    '+' or '-' or '*' or '/' or '^' or '=' or '<' or '>' or '←' or '≠' or '≤' or '≥' or '%' or '&' => GenreMorceau.Operateur,
                    _ => GenreMorceau.Autre
                };
                res.Add(new Morceau { Genre = genre, Texte = c.ToString() });
                i++;
            }
            return res;
        }

        // ── Casse des mots-clés ────────────────────────────────────────────

        private static readonly Dictionary<string, string> Canoniques = new Dictionary<string, string>
        {
            ["algorithme"] = "Algorithme", ["variables"] = "Variables", ["variable"] = "Variable", ["constantes"] = "Constantes",
            ["debut"] = "Debut", ["fin"] = "Fin", ["si"] = "Si", ["sinon"] = "Sinon", ["sinonsi"] = "SinonSi", ["finsi"] = "FinSi",
            ["pour"] = "Pour", ["finpour"] = "FinPour", ["tantque"] = "TantQue", ["fintantque"] = "FinTantQue", ["tant"] = "Tant",
            ["repeter"] = "Repeter", ["ecrire"] = "Ecrire", ["afficher"] = "Afficher", ["lire"] = "Lire", ["saisir"] = "Saisir",
            ["retourne"] = "Retourne", ["retourner"] = "Retourner", ["renvoyer"] = "Renvoyer",
            ["fonction"] = "Fonction", ["finfonction"] = "FinFonction", ["procedure"] = "Procedure", ["finprocedure"] = "FinProcedure",
            ["structure"] = "Structure", ["finstructure"] = "FinStructure", ["alors"] = "Alors", ["faire"] = "Faire",
            ["algorithm"] = "Algorithm", ["begin"] = "Begin", ["end"] = "End", ["if"] = "If", ["else"] = "Else", ["elseif"] = "ElseIf",
            ["endif"] = "EndIf", ["for"] = "For", ["endfor"] = "EndFor", ["while"] = "While", ["endwhile"] = "EndWhile",
            ["repeat"] = "Repeat", ["until"] = "Until", ["print"] = "Print", ["read"] = "Read", ["return"] = "Return",
            ["function"] = "Function", ["endfunction"] = "EndFunction", ["endprocedure"] = "EndProcedure",
            ["then"] = "Then", ["do"] = "Do", ["const"] = "Const", ["constants"] = "Constants",
            ["finrepeter"] = "FinRepeter", ["endrepeat"] = "EndRepeat", ["sortir"] = "Sortir", ["continuer"] = "Continuer",
            ["break"] = "Break", ["continue"] = "Continue"
        };
        private static readonly HashSet<string> MotsFinaux = new HashSet<string> { "alors", "faire", "then", "do" };

        /// <summary>Met la casse habituelle au premier mot de la ligne (si c'est un mot-clé) et à « Alors » / « Faire » en fin de ligne.</summary>
        public static string CorrigerCasse(string code)
        {
            int finCode = DebutCommentaire(code);
            string partie = code.Substring(0, finCode);
            string reste = code.Substring(finCode);

            // Premier mot
            int j = 0;
            while (j < partie.Length && (char.IsLetter(partie[j]) || partie[j] == '_')) j++;
            if (j > 0)
            {
                string suite = partie.Substring(j).TrimStart();
                bool nomDeVariable = suite.StartsWith("<-") || suite.StartsWith("←") || suite.StartsWith(":=") || suite.StartsWith("[") ||
                                     suite.StartsWith("=") || suite.StartsWith(",") || suite.StartsWith(".") ||
                                     suite.StartsWith(":") && !EstEnteteDeclarations(partie.Substring(0, j)) ||
                                     (j < partie.Length && (partie[j] == '\'' || partie[j] == '’'));
                if (!nomDeVariable) partie = AppliquerCasse(partie, 0, j);
            }
            // Dernier mot (Alors / Faire)
            string sansFin = partie.TrimEnd();
            int k = sansFin.Length;
            while (k > 0 && (char.IsLetter(sansFin[k - 1]) || sansFin[k - 1] == '_')) k--;
            if (k > 0 && k < sansFin.Length && sansFin[k - 1] == ' ' && MotsFinaux.Contains(Normaliser(sansFin.Substring(k))))
                partie = AppliquerCasse(partie, k, sansFin.Length - k);
            return partie + reste;
        }

        private static string AppliquerCasse(string texte, int debut, int longueur)
        {
            string mot = texte.Substring(debut, longueur);
            if (!Canoniques.TryGetValue(Normaliser(mot), out string canon) || canon.Length != mot.Length) return texte;
            var sb = new StringBuilder(mot);
            for (int i = 0; i < mot.Length; i++)
                sb[i] = char.IsUpper(canon[i]) ? char.ToUpperInvariant(mot[i]) : char.ToLowerInvariant(mot[i]);
            return texte.Substring(0, debut) + sb + texte.Substring(debut + longueur);
        }
    }
}

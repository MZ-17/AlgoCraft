using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Évaluateur d'expressions du pseudo-code (analyse récursive descendante).
    /// Priorités, de la plus faible à la plus forte :
    ///   OU  →  ET  →  NON  →  comparaisons (= &lt;&gt; &lt; &gt; &lt;= &gt;=)
    ///   →  + -  →  * / div mod  →  - unaire  →  ^  →  accès [ ] et .champ
    /// Les mots-clés sont acceptés en français et en anglais, sans tenir compte de la casse.
    /// </summary>
    internal sealed class EvaluateurExpression
    {
        // Renvoie la variable portant ce nom, ou null si elle n'existe pas
        private readonly Func<string, Variable> _trouverVariable;
        // Appelle une fonction de l'utilisateur ; renvoie false si elle n'existe pas
        private readonly Func<string, object[], Tuple<bool, object>> _appelerFonction;

        private static readonly Random _alea = new Random();

        private List<Jeton> _jetons;
        private int _pos;
        private string _source;

        public EvaluateurExpression(Func<string, Variable> trouverVariable,
                                    Func<string, object[], Tuple<bool, object>> appelerFonction)
        {
            _trouverVariable = trouverVariable;
            _appelerFonction = appelerFonction;
        }

        public object Evaluer(string expression)
        {
            if (string.IsNullOrWhiteSpace(expression))
                throw new Exception("Expression vide.");

            // Sauvegarde : l'évaluation peut être réentrante (appel de fonction dans une expression)
            var jetons = _jetons; var pos = _pos; var source = _source;
            try
            {
                _source = expression;
                _jetons = Decouper(expression);
                _pos = 0;
                object valeur = LireOu();
                if (Courant.Type != TypeJeton.Fin)
                    throw Erreur($"symbole inattendu '{Courant.Texte}'");
                return valeur;
            }
            finally
            {
                _jetons = jetons; _pos = pos; _source = source;
            }
        }

        #region Valeurs

        public static bool EstNombre(object v) =>
            v is int || v is long || v is double || v is float || v is decimal || v is short || v is byte;

        public static double EnNombre(object v)
        {
            if (v == null) return 0;
            if (EstNombre(v)) return Convert.ToDouble(v, CultureInfo.InvariantCulture);
            if (v is bool b) return b ? 1 : 0;
            if (double.TryParse(v.ToString().Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double d))
                return d;
            throw new Exception($"'{v}' n'est pas un nombre.");
        }

        public static bool EnBooleen(object v)
        {
            if (v is bool b) return b;
            if (EstNombre(v)) return EnNombre(v) != 0;
            string s = v?.ToString().Trim().ToLowerInvariant() ?? "";
            if (s == "vrai" || s == "true") return true;
            if (s == "faux" || s == "false" || s == "") return false;
            if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double d)) return d != 0;
            throw new Exception($"'{v}' n'est pas une valeur booléenne (Vrai/Faux).");
        }

        private static bool EstChaine(object v) => v is string || v is char;

        // Une chaîne qui contient un nombre est comparée comme un nombre (ex. valeur lue au clavier)
        private static bool EssayerNombre(object v, out double d)
        {
            d = 0;
            if (EstNombre(v)) { d = EnNombre(v); return true; }
            return v is string s && double.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out d);
        }

        private static int Comparer(object a, object b)
        {
            if (a is bool || b is bool)
                return EnBooleen(a).CompareTo(EnBooleen(b));
            if (EssayerNombre(a, out double x) && EssayerNombre(b, out double y))
            {
                if (Math.Abs(x - y) < 1e-9) return 0;
                return x < y ? -1 : 1;
            }
            return string.CompareOrdinal(a?.ToString() ?? "", b?.ToString() ?? "");
        }

        #endregion

        #region Analyse syntaxique

        private object LireOu()
        {
            object gauche = LireEt();
            while (EstMot("OU", "OR"))
            {
                _pos++;
                bool g = EnBooleen(gauche);
                object droite = LireEt();
                gauche = g || EnBooleen(droite);
            }
            return gauche;
        }

        private object LireEt()
        {
            object gauche = LireNon();
            while (EstMot("ET", "AND"))
            {
                _pos++;
                bool g = EnBooleen(gauche);
                object droite = LireNon();
                gauche = g && EnBooleen(droite);
            }
            return gauche;
        }

        private object LireNon()
        {
            if (EstMot("NON", "NOT"))
            {
                _pos++;
                return !EnBooleen(LireNon());
            }
            return LireComparaison();
        }

        private object LireComparaison()
        {
            object gauche = LireAddition();
            while (Courant.Type == TypeJeton.Operateur &&
                   (Courant.Texte == "=" || Courant.Texte == "==" || Courant.Texte == "<>" || Courant.Texte == "!=" ||
                    Courant.Texte == "<" || Courant.Texte == ">" || Courant.Texte == "<=" || Courant.Texte == ">="))
            {
                string op = Courant.Texte; _pos++;
                object droite = LireAddition();
                int c = Comparer(gauche, droite);
                switch (op)
                {
                    case "=": case "==": gauche = c == 0; break;
                    case "<>": case "!=": gauche = c != 0; break;
                    case "<": gauche = c < 0; break;
                    case ">": gauche = c > 0; break;
                    case "<=": gauche = c <= 0; break;
                    default: gauche = c >= 0; break;
                }
            }
            return gauche;
        }

        private object LireAddition()
        {
            object gauche = LireMultiplication();
            while (EstOperateur("+") || EstOperateur("-") || EstOperateur("&"))
            {
                string op = Courant.Texte; _pos++;
                object droite = LireMultiplication();
                if (op == "&" || (op == "+" && (EstChaine(gauche) || EstChaine(droite))))
                    gauche = Formater(gauche) + Formater(droite);
                else if (op == "+")
                    gauche = EnNombre(gauche) + EnNombre(droite);
                else
                    gauche = EnNombre(gauche) - EnNombre(droite);
            }
            return gauche;
        }

        private object LireMultiplication()
        {
            object gauche = LireUnaire();
            while (EstOperateur("*") || EstOperateur("/") || EstOperateur("%") || EstMot("MOD", "MODULO", "DIV"))
            {
                string op = Courant.Texte.ToUpperInvariant(); _pos++;
                if (op == "MODULO") op = "MOD";
                double a = EnNombre(gauche);
                double b = EnNombre(LireUnaire());
                if (op != "*" && b == 0)
                    throw new Exception("Division par zéro.");
                switch (op)
                {
                    case "*": gauche = a * b; break;
                    case "/": gauche = a / b; break;
                    case "DIV": gauche = Math.Truncate(a / b); break;
                    default: gauche = a % b; break;      // MOD et %
                }
            }
            return gauche;
        }

        private object LireUnaire()
        {
            if (EstOperateur("-")) { _pos++; return -EnNombre(LireUnaire()); }
            if (EstOperateur("+")) { _pos++; return EnNombre(LireUnaire()); }
            return LirePuissance();
        }

        private object LirePuissance()
        {
            object baseValeur = LireAcces();
            if (EstOperateur("^"))
            {
                _pos++;
                double exposant = EnNombre(LireUnaire());   // associatif à droite : 2^3^2 = 2^9
                return Math.Pow(EnNombre(baseValeur), exposant);
            }
            return baseValeur;
        }

        // Accès aux cases de tableau et aux champs de structure : t[i], m[i, j], m[i][j], p.x
        private object LireAcces()
        {
            Jeton jeton = Courant;

            if (jeton.Type == TypeJeton.Identifiant && !EstMotReserve(jeton.Texte) && Suivant.Texte != "(")
            {
                _pos++;
                Variable variable = TrouverVariable(jeton.Texte);
                object valeur;

                if (EstOperateur("["))
                {
                    var indices = new List<int>();
                    while (EstOperateur("["))
                    {
                        _pos++;
                        indices.Add(LireIndice());
                        while (EstOperateur(",")) { _pos++; indices.Add(LireIndice()); }
                        Attendre("]");
                    }
                    valeur = LireCase(variable, indices);
                }
                else if (variable.TableauValeurs != null || variable.Tableau2DValeurs != null || variable.Tableau3DValeurs != null)
                {
                    throw new Exception($"'{variable.Nom}' est un tableau : précisez un indice, par exemple {variable.Nom}[0].");
                }
                else
                {
                    valeur = variable.Valeur;
                }

                while (EstOperateur("."))
                {
                    _pos++;
                    if (Courant.Type != TypeJeton.Identifiant) throw Erreur("nom de champ attendu après '.'");
                    string champ = Courant.Texte; _pos++;
                    if (!variable.ChampsStructure.ContainsKey(champ))
                        throw new Exception($"Champ '{champ}' inexistant dans '{variable.Nom}'.");
                    valeur = variable.ChampsStructure[champ];
                }
                return valeur ?? 0;
            }
            return LirePrimaire();
        }

        private int LireIndice()
        {
            double d = EnNombre(LireOu());
            if (Math.Abs(d - Math.Round(d)) > 1e-9)
                throw new Exception($"Indice de tableau non entier : {Formater(d)}.");
            return (int)Math.Round(d);
        }

        public static object LireCase(Variable v, List<int> indices)
        {
            int n = indices.Count;
            if (v.Tableau3DValeurs != null && n == 3) return v.GetValeurTableau3D(indices[0], indices[1], indices[2]);
            if (v.Tableau2DValeurs != null && n == 2) return v.GetValeurTableau2D(indices[0], indices[1]);
            if (v.TableauValeurs != null && n == 1) return v.GetValeurTableau(indices[0]);
            if (v.TableauValeurs == null && v.Tableau2DValeurs == null && v.Tableau3DValeurs == null)
            {
                if (v.Valeur is string s && n == 1)   // accès à un caractère d'une chaîne
                {
                    if (indices[0] < 0 || indices[0] >= s.Length)
                        throw new Exception($"Indice {indices[0]} hors limites pour la chaîne '{v.Nom}' (longueur {s.Length}).");
                    return s[indices[0]].ToString();
                }
                throw new Exception($"'{v.Nom}' n'est pas un tableau.");
            }
            int dims = v.Tableau3DValeurs != null ? 3 : v.Tableau2DValeurs != null ? 2 : 1;
            throw new Exception($"'{v.Nom}' est un tableau à {dims} dimension(s) : {dims} indice(s) attendu(s), {n} fourni(s).");
        }

        private object LirePrimaire()
        {
            Jeton jeton = Courant;
            switch (jeton.Type)
            {
                case TypeJeton.Nombre:
                    _pos++;
                    return double.Parse(jeton.Texte, CultureInfo.InvariantCulture);

                case TypeJeton.Chaine:
                    _pos++;
                    return jeton.Texte;

                case TypeJeton.Operateur when jeton.Texte == "(":
                    _pos++;
                    object v = LireOu();
                    Attendre(")");
                    return v;

                case TypeJeton.Identifiant:
                    string mot = jeton.Texte.ToUpperInvariant();
                    if (mot == "VRAI" || mot == "TRUE") { _pos++; return true; }
                    if (mot == "FAUX" || mot == "FALSE") { _pos++; return false; }
                    if (Suivant.Texte == "(")
                    {
                        _pos += 2;
                        var args = new List<object>();
                        if (!EstOperateur(")"))
                        {
                            args.Add(LireOu());
                            while (EstOperateur(",")) { _pos++; args.Add(LireOu()); }
                        }
                        Attendre(")");
                        return AppelerFonction(jeton.Texte, args.ToArray());
                    }
                    throw Erreur($"mot-clé '{jeton.Texte}' inattendu");

                case TypeJeton.Fin:
                    throw Erreur("expression incomplète");

                default:
                    throw Erreur($"symbole inattendu '{jeton.Texte}'");
            }
        }

        #endregion

        #region Fonctions

        private object AppelerFonction(string nom, object[] args)
        {
            var resultat = _appelerFonction?.Invoke(nom, args);
            if (resultat != null && resultat.Item1)
                return resultat.Item2;

            switch (nom.ToLowerInvariant())
            {
                case "racine": case "sqrt":
                    Arite(nom, args, 1);
                    double r = EnNombre(args[0]);
                    if (r < 0) throw new Exception("Racine d'un nombre négatif.");
                    return Math.Sqrt(r);
                case "absolu": case "abs": Arite(nom, args, 1); return Math.Abs(EnNombre(args[0]));
                case "puissance": case "pow": Arite(nom, args, 2); return Math.Pow(EnNombre(args[0]), EnNombre(args[1]));
                case "maximum": case "max": AriteMin(nom, args, 1); return args.Select(EnNombre).Max();
                case "minimum": case "min": AriteMin(nom, args, 1); return args.Select(EnNombre).Min();
                case "arrondi": case "round":
                    if (args.Length == 2)
                        return Math.Round(EnNombre(args[0]), (int)EnNombre(args[1]), MidpointRounding.AwayFromZero);
                    Arite(nom, args, 1);
                    return Math.Round(EnNombre(args[0]), MidpointRounding.AwayFromZero);
                case "ent": case "partieentiere": case "floor": Arite(nom, args, 1); return Math.Floor(EnNombre(args[0]));
                case "cos": Arite(nom, args, 1); return Math.Cos(EnNombre(args[0]));
                case "sin": Arite(nom, args, 1); return Math.Sin(EnNombre(args[0]));
                case "tan": Arite(nom, args, 1); return Math.Tan(EnNombre(args[0]));
                case "logarithme": case "log": case "ln":
                    Arite(nom, args, 1);
                    double l = EnNombre(args[0]);
                    if (l <= 0) throw new Exception("Logarithme d'un nombre négatif ou nul.");
                    return Math.Log(l);
                case "log10": Arite(nom, args, 1); return Math.Log10(EnNombre(args[0]));
                case "exponentielle": case "exp": Arite(nom, args, 1); return Math.Exp(EnNombre(args[0]));
                case "modulo": case "mod":
                    Arite(nom, args, 2);
                    double diviseur = EnNombre(args[1]);
                    if (diviseur == 0) throw new Exception("Division par zéro.");
                    return EnNombre(args[0]) % diviseur;
                case "alea": case "random":
                    if (args.Length == 0) return _alea.NextDouble();
                    Arite(nom, args, 1);
                    return (double)_alea.Next((int)EnNombre(args[0]));   // entier de 0 à n-1
                case "aleaentre": case "randombetween":
                    Arite(nom, args, 2);
                    return (double)_alea.Next((int)EnNombre(args[0]), (int)EnNombre(args[1]) + 1);
                case "longueur": case "length": case "len":
                    Arite(nom, args, 1); return (double)Formater(args[0]).Length;
                case "majuscule": case "upper": Arite(nom, args, 1); return Formater(args[0]).ToUpperInvariant();
                case "minuscule": case "lower": Arite(nom, args, 1); return Formater(args[0]).ToLowerInvariant();
                case "souschaine": case "substring":
                    Arite(nom, args, 3);
                    string texte = Formater(args[0]);
                    int debut = (int)EnNombre(args[1]), longueur = (int)EnNombre(args[2]);
                    if (debut < 0 || longueur < 0 || debut + longueur > texte.Length)
                        throw new Exception($"SousChaine : position {debut} et longueur {longueur} hors de la chaîne (longueur {texte.Length}).");
                    return texte.Substring(debut, longueur);
            }
            throw new Exception($"Fonction '{nom}' non définie.");
        }

        private static void Arite(string nom, object[] args, int attendu)
        {
            if (args.Length != attendu)
                throw new Exception($"{nom} attend {attendu} argument(s), {args.Length} fourni(s).");
        }

        private static void AriteMin(string nom, object[] args, int minimum)
        {
            if (args.Length < minimum)
                throw new Exception($"{nom} attend au moins {minimum} argument(s).");
        }

        #endregion

        #region Affichage

        /// <summary>Texte affiché pour une valeur (nombres au format invariant, booléens en Vrai/Faux).</summary>
        public static string Formater(object v, bool anglais = false)
        {
            if (v == null) return "";
            if (v is bool b) return anglais ? (b ? "True" : "False") : (b ? "Vrai" : "Faux");
            if (v is double d)
            {
                if (double.IsNaN(d)) return "NaN";
                double arrondi = Math.Round(d, 10);    // masque les artefacts du type 0.1 + 0.2
                return arrondi.ToString("0.##########", CultureInfo.InvariantCulture);
            }
            if (v is float f) return Formater((double)f, anglais);
            if (EstNombre(v)) return Convert.ToString(v, CultureInfo.InvariantCulture);
            return v.ToString();
        }

        #endregion

        #region Découpage en jetons

        private enum TypeJeton { Nombre, Chaine, Identifiant, Operateur, Fin }

        private sealed class Jeton
        {
            public TypeJeton Type;
            public string Texte;
            public int Position;
        }

        private Jeton Courant => _jetons[Math.Min(_pos, _jetons.Count - 1)];
        private Jeton Suivant => _jetons[Math.Min(_pos + 1, _jetons.Count - 1)];

        private bool EstOperateur(string op) => Courant.Type == TypeJeton.Operateur && Courant.Texte == op;

        private bool EstMot(params string[] mots) =>
            Courant.Type == TypeJeton.Identifiant &&
            mots.Any(m => string.Equals(m, Courant.Texte, StringComparison.OrdinalIgnoreCase));

        private static readonly HashSet<string> _motsReserves = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { "ET", "AND", "OU", "OR", "NON", "NOT", "MOD", "DIV", "VRAI", "FAUX", "TRUE", "FALSE" };

        private static bool EstMotReserve(string mot) => _motsReserves.Contains(mot);

        private Variable TrouverVariable(string nom)
        {
            var v = _trouverVariable(nom);
            if (v == null) throw new Exception($"Variable '{nom}' non déclarée.");
            return v;
        }

        private void Attendre(string op)
        {
            if (!EstOperateur(op))
                throw Erreur(Courant.Type == TypeJeton.Fin ? $"'{op}' manquant" : $"'{op}' attendu au lieu de '{Courant.Texte}'");
            _pos++;
        }

        private Exception Erreur(string message) =>
            new Exception($"Expression invalide « {_source.Trim()} » : {message}.");

        private static List<Jeton> Decouper(string s)
        {
            var jetons = new List<Jeton>();
            int i = 0;
            while (i < s.Length)
            {
                char c = s[i];
                if (char.IsWhiteSpace(c)) { i++; continue; }

                int debut = i;
                if (char.IsDigit(c) || (c == '.' && i + 1 < s.Length && char.IsDigit(s[i + 1])))
                {
                    while (i < s.Length && char.IsDigit(s[i])) i++;
                    if (i < s.Length - 1 && s[i] == '.' && char.IsDigit(s[i + 1]))
                    {
                        i++;
                        while (i < s.Length && char.IsDigit(s[i])) i++;
                    }
                    if (i < s.Length && (s[i] == 'e' || s[i] == 'E') && i + 1 < s.Length &&
                        (char.IsDigit(s[i + 1]) || ((s[i + 1] == '+' || s[i + 1] == '-') && i + 2 < s.Length && char.IsDigit(s[i + 2]))))
                    {
                        i += 2;
                        while (i < s.Length && char.IsDigit(s[i])) i++;
                    }
                    jetons.Add(new Jeton { Type = TypeJeton.Nombre, Texte = s.Substring(debut, i - debut), Position = debut });
                    continue;
                }

                if (c == '"' || c == '«' || c == '“')
                {
                    char fin = c == '"' ? '"' : c == '«' ? '»' : '”';
                    var sb = new StringBuilder();
                    i++;
                    while (i < s.Length && s[i] != fin)
                    {
                        if (s[i] == '\\' && i + 1 < s.Length && (s[i + 1] == '"' || s[i + 1] == '\\')) i++;
                        sb.Append(s[i]);
                        i++;
                    }
                    if (i >= s.Length)
                        throw new Exception($"Expression invalide « {s.Trim()} » : guillemet fermant manquant.");
                    i++;
                    jetons.Add(new Jeton { Type = TypeJeton.Chaine, Texte = sb.ToString(), Position = debut });
                    continue;
                }

                if (char.IsLetter(c) || c == '_')
                {
                    while (i < s.Length && (char.IsLetterOrDigit(s[i]) || s[i] == '_')) i++;
                    jetons.Add(new Jeton { Type = TypeJeton.Identifiant, Texte = s.Substring(debut, i - debut), Position = debut });
                    continue;
                }

                string deux = i + 1 < s.Length ? s.Substring(i, 2) : null;
                if (deux == "<=" || deux == ">=" || deux == "<>" || deux == "!=" || deux == "==")
                {
                    jetons.Add(new Jeton { Type = TypeJeton.Operateur, Texte = deux, Position = i });
                    i += 2;
                    continue;
                }

                string op;
                switch (c)
                {
                    case '≤': op = "<="; break;
                    case '≥': op = ">="; break;
                    case '≠': op = "<>"; break;
                    case '×': op = "*"; break;
                    case '÷': op = "/"; break;
                    default:
                        if ("+-*/%^()[],.<>=&".IndexOf(c) < 0)
                            throw new Exception($"Expression invalide « {s.Trim()} » : caractère '{c}' non reconnu.");
                        op = c.ToString();
                        break;
                }
                jetons.Add(new Jeton { Type = TypeJeton.Operateur, Texte = op, Position = i });
                i++;
            }
            jetons.Add(new Jeton { Type = TypeJeton.Fin, Texte = "fin de l'expression", Position = s.Length });
            return jetons;
        }

        #endregion
    }
}

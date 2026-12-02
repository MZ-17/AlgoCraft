using System;
using System.Collections.Generic;
using System.Linq;
using AlgoCraft.Core.Semantique;
using AlgoCraft.Core.Syntaxe;

namespace AlgoCraft.Core.Generation
{
    /// <summary>
    /// Fonctions intégrées traduites par une fonction d'aide écrite dans le langage cible (version 4.12) :
    /// arithmétique (Pgcd, Ppcm, EstPremier, Factorielle), probabilités (lois binomiale et normale, comme
    /// AlgoBox) et statistiques sur une partie d'un tableau (Somme, Moyenne, Médiane, Quartiles…).
    /// Le code de chaque aide est le même algorithme que celui de l'interpréteur : les résultats concordent.
    /// </summary>
    internal static class Bibliotheque
    {
        public enum Langue { Python, C, Cpp, CSharp, Java, JavaScript }

        /// <summary>Fonctions traduites par une aide (les autres le sont directement par chaque générateur).</summary>
        public static readonly HashSet<string> Fonctions = new HashSet<string>
        {
            "Pgcd", "Ppcm", "EstPremier", "Factorielle", "CoeffBinomial", "LoiBinomiale",
            "LoiNormaleCR", "LoiNormale", "InverseLoiNormaleCR", "InverseLoiNormale",
            "Somme", "Moyenne", "Variance", "EcartType", "Mediane", "Quartile1", "Quartile3",
            "Quartile1Bis", "Quartile3Bis", "MinTableau", "MaxTableau", "PosMin", "PosMax",
        };

        /// <summary>Fonctions dont le premier argument est un tableau (suivi des indices de début et de fin).</summary>
        public static readonly HashSet<string> SurTableau = new HashSet<string>
        {
            "Somme", "Moyenne", "Variance", "EcartType", "Mediane", "Quartile1", "Quartile3",
            "Quartile1Bis", "Quartile3Bis", "MinTableau", "MaxTableau", "PosMin", "PosMax",
        };

        private static readonly Dictionary<string, string[]> Dependances = new Dictionary<string, string[]>
        {
            ["Ppcm"] = new[] { "Pgcd" },
            ["LoiBinomiale"] = new[] { "CoeffBinomial" },
            ["LoiNormale"] = new[] { "LoiNormaleCR" },
            ["InverseLoiNormaleCR"] = new[] { "LoiNormaleCR" },
            ["InverseLoiNormale"] = new[] { "InverseLoiNormaleCR", "LoiNormaleCR" },
            ["Moyenne"] = new[] { "Somme" },
            ["Variance"] = new[] { "Moyenne", "Somme" },
            ["EcartType"] = new[] { "Variance", "Moyenne", "Somme" },
            ["Mediane"] = new[] { "trier", "mediane_liste" },
            ["Quartile1"] = new[] { "trier", "mediane_liste" },
            ["Quartile3"] = new[] { "trier", "mediane_liste" },
            ["Quartile1Bis"] = new[] { "trier" },
            ["Quartile3Bis"] = new[] { "trier" },
        };

        private static readonly Dictionary<string, string> Snake = new Dictionary<string, string>
        {
            ["Pgcd"] = "pgcd", ["Ppcm"] = "ppcm", ["EstPremier"] = "est_premier", ["Factorielle"] = "factorielle",
            ["CoeffBinomial"] = "coeff_binomial", ["LoiBinomiale"] = "loi_binomiale", ["LoiNormaleCR"] = "loi_normale_cr",
            ["LoiNormale"] = "loi_normale", ["InverseLoiNormaleCR"] = "inverse_loi_normale_cr", ["InverseLoiNormale"] = "inverse_loi_normale",
            ["Somme"] = "somme", ["Moyenne"] = "moyenne", ["Variance"] = "variance", ["EcartType"] = "ecart_type",
            ["Mediane"] = "mediane", ["Quartile1"] = "quartile1", ["Quartile3"] = "quartile3",
            ["Quartile1Bis"] = "quartile1_bis", ["Quartile3Bis"] = "quartile3_bis",
            ["MinTableau"] = "min_tableau", ["MaxTableau"] = "max_tableau", ["PosMin"] = "pos_min", ["PosMax"] = "pos_max",
            ["trier"] = "trier", ["mediane_liste"] = "mediane_liste",
        };

        /// <summary>Nom de l'aide dans le langage cible ; en C, suffixe _e / _r selon le type des cases du tableau.</summary>
        public static string Nom(Langue l, string fonction, bool casesEntieres = false)
        {
            string s = Snake[fonction];
            switch (l)
            {
                case Langue.Python: case Langue.Cpp: return "algo_" + s;
                case Langue.C: return "algo_" + s + (SurTableau.Contains(fonction) || fonction == "trier" ? (casesEntieres ? "_e" : "_r") : "");
                default:
                    return "algo" + string.Concat(s.Split('_').Select(p => p.Length == 0 ? p : char.ToUpperInvariant(p[0]) + p.Substring(1)))
                        .Replace("Cr", "CR");
            }
        }

        /// <summary>Appel de l'aide ; note dans <paramref name="utilisees"/> l'aide (et le type des cases, pour le C, le C# et le Java).</summary>
        public static string Appel(Langue l, AppelExpr a, IList<string> arguments, ISet<string> utilisees)
        {
            string f = a.Integree.Nom;
            bool entieres = SurTableau.Contains(f) && a.Arguments[0].Type?.Element?.Genre == GenreType.Entier;
            Noter(f, entieres, utilisees);
            return $"{Nom(l, f, entieres)}({string.Join(", ", arguments)})";
        }

        private static void Noter(string f, bool entieres, ISet<string> utilisees)
        {
            utilisees.Add(SurTableau.Contains(f) || f == "trier" ? f + (entieres ? ":e" : ":r") : f);
            if (f == "trier") utilisees.Add("comparer");
            if (Dependances.TryGetValue(f, out var deps))
                foreach (var d in deps) Noter(d, entieres, utilisees);
        }

        /// <summary>Vrai si une aide de la bibliothèque est utilisée.</summary>
        public static bool Utilise(ISet<string> utilisees) => utilisees.Count > 0;

        /// <summary>Code des aides utilisées, dans un ordre où chacune est définie après celles qu'elle appelle.</summary>
        public static IEnumerable<string> Code(Langue l, ISet<string> utilisees)
        {
            if (utilisees.Count == 0) yield break;
            var ordre = new[]
            {
                "Pgcd", "Ppcm", "EstPremier", "Factorielle", "CoeffBinomial", "LoiBinomiale",
                "LoiNormaleCR", "LoiNormale", "InverseLoiNormaleCR", "InverseLoiNormale",
                "Somme", "Moyenne", "Variance", "EcartType", "MinTableau", "MaxTableau", "PosMin", "PosMax",
                "comparer", "trier", "mediane_liste", "Mediane", "Quartile1", "Quartile3", "Quartile1Bis", "Quartile3Bis",
            };
            yield return Commentaire(l, "Fonctions mathématiques d'AlgoCraft (mêmes calculs que l'interpréteur)");
            foreach (var f in ordre)
            {
                var variantes = new List<bool>();
                if (SurTableau.Contains(f) || f == "trier")
                {
                    if (utilisees.Contains(f + ":r")) variantes.Add(false);
                    if (utilisees.Contains(f + ":e")) variantes.Add(true);
                    // Langages sans surcharge par type (Python, JavaScript) et C++ (modèles) : une seule version
                    if (variantes.Count > 1 && l is Langue.Python or Langue.JavaScript or Langue.Cpp) variantes.RemoveAt(1);
                }
                else if (utilisees.Contains(f))
                    variantes.Add(false);
                foreach (var entier in variantes)
                    foreach (var ligne in Aide(l, f, entier).Split('\n')) yield return ligne.TrimEnd('\r');
            }
        }

        private static string Commentaire(Langue l, string texte) => l == Langue.Python ? "# " + texte : "// " + texte;

        // ══════════════════════════════════════════════════════════════════
        // Code des aides, par langage
        // ══════════════════════════════════════════════════════════════════

        private static string Aide(Langue l, string f, bool entier) => l switch
        {
            Langue.Python => Python(f),
            Langue.C => C(f, entier),
            Langue.Cpp => Cpp(f),
            Langue.CSharp => CSharp(f, entier),
            Langue.Java => Java(f, entier),
            _ => JavaScript(f),
        };

        // Constantes partagées : loi normale (algorithme de Hart, précision ~1e-14) et sa réciproque (Acklam + un pas de Newton)
        private const string HartN = "0.0352624965998911, 0.700383064443688, 6.37396220353165, 33.912866078383, 112.079291497871, 221.213596169931, 220.206867912376";
        private const string HartD = "0.0883883476483184, 1.75566716318264, 16.064177579207, 86.7807322029461, 296.564248779674, 637.333633378831, 793.826512519948, 440.413735824752";

        private static string Python(string f) => f switch
        {
            "Pgcd" => """
                def algo_pgcd(a, b):
                    a, b = abs(a), abs(b)
                    while b != 0:
                        a, b = b, a % b
                    return a

                """,
            "Ppcm" => """
                def algo_ppcm(a, b):
                    return 0 if a == 0 or b == 0 else abs(a // algo_pgcd(a, b) * b)

                """,
            "EstPremier" => """
                def algo_est_premier(n):
                    if n < 2:
                        return False
                    d = 2
                    while d * d <= n:
                        if n % d == 0:
                            return False
                        d += 1
                    return True

                """,
            "Factorielle" => """
                def algo_factorielle(n):
                    r = 1.0
                    for k in range(2, n + 1):
                        r *= k
                    return r

                """,
            "CoeffBinomial" => """
                def algo_coeff_binomial(n, k):
                    if k < 0 or k > n:
                        return 0.0
                    r = 1.0
                    for i in range(1, k + 1):
                        r = r * (n - k + i) / i
                    return float(math.floor(r + 0.5))

                """,
            "LoiBinomiale" => """
                def algo_loi_binomiale(n, p, k):
                    return algo_coeff_binomial(n, k) * p ** k * (1 - p) ** (n - k)

                """,
            "LoiNormaleCR" => $$"""
                def algo_loi_normale_cr(x):
                    z = abs(x)
                    if z > 37:
                        c = 0.0
                    else:
                        e = math.exp(-z * z / 2)
                        if z < 7.07106781186547:
                            num = 0.0
                            for a in ({{HartN}}):
                                num = num * z + a
                            den = 0.0
                            for b in ({{HartD}}):
                                den = den * z + b
                            c = e * num / den
                        else:
                            b = z + 0.65
                            for k in (4, 3, 2, 1):
                                b = z + k / b
                            c = e / b / 2.506628274631
                    return 1 - c if x > 0 else c

                """,
            "LoiNormale" => """
                def algo_loi_normale(esperance, ecart, x):
                    return algo_loi_normale_cr((x - esperance) / ecart)

                """,
            "InverseLoiNormaleCR" => """
                def algo_inverse_loi_normale_cr(p):
                    a = (-39.69683028665376, 220.9460984245205, -275.9285104469687, 138.3577518672690, -30.66479806614716, 2.506628277459239)
                    b = (-54.47609879822406, 161.5858368580409, -155.6989798598866, 66.80131188771972, -13.28068155288572)
                    c = (-0.007784894002430293, -0.3223964580411365, -2.400758277161838, -2.549732539343734, 4.374664141464968, 2.938163982698783)
                    d = (0.007784695709041462, 0.3224671290700398, 2.445134137142996, 3.754408661907416)
                    if p < 0.02425 or p > 1 - 0.02425:
                        q = math.sqrt(-2 * math.log(p if p < 0.5 else 1 - p))
                        x = (((((c[0] * q + c[1]) * q + c[2]) * q + c[3]) * q + c[4]) * q + c[5]) / ((((d[0] * q + d[1]) * q + d[2]) * q + d[3]) * q + 1)
                        if p > 0.5:
                            x = -x
                    else:
                        q = p - 0.5
                        r = q * q
                        x = (((((a[0] * r + a[1]) * r + a[2]) * r + a[3]) * r + a[4]) * r + a[5]) * q / (((((b[0] * r + b[1]) * r + b[2]) * r + b[3]) * r + b[4]) * r + 1)
                    e = algo_loi_normale_cr(x) - p
                    u = e * 2.5066282746310002 * math.exp(x * x / 2)
                    return x - u / (1 + x * u / 2)

                """,
            "InverseLoiNormale" => """
                def algo_inverse_loi_normale(esperance, ecart, p):
                    return esperance + ecart * algo_inverse_loi_normale_cr(p)

                """,
            "Somme" => """
                def algo_somme(t, debut, fin):
                    return sum(t[debut:fin + 1])

                """,
            "Moyenne" => """
                def algo_moyenne(t, debut, fin):
                    return algo_somme(t, debut, fin) / (fin - debut + 1)

                """,
            "Variance" => """
                def algo_variance(t, debut, fin):
                    m = algo_moyenne(t, debut, fin)
                    return sum((x - m) * (x - m) for x in t[debut:fin + 1]) / (fin - debut + 1)

                """,
            "EcartType" => """
                def algo_ecart_type(t, debut, fin):
                    return math.sqrt(algo_variance(t, debut, fin))

                """,
            "MinTableau" => """
                def algo_min_tableau(t, debut, fin):
                    return min(t[debut:fin + 1])

                """,
            "MaxTableau" => """
                def algo_max_tableau(t, debut, fin):
                    return max(t[debut:fin + 1])

                """,
            "PosMin" => """
                def algo_pos_min(t, debut, fin):
                    k = debut
                    for i in range(debut + 1, fin + 1):
                        if t[i] < t[k]:
                            k = i
                    return k

                """,
            "PosMax" => """
                def algo_pos_max(t, debut, fin):
                    k = debut
                    for i in range(debut + 1, fin + 1):
                        if t[i] > t[k]:
                            k = i
                    return k

                """,
            "trier" => """
                def algo_trier(t, debut, fin):
                    return sorted(float(x) for x in t[debut:fin + 1])

                """,
            "mediane_liste" => """
                def algo_mediane_liste(s):
                    n = len(s)
                    return s[n // 2] if n % 2 == 1 else (s[n // 2 - 1] + s[n // 2]) / 2

                """,
            "Mediane" => """
                def algo_mediane(t, debut, fin):
                    return algo_mediane_liste(algo_trier(t, debut, fin))

                """,
            "Quartile1" => """
                def algo_quartile1(t, debut, fin):
                    s = algo_trier(t, debut, fin)
                    return algo_mediane_liste(s[:len(s) // 2] or s)

                """,
            "Quartile3" => """
                def algo_quartile3(t, debut, fin):
                    s = algo_trier(t, debut, fin)
                    return algo_mediane_liste(s[(len(s) + 1) // 2:] or s)

                """,
            "Quartile1Bis" => """
                def algo_quartile1_bis(t, debut, fin):
                    s = algo_trier(t, debut, fin)
                    return s[(len(s) + 3) // 4 - 1]

                """,
            "Quartile3Bis" => """
                def algo_quartile3_bis(t, debut, fin):
                    s = algo_trier(t, debut, fin)
                    return s[(3 * len(s) + 3) // 4 - 1]

                """,
            _ => "",
        };

        /// <summary>C, C#, Java : même code « à accolades », avec le type des cases à remplacer.</summary>
        private static string Accolades(string f, Langue l, bool entier)
        {
            // Mots propres au langage
            string T = entier ? "int" : "double";
            string tab = l == Langue.C ? $"const {T} *t" : $"{T}[] t";
            string tabR = l == Langue.C ? "const double *s" : "double[] s";
            const string st = "static ";
            string bo = l == Langue.Java ? "boolean" : "bool";
            string abs = l switch { Langue.C => "abs", Langue.CSharp => "Math.Abs", _ => "Math.abs" };
            string M(string fn) => l switch
            {
                Langue.C => fn,
                Langue.CSharp => "Math." + char.ToUpperInvariant(fn[0]) + fn.Substring(1),
                _ => "Math." + fn,
            };
            string rond = l switch { Langue.C => "floor", Langue.CSharp => "Math.Floor", _ => "Math.floor" };
            string N(string fonction) => Nom(l, fonction, entier);
            string NR(string fonction) => Nom(l, fonction, false);
            switch (f)
            {
                case "Pgcd":
                    return $$"""
                        {{st}}int {{N("Pgcd")}}(int a, int b) {
                            a = {{abs}}(a); b = {{abs}}(b);
                            while (b != 0) { int r = a % b; a = b; b = r; }
                            return a;
                        }

                        """;
                case "Ppcm":
                    return $$"""
                        {{st}}int {{N("Ppcm")}}(int a, int b) {
                            if (a == 0 || b == 0) return 0;
                            return {{abs}}(a / {{N("Pgcd")}}(a, b) * b);
                        }

                        """;
                case "EstPremier":
                    return $$"""
                        {{st}}{{bo}} {{N("EstPremier")}}(int n) {
                            if (n < 2) return false;
                            for (int d = 2; (long) d * d <= n; d++) if (n % d == 0) return false;
                            return true;
                        }

                        """;
                case "Factorielle":
                    return $$"""
                        {{st}}double {{N("Factorielle")}}(int n) {
                            double r = 1;
                            for (int k = 2; k <= n; k++) r *= k;
                            return r;
                        }

                        """;
                case "CoeffBinomial":
                    return $$"""
                        {{st}}double {{N("CoeffBinomial")}}(int n, int k) {
                            if (k < 0 || k > n) return 0;
                            double r = 1;
                            for (int i = 1; i <= k; i++) r = r * (n - k + i) / i;
                            return {{rond}}(r + 0.5);
                        }

                        """;
                case "LoiBinomiale":
                    return $$"""
                        {{st}}double {{N("LoiBinomiale")}}(int n, double p, int k) {
                            return {{N("CoeffBinomial")}}(n, k) * {{M("pow")}}(p, k) * {{M("pow")}}(1 - p, n - k);
                        }

                        """;
                case "LoiNormaleCR":
                {
                    string decl = l == Langue.C ? "const double" : l == Langue.Java ? "final double[]" : "double[]";
                    string an = l == Langue.C ? $"an[] = {{ {HartN} }}" : l == Langue.Java ? $"an = {{ {HartN} }}" : $"an = {{ {HartN} }}";
                    string ad = l == Langue.C ? $"ad[] = {{ {HartD} }}" : l == Langue.Java ? $"ad = {{ {HartD} }}" : $"ad = {{ {HartD} }}";
                    string fabs = l == Langue.C ? "fabs" : l == Langue.CSharp ? "Math.Abs" : "Math.abs";
                    return $$"""
                        /* Loi normale centrée réduite : P(X < x) (algorithme de Hart) */
                        {{st}}double {{N("LoiNormaleCR")}}(double x) {
                            {{decl}} {{an}};
                            {{decl}} {{ad}};
                            double z = {{fabs}}(x), c;
                            if (z > 37) c = 0;
                            else {
                                double e = {{M("exp")}}(-z * z / 2);
                                if (z < 7.07106781186547) {
                                    double num = 0, den = 0;
                                    for (int i = 0; i < 7; i++) num = num * z + an[i];
                                    for (int i = 0; i < 8; i++) den = den * z + ad[i];
                                    c = e * num / den;
                                } else {
                                    double b = z + 0.65;
                                    for (int k = 4; k >= 1; k--) b = z + k / b;
                                    c = e / b / 2.506628274631;
                                }
                            }
                            return x > 0 ? 1 - c : c;
                        }

                        """;
                }
                case "LoiNormale":
                    return $$"""
                        {{st}}double {{N("LoiNormale")}}(double esperance, double ecart, double x) {
                            return {{N("LoiNormaleCR")}}((x - esperance) / ecart);
                        }

                        """;
                case "InverseLoiNormaleCR":
                {
                    string decl = l == Langue.C ? "const double" : l == Langue.Java ? "final double[]" : "double[]";
                    string arr(string n) => l == Langue.C ? n + "[]" : n;
                    return $$"""
                        /* Réciproque de la loi normale centrée réduite (algorithme d'Acklam, affiné par un pas de Newton) */
                        {{st}}double {{N("InverseLoiNormaleCR")}}(double p) {
                            {{decl}} {{arr("a")}} = { -39.69683028665376, 220.9460984245205, -275.9285104469687, 138.3577518672690, -30.66479806614716, 2.506628277459239 };
                            {{decl}} {{arr("b")}} = { -54.47609879822406, 161.5858368580409, -155.6989798598866, 66.80131188771972, -13.28068155288572 };
                            {{decl}} {{arr("c")}} = { -0.007784894002430293, -0.3223964580411365, -2.400758277161838, -2.549732539343734, 4.374664141464968, 2.938163982698783 };
                            {{decl}} {{arr("d")}} = { 0.007784695709041462, 0.3224671290700398, 2.445134137142996, 3.754408661907416 };
                            double x;
                            if (p < 0.02425 || p > 1 - 0.02425) {
                                double q = {{M("sqrt")}}(-2 * {{M("log")}}(p < 0.5 ? p : 1 - p));
                                x = (((((c[0] * q + c[1]) * q + c[2]) * q + c[3]) * q + c[4]) * q + c[5]) / ((((d[0] * q + d[1]) * q + d[2]) * q + d[3]) * q + 1);
                                if (p > 0.5) x = -x;
                            } else {
                                double q = p - 0.5, r = q * q;
                                x = (((((a[0] * r + a[1]) * r + a[2]) * r + a[3]) * r + a[4]) * r + a[5]) * q / (((((b[0] * r + b[1]) * r + b[2]) * r + b[3]) * r + b[4]) * r + 1);
                            }
                            double e = {{N("LoiNormaleCR")}}(x) - p;
                            double u = e * 2.5066282746310002 * {{M("exp")}}(x * x / 2);
                            return x - u / (1 + x * u / 2);
                        }

                        """;
                }
                case "InverseLoiNormale":
                    return $$"""
                        {{st}}double {{N("InverseLoiNormale")}}(double esperance, double ecart, double p) {
                            return esperance + ecart * {{N("InverseLoiNormaleCR")}}(p);
                        }

                        """;
                case "Somme":
                    return $$"""
                        {{st}}{{T}} {{N("Somme")}}({{tab}}, int debut, int fin) {
                            {{T}} s = 0;
                            for (int i = debut; i <= fin; i++) s += t[i];
                            return s;
                        }

                        """;
                case "Moyenne":
                    return $$"""
                        {{st}}double {{N("Moyenne")}}({{tab}}, int debut, int fin) {
                            return (double) {{N("Somme")}}(t, debut, fin) / (fin - debut + 1);
                        }

                        """;
                case "Variance":
                    return $$"""
                        {{st}}double {{N("Variance")}}({{tab}}, int debut, int fin) {
                            double m = {{N("Moyenne")}}(t, debut, fin), v = 0;
                            for (int i = debut; i <= fin; i++) v += (t[i] - m) * (t[i] - m);
                            return v / (fin - debut + 1);
                        }

                        """;
                case "EcartType":
                    return $$"""
                        {{st}}double {{N("EcartType")}}({{tab}}, int debut, int fin) {
                            return {{M("sqrt")}}({{N("Variance")}}(t, debut, fin));
                        }

                        """;
                case "MinTableau":
                case "MaxTableau":
                {
                    string op = f == "MinTableau" ? "<" : ">";
                    return $$"""
                        {{st}}{{T}} {{N(f)}}({{tab}}, int debut, int fin) {
                            {{T}} m = t[debut];
                            for (int i = debut + 1; i <= fin; i++) if (t[i] {{op}} m) m = t[i];
                            return m;
                        }

                        """;
                }
                case "PosMin":
                case "PosMax":
                {
                    string op = f == "PosMin" ? "<" : ">";
                    return $$"""
                        {{st}}int {{N(f)}}({{tab}}, int debut, int fin) {
                            int k = debut;
                            for (int i = debut + 1; i <= fin; i++) if (t[i] {{op}} t[k]) k = i;
                            return k;
                        }

                        """;
                }
                case "comparer":
                    return l == Langue.C
                        ? "static int algo_comparer(const void *a, const void *b) { double x = *(const double *) a, y = *(const double *) b; return (x > y) - (x < y); }\n"
                        : "";
                case "trier":
                    if (l == Langue.C)
                        return $$"""
                            /* Copie triée (en réels) des cases debut à fin ; à libérer avec free */
                            static double *{{N("trier")}}({{tab}}, int debut, int fin) {
                                int n = fin - debut + 1;
                                double *s = malloc(n * sizeof(double));
                                for (int i = 0; i < n; i++) s[i] = t[debut + i];
                                qsort(s, n, sizeof(double), algo_comparer);
                                return s;
                            }

                            """;
                    if (l == Langue.CSharp)
                        return $$"""
                            static double[] algoTrier({{tab}}, int debut, int fin) {
                                double[] s = new double[fin - debut + 1];
                                for (int i = 0; i < s.Length; i++) s[i] = t[debut + i];
                                Array.Sort(s);
                                return s;
                            }

                            """;
                    return $$"""
                        static double[] algoTrier({{tab}}, int debut, int fin) {
                            double[] s = new double[fin - debut + 1];
                            for (int i = 0; i < s.length; i++) s[i] = t[debut + i];
                            java.util.Arrays.sort(s);
                            return s;
                        }

                        """;
                case "mediane_liste":
                    return $$"""
                        /* Médiane des n valeurs triées s[debut], s[debut + 1]… */
                        {{st}}double {{NR("mediane_liste")}}({{tabR}}, int debut, int n) {
                            return n % 2 == 1 ? s[debut + n / 2] : (s[debut + n / 2 - 1] + s[debut + n / 2]) / 2;
                        }

                        """;
                default:
                {
                    // Médiane et quartiles : sur une copie triée
                    string corps = f switch
                    {
                        "Mediane" => $"{NR("mediane_liste")}(s, 0, n)",
                        "Quartile1" => $"n / 2 > 0 ? {NR("mediane_liste")}(s, 0, n / 2) : s[0]",
                        "Quartile3" => $"n - (n + 1) / 2 > 0 ? {NR("mediane_liste")}(s, (n + 1) / 2, n - (n + 1) / 2) : s[0]",
                        "Quartile1Bis" => "s[(n + 3) / 4 - 1]",
                        "Quartile3Bis" => "s[(3 * n + 3) / 4 - 1]",
                        _ => "0",
                    };
                    string trier = l == Langue.C ? $"double *s = {N("trier")}(t, debut, fin);" : $"double[] s = algoTrier(t, debut, fin);";
                    string liberer = l == Langue.C ? " free(s);" : "";
                    return $$"""
                        {{st}}double {{N(f)}}({{tab}}, int debut, int fin) {
                            int n = fin - debut + 1;
                            {{trier}}
                            double r = {{corps}};{{liberer}}
                            return r;
                        }

                        """;
                }
            }
        }

        private static string C(string f, bool entier) => Accolades(f, Langue.C, entier);
        private static string CSharp(string f, bool entier) => Accolades(f, Langue.CSharp, entier);
        private static string Java(string f, bool entier) => Accolades(f, Langue.Java, entier);

        private static string Cpp(string f)
        {
            switch (f)
            {
                case "Pgcd": return "int algo_pgcd(int a, int b) { a = abs(a); b = abs(b); while (b != 0) { int r = a % b; a = b; b = r; } return a; }\n";
                case "Ppcm": return "int algo_ppcm(int a, int b) { return a == 0 || b == 0 ? 0 : abs(a / algo_pgcd(a, b) * b); }\n";
                case "EstPremier": return "bool algo_est_premier(int n) { if (n < 2) return false; for (int d = 2; (long long) d * d <= n; d++) if (n % d == 0) return false; return true; }\n";
                case "Factorielle": return "double algo_factorielle(int n) { double r = 1; for (int k = 2; k <= n; k++) r *= k; return r; }\n";
                case "CoeffBinomial": return "double algo_coeff_binomial(int n, int k) { if (k < 0 || k > n) return 0; double r = 1; for (int i = 1; i <= k; i++) r = r * (n - k + i) / i; return floor(r + 0.5); }\n";
                case "LoiBinomiale": return "double algo_loi_binomiale(int n, double p, int k) { return algo_coeff_binomial(n, k) * pow(p, k) * pow(1 - p, n - k); }\n";
                case "LoiNormaleCR":
                    return $$"""
                        // Loi normale centrée réduite : P(X < x) (algorithme de Hart)
                        double algo_loi_normale_cr(double x) {
                            const double an[] = { {{HartN}} };
                            const double ad[] = { {{HartD}} };
                            double z = fabs(x), c;
                            if (z > 37) c = 0;
                            else {
                                double e = exp(-z * z / 2);
                                if (z < 7.07106781186547) {
                                    double num = 0, den = 0;
                                    for (int i = 0; i < 7; i++) num = num * z + an[i];
                                    for (int i = 0; i < 8; i++) den = den * z + ad[i];
                                    c = e * num / den;
                                } else {
                                    double b = z + 0.65;
                                    for (int k = 4; k >= 1; k--) b = z + k / b;
                                    c = e / b / 2.506628274631;
                                }
                            }
                            return x > 0 ? 1 - c : c;
                        }

                        """;
                case "LoiNormale": return "double algo_loi_normale(double esperance, double ecart, double x) { return algo_loi_normale_cr((x - esperance) / ecart); }\n";
                case "InverseLoiNormaleCR":
                    return """
                        // Réciproque de la loi normale centrée réduite (algorithme d'Acklam, affiné par un pas de Newton)
                        double algo_inverse_loi_normale_cr(double p) {
                            const double a[] = { -39.69683028665376, 220.9460984245205, -275.9285104469687, 138.3577518672690, -30.66479806614716, 2.506628277459239 };
                            const double b[] = { -54.47609879822406, 161.5858368580409, -155.6989798598866, 66.80131188771972, -13.28068155288572 };
                            const double c[] = { -0.007784894002430293, -0.3223964580411365, -2.400758277161838, -2.549732539343734, 4.374664141464968, 2.938163982698783 };
                            const double d[] = { 0.007784695709041462, 0.3224671290700398, 2.445134137142996, 3.754408661907416 };
                            double x;
                            if (p < 0.02425 || p > 1 - 0.02425) {
                                double q = sqrt(-2 * log(p < 0.5 ? p : 1 - p));
                                x = (((((c[0] * q + c[1]) * q + c[2]) * q + c[3]) * q + c[4]) * q + c[5]) / ((((d[0] * q + d[1]) * q + d[2]) * q + d[3]) * q + 1);
                                if (p > 0.5) x = -x;
                            } else {
                                double q = p - 0.5, r = q * q;
                                x = (((((a[0] * r + a[1]) * r + a[2]) * r + a[3]) * r + a[4]) * r + a[5]) * q / (((((b[0] * r + b[1]) * r + b[2]) * r + b[3]) * r + b[4]) * r + 1);
                            }
                            double e = algo_loi_normale_cr(x) - p;
                            double u = e * 2.5066282746310002 * exp(x * x / 2);
                            return x - u / (1 + x * u / 2);
                        }

                        """;
                case "InverseLoiNormale": return "double algo_inverse_loi_normale(double esperance, double ecart, double p) { return esperance + ecart * algo_inverse_loi_normale_cr(p); }\n";
                case "Somme": return "template <class T> T algo_somme(const vector<T>& t, int debut, int fin) { T s = 0; for (int i = debut; i <= fin; i++) s += t[i]; return s; }\n";
                case "Moyenne": return "template <class T> double algo_moyenne(const vector<T>& t, int debut, int fin) { return (double) algo_somme(t, debut, fin) / (fin - debut + 1); }\n";
                case "Variance": return "template <class T> double algo_variance(const vector<T>& t, int debut, int fin) { double m = algo_moyenne(t, debut, fin), v = 0; for (int i = debut; i <= fin; i++) v += (t[i] - m) * (t[i] - m); return v / (fin - debut + 1); }\n";
                case "EcartType": return "template <class T> double algo_ecart_type(const vector<T>& t, int debut, int fin) { return sqrt(algo_variance(t, debut, fin)); }\n";
                case "MinTableau": return "template <class T> T algo_min_tableau(const vector<T>& t, int debut, int fin) { T m = t[debut]; for (int i = debut + 1; i <= fin; i++) if (t[i] < m) m = t[i]; return m; }\n";
                case "MaxTableau": return "template <class T> T algo_max_tableau(const vector<T>& t, int debut, int fin) { T m = t[debut]; for (int i = debut + 1; i <= fin; i++) if (t[i] > m) m = t[i]; return m; }\n";
                case "PosMin": return "template <class T> int algo_pos_min(const vector<T>& t, int debut, int fin) { int k = debut; for (int i = debut + 1; i <= fin; i++) if (t[i] < t[k]) k = i; return k; }\n";
                case "PosMax": return "template <class T> int algo_pos_max(const vector<T>& t, int debut, int fin) { int k = debut; for (int i = debut + 1; i <= fin; i++) if (t[i] > t[k]) k = i; return k; }\n";
                case "trier": return "template <class T> vector<double> algo_trier(const vector<T>& t, int debut, int fin) { vector<double> s(t.begin() + debut, t.begin() + fin + 1); sort(s.begin(), s.end()); return s; }\n";
                case "mediane_liste": return "double algo_mediane_liste(const vector<double>& s, int debut, int n) { return n % 2 == 1 ? s[debut + n / 2] : (s[debut + n / 2 - 1] + s[debut + n / 2]) / 2; }\n";
                case "Mediane": return "template <class T> double algo_mediane(const vector<T>& t, int debut, int fin) { vector<double> s = algo_trier(t, debut, fin); return algo_mediane_liste(s, 0, (int) s.size()); }\n";
                case "Quartile1": return "template <class T> double algo_quartile1(const vector<T>& t, int debut, int fin) { vector<double> s = algo_trier(t, debut, fin); int n = (int) s.size(); return n / 2 > 0 ? algo_mediane_liste(s, 0, n / 2) : s[0]; }\n";
                case "Quartile3": return "template <class T> double algo_quartile3(const vector<T>& t, int debut, int fin) { vector<double> s = algo_trier(t, debut, fin); int n = (int) s.size(); return n - (n + 1) / 2 > 0 ? algo_mediane_liste(s, (n + 1) / 2, n - (n + 1) / 2) : s[0]; }\n";
                case "Quartile1Bis": return "template <class T> double algo_quartile1_bis(const vector<T>& t, int debut, int fin) { vector<double> s = algo_trier(t, debut, fin); int n = (int) s.size(); return s[(n + 3) / 4 - 1]; }\n";
                case "Quartile3Bis": return "template <class T> double algo_quartile3_bis(const vector<T>& t, int debut, int fin) { vector<double> s = algo_trier(t, debut, fin); int n = (int) s.size(); return s[(3 * n + 3) / 4 - 1]; }\n";
            }
            return "";
        }

        private static string JavaScript(string f)
        {
            switch (f)
            {
                case "Pgcd": return "function algoPgcd(a, b) { a = Math.abs(a); b = Math.abs(b); while (b !== 0) { const r = a % b; a = b; b = r; } return a; }\n";
                case "Ppcm": return "function algoPpcm(a, b) { return a === 0 || b === 0 ? 0 : Math.abs(Math.trunc(a / algoPgcd(a, b)) * b); }\n";
                case "EstPremier": return "function algoEstPremier(n) { if (n < 2) return false; for (let d = 2; d * d <= n; d++) if (n % d === 0) return false; return true; }\n";
                case "Factorielle": return "function algoFactorielle(n) { let r = 1; for (let k = 2; k <= n; k++) r *= k; return r; }\n";
                case "CoeffBinomial": return "function algoCoeffBinomial(n, k) { if (k < 0 || k > n) return 0; let r = 1; for (let i = 1; i <= k; i++) r = r * (n - k + i) / i; return Math.floor(r + 0.5); }\n";
                case "LoiBinomiale": return "function algoLoiBinomiale(n, p, k) { return algoCoeffBinomial(n, k) * Math.pow(p, k) * Math.pow(1 - p, n - k); }\n";
                case "LoiNormaleCR":
                    return $$"""
                        // Loi normale centrée réduite : P(X < x) (algorithme de Hart)
                        function algoLoiNormaleCR(x) {
                            const an = [{{HartN}}];
                            const ad = [{{HartD}}];
                            const z = Math.abs(x);
                            let c;
                            if (z > 37) c = 0;
                            else {
                                const e = Math.exp(-z * z / 2);
                                if (z < 7.07106781186547) {
                                    let num = 0, den = 0;
                                    for (const a of an) num = num * z + a;
                                    for (const b of ad) den = den * z + b;
                                    c = e * num / den;
                                } else {
                                    let b = z + 0.65;
                                    for (let k = 4; k >= 1; k--) b = z + k / b;
                                    c = e / b / 2.506628274631;
                                }
                            }
                            return x > 0 ? 1 - c : c;
                        }

                        """;
                case "LoiNormale": return "function algoLoiNormale(esperance, ecart, x) { return algoLoiNormaleCR((x - esperance) / ecart); }\n";
                case "InverseLoiNormaleCR":
                    return """
                        // Réciproque de la loi normale centrée réduite (algorithme d'Acklam, affiné par un pas de Newton)
                        function algoInverseLoiNormaleCR(p) {
                            const a = [-39.69683028665376, 220.9460984245205, -275.9285104469687, 138.3577518672690, -30.66479806614716, 2.506628277459239];
                            const b = [-54.47609879822406, 161.5858368580409, -155.6989798598866, 66.80131188771972, -13.28068155288572];
                            const c = [-0.007784894002430293, -0.3223964580411365, -2.400758277161838, -2.549732539343734, 4.374664141464968, 2.938163982698783];
                            const d = [0.007784695709041462, 0.3224671290700398, 2.445134137142996, 3.754408661907416];
                            let x;
                            if (p < 0.02425 || p > 1 - 0.02425) {
                                const q = Math.sqrt(-2 * Math.log(p < 0.5 ? p : 1 - p));
                                x = (((((c[0] * q + c[1]) * q + c[2]) * q + c[3]) * q + c[4]) * q + c[5]) / ((((d[0] * q + d[1]) * q + d[2]) * q + d[3]) * q + 1);
                                if (p > 0.5) x = -x;
                            } else {
                                const q = p - 0.5, r = q * q;
                                x = (((((a[0] * r + a[1]) * r + a[2]) * r + a[3]) * r + a[4]) * r + a[5]) * q / (((((b[0] * r + b[1]) * r + b[2]) * r + b[3]) * r + b[4]) * r + 1);
                            }
                            const e = algoLoiNormaleCR(x) - p;
                            const u = e * 2.5066282746310002 * Math.exp(x * x / 2);
                            return x - u / (1 + x * u / 2);
                        }

                        """;
                case "InverseLoiNormale": return "function algoInverseLoiNormale(esperance, ecart, p) { return esperance + ecart * algoInverseLoiNormaleCR(p); }\n";
                case "Somme": return "function algoSomme(t, debut, fin) { let s = 0; for (let i = debut; i <= fin; i++) s += t[i]; return s; }\n";
                case "Moyenne": return "function algoMoyenne(t, debut, fin) { return algoSomme(t, debut, fin) / (fin - debut + 1); }\n";
                case "Variance": return "function algoVariance(t, debut, fin) { const m = algoMoyenne(t, debut, fin); let v = 0; for (let i = debut; i <= fin; i++) v += (t[i] - m) * (t[i] - m); return v / (fin - debut + 1); }\n";
                case "EcartType": return "function algoEcartType(t, debut, fin) { return Math.sqrt(algoVariance(t, debut, fin)); }\n";
                case "MinTableau": return "function algoMinTableau(t, debut, fin) { let m = t[debut]; for (let i = debut + 1; i <= fin; i++) if (t[i] < m) m = t[i]; return m; }\n";
                case "MaxTableau": return "function algoMaxTableau(t, debut, fin) { let m = t[debut]; for (let i = debut + 1; i <= fin; i++) if (t[i] > m) m = t[i]; return m; }\n";
                case "PosMin": return "function algoPosMin(t, debut, fin) { let k = debut; for (let i = debut + 1; i <= fin; i++) if (t[i] < t[k]) k = i; return k; }\n";
                case "PosMax": return "function algoPosMax(t, debut, fin) { let k = debut; for (let i = debut + 1; i <= fin; i++) if (t[i] > t[k]) k = i; return k; }\n";
                case "trier": return "function algoTrier(t, debut, fin) { return t.slice(debut, fin + 1).sort((x, y) => x - y); }\n";
                case "mediane_liste": return "function algoMedianeListe(s, debut, n) { return n % 2 === 1 ? s[debut + Math.floor(n / 2)] : (s[debut + n / 2 - 1] + s[debut + n / 2]) / 2; }\n";
                case "Mediane": return "function algoMediane(t, debut, fin) { const s = algoTrier(t, debut, fin); return algoMedianeListe(s, 0, s.length); }\n";
                case "Quartile1": return "function algoQuartile1(t, debut, fin) { const s = algoTrier(t, debut, fin), n = s.length, m = Math.floor(n / 2); return m > 0 ? algoMedianeListe(s, 0, m) : s[0]; }\n";
                case "Quartile3": return "function algoQuartile3(t, debut, fin) { const s = algoTrier(t, debut, fin), n = s.length, d = Math.floor((n + 1) / 2); return n - d > 0 ? algoMedianeListe(s, d, n - d) : s[0]; }\n";
                case "Quartile1Bis": return "function algoQuartile1Bis(t, debut, fin) { const s = algoTrier(t, debut, fin); return s[Math.floor((s.length + 3) / 4) - 1]; }\n";
                case "Quartile3Bis": return "function algoQuartile3Bis(t, debut, fin) { const s = algoTrier(t, debut, fin); return s[Math.floor((3 * s.length + 3) / 4) - 1]; }\n";
            }
            return "";
        }
    }
}

using System;
using System.Linq;
using AlgoCraft.Core.Diagnostics;
using AlgoCraft.Core.Semantique;
using AlgoCraft.Core.Syntaxe;

namespace AlgoCraft.Core.Execution
{
    /// <summary>Exécution des fonctions intégrées (Racine, Maximum, Longueur…).</summary>
    internal static class Integrees
    {
        public static object Appeler(FonctionIntegree f, object[] a, AppelExpr appel, Random hasard)
        {
            Position p = appel.Position;
            double N(int k) => MoteurExecution.EnNombre(a[k], appel.Arguments[k].Position);
            string S(int k) => Valeurs.Formater(a[k]);
            int I(int k) => a[k] is int i ? i : (int)Math.Truncate(N(k));
            bool tousEntiers = Array.TrueForAll(a, x => x is int);

            if (f.SurTableau) return Statistique(f, a, appel);
            switch (f.Nom)
            {
                case "Acos":
                case "Asin":
                    if (N(0) < -1 || N(0) > 1) throw new ErreurExecution(p, $"{f.Nom}({Valeurs.FormaterReel(N(0))}) : x doit être compris entre -1 et 1.");
                    return f.Nom == "Acos" ? Math.Acos(N(0)) : Math.Asin(N(0));
                case "Atan": return Math.Atan(N(0));
                case "Signe": return Math.Sign(N(0));
                case "Pgcd": return Pgcd(I(0), I(1));
                case "Ppcm":
                {
                    if (I(0) == 0 || I(1) == 0) return 0;
                    long r = Math.Abs((long)I(0) / Pgcd(I(0), I(1)) * I(1));
                    if (r > int.MaxValue) throw new ErreurExecution(p, "Ppcm : le résultat ne tient pas dans un entier.");
                    return (int)r;
                }
                case "EstPremier":
                {
                    int n = I(0);
                    if (n < 2) return false;
                    for (long d = 2; d * d <= n; d++) if (n % d == 0) return false;
                    return true;
                }
                case "Factorielle":
                {
                    int n = I(0);
                    if (n < 0 || n > 170) throw new ErreurExecution(p, $"Factorielle({n}) : n doit être compris entre 0 et 170.");
                    double r = 1;
                    for (int k = 2; k <= n; k++) r *= k;
                    return r;
                }
                case "CoeffBinomial": return CoeffBinomial(I(0), I(1));
                case "LoiBinomiale":
                {
                    int n = I(0), k = I(2); double pr = N(1);
                    if (pr < 0 || pr > 1) throw new ErreurExecution(p, "LoiBinomiale(n, p, k) : la probabilité p doit être comprise entre 0 et 1.");
                    if (n < 0) throw new ErreurExecution(p, "LoiBinomiale(n, p, k) : n doit être positif.");
                    return CoeffBinomial(n, k) * Math.Pow(pr, k) * Math.Pow(1 - pr, n - k);
                }
                case "LoiNormaleCR": return LoiNormaleCR(N(0));
                case "LoiNormale":
                    if (N(1) <= 0) throw new ErreurExecution(p, "LoiNormale(espérance, écart-type, x) : l'écart-type doit être strictement positif.");
                    return LoiNormaleCR((N(2) - N(0)) / N(1));
                case "InverseLoiNormaleCR":
                    if (N(0) <= 0 || N(0) >= 1) throw new ErreurExecution(p, "InverseLoiNormaleCR(p) : p doit être strictement compris entre 0 et 1.");
                    return InverseLoiNormaleCR(N(0));
                case "InverseLoiNormale":
                    if (N(1) <= 0) throw new ErreurExecution(p, "InverseLoiNormale(espérance, écart-type, p) : l'écart-type doit être strictement positif.");
                    if (N(2) <= 0 || N(2) >= 1) throw new ErreurExecution(p, "InverseLoiNormale(espérance, écart-type, p) : p doit être strictement compris entre 0 et 1.");
                    return N(0) + N(1) * InverseLoiNormaleCR(N(2));
                case "Racine":
                    if (N(0) < 0) throw new ErreurExecution(p, $"Racine d'un nombre négatif ({Valeurs.FormaterReel(N(0))}).");
                    return Math.Sqrt(N(0));
                case "Absolu":
                    if (a[0] is int ai) { if (ai == int.MinValue) throw new ErreurExecution(p, "Dépassement de capacité."); return Math.Abs(ai); }
                    return Math.Abs(N(0));
                case "Puissance": return Math.Pow(N(0), N(1));
                case "Maximum":
                case "Minimum":
                {
                    double m = N(0);
                    for (int k = 1; k < a.Length; k++) m = f.Nom == "Maximum" ? Math.Max(m, N(k)) : Math.Min(m, N(k));
                    return tousEntiers ? (object)(int)m : m;
                }
                case "Arrondi":
                    if (a.Length == 2) return Math.Round(N(0), Math.Clamp(I(1), 0, 15), MidpointRounding.AwayFromZero);
                    return EnEntier(Math.Round(N(0), MidpointRounding.AwayFromZero), p);
                case "Ent": return EnEntier(Math.Floor(N(0)), p);
                case "Cos": return Math.Cos(N(0));
                case "Sin": return Math.Sin(N(0));
                case "Tan": return Math.Tan(N(0));
                case "Logarithme":
                    if (N(0) <= 0) throw new ErreurExecution(p, "Logarithme d'un nombre négatif ou nul.");
                    return Math.Log(N(0));
                case "Log10":
                    if (N(0) <= 0) throw new ErreurExecution(p, "Logarithme d'un nombre négatif ou nul.");
                    return Math.Log10(N(0));
                case "Exponentielle": return Math.Exp(N(0));
                case "Modulo":
                    if (N(1) == 0) throw new ErreurExecution(p, "Modulo par zéro.");
                    if (tousEntiers) return (int)a[0] % (int)a[1];
                    return N(0) % N(1);
                case "Alea":
                    if (a.Length == 0) return hasard.NextDouble();
                    if (I(0) <= 0) throw new ErreurExecution(p, "Alea(n) demande n > 0.");
                    return hasard.Next(I(0));
                case "AleaEntre":
                    if (I(0) > I(1)) throw new ErreurExecution(p, "AleaEntre(a, b) demande a ≤ b.");
                    return (int)hasard.NextInt64(I(0), (long)I(1) + 1);
                case "Longueur":
                    if (a[0] is TableauValeur tv) return tv.Tailles[0];
                    return S(0).Length;
                case "Majuscule": return S(0).ToUpperInvariant();
                case "Minuscule": return S(0).ToLowerInvariant();
                case "SousChaine":
                {
                    string t = S(0); int debut = I(1), lg = I(2);
                    if (debut < 0 || lg < 0 || debut + lg > t.Length)
                        throw new ErreurExecution(p, $"SousChaine : à partir de {debut} sur {lg} caractères, on sort du texte (longueur {t.Length}).",
                            "Les positions commencent à 0.");
                    return t.Substring(debut, lg);
                }
                case "EnEntier":
                    if (a[0] is string se)
                    {
                        if (int.TryParse(se.Trim(), out int r)) return r;
                        throw new ErreurExecution(p, $"« {se} » ne peut pas être converti en entier.");
                    }
                    return EnEntier(Math.Truncate(N(0)), p);
                case "EnReel":
                    if (a[0] is string sr)
                    {
                        if (double.TryParse(sr.Trim().Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double r)) return r;
                        throw new ErreurExecution(p, $"« {sr} » ne peut pas être converti en réel.");
                    }
                    if (a[0] is bool) throw new ErreurExecution(p, "Un booléen ne peut pas être converti en réel.");
                    return N(0);
                case "EnChaine": return S(0);
                case "Plafond": return EnEntier(Math.Ceiling(N(0)), p);
                case "EstPair": return I(0) % 2 == 0;
                case "EstImpair": return I(0) % 2 != 0;
                case "Pi": return Math.PI;
                case "Position": return S(0).IndexOf(S(1), StringComparison.Ordinal);
                case "Contient": return S(0).Contains(S(1), StringComparison.Ordinal);
                case "Remplacer":
                    if (S(1).Length == 0)
                        throw new ErreurExecution(p, "Remplacer : le texte à remplacer est vide.", "Exemple : Remplacer(phrase, \"a\", \"e\")");
                    return S(0).Replace(S(1), S(2), StringComparison.Ordinal);
                case "Inverser":
                {
                    var c = S(0).ToCharArray();
                    Array.Reverse(c);
                    return new string(c);
                }
                case "SansEspaces": return S(0).Trim();
                case "CodeCar":
                    if (S(0).Length == 0) throw new ErreurExecution(p, "CodeCar : le texte est vide, il n'a pas de premier caractère.");
                    return (int)S(0)[0];
                case "Car":
                    if (I(0) < 1 || I(0) > 0xFFFF) throw new ErreurExecution(p, $"Car({I(0)}) : le code doit être compris entre 1 et 65535.", "Exemple : Car(65) donne \"A\".");
                    return ((char)I(0)).ToString();
            }
            throw new ErreurExecution(p, $"Fonction « {f.Nom} » non prise en charge.");
        }

        private static int Pgcd(int a, int b)
        {
            long x = Math.Abs((long)a), y = Math.Abs((long)b);
            while (y != 0) { long r = x % y; x = y; y = r; }
            return (int)x;
        }

        private static double CoeffBinomial(int n, int k)
        {
            if (k < 0 || k > n) return 0;
            double r = 1;
            for (int i = 1; i <= k; i++) r = r * (n - k + i) / i;
            return Math.Floor(r + 0.5);
        }

        // Loi normale centrée réduite (algorithme de Hart, précision ~1e-14) — mêmes constantes que les traductions
        private static readonly double[] HartN = { 0.0352624965998911, 0.700383064443688, 6.37396220353165, 33.912866078383, 112.079291497871, 221.213596169931, 220.206867912376 };
        private static readonly double[] HartD = { 0.0883883476483184, 1.75566716318264, 16.064177579207, 86.7807322029461, 296.564248779674, 637.333633378831, 793.826512519948, 440.413735824752 };

        internal static double LoiNormaleCR(double x)
        {
            double z = Math.Abs(x), c;
            if (z > 37) c = 0;
            else
            {
                double e = Math.Exp(-z * z / 2);
                if (z < 7.07106781186547)
                {
                    double num = 0, den = 0;
                    foreach (double a in HartN) num = num * z + a;
                    foreach (double b in HartD) den = den * z + b;
                    c = e * num / den;
                }
                else
                {
                    double b = z + 0.65;
                    for (int k = 4; k >= 1; k--) b = z + k / b;
                    c = e / b / 2.506628274631;
                }
            }
            return x > 0 ? 1 - c : c;
        }

        // Réciproque (algorithme d'Acklam, affiné par un pas de Newton)
        internal static double InverseLoiNormaleCR(double p)
        {
            double[] a = { -39.69683028665376, 220.9460984245205, -275.9285104469687, 138.3577518672690, -30.66479806614716, 2.506628277459239 };
            double[] b = { -54.47609879822406, 161.5858368580409, -155.6989798598866, 66.80131188771972, -13.28068155288572 };
            double[] c = { -0.007784894002430293, -0.3223964580411365, -2.400758277161838, -2.549732539343734, 4.374664141464968, 2.938163982698783 };
            double[] d = { 0.007784695709041462, 0.3224671290700398, 2.445134137142996, 3.754408661907416 };
            double x;
            if (p < 0.02425 || p > 1 - 0.02425)
            {
                double q = Math.Sqrt(-2 * Math.Log(p < 0.5 ? p : 1 - p));
                x = (((((c[0] * q + c[1]) * q + c[2]) * q + c[3]) * q + c[4]) * q + c[5]) / ((((d[0] * q + d[1]) * q + d[2]) * q + d[3]) * q + 1);
                if (p > 0.5) x = -x;
            }
            else
            {
                double q = p - 0.5, r = q * q;
                x = (((((a[0] * r + a[1]) * r + a[2]) * r + a[3]) * r + a[4]) * r + a[5]) * q / (((((b[0] * r + b[1]) * r + b[2]) * r + b[3]) * r + b[4]) * r + 1);
            }
            double ec = LoiNormaleCR(x) - p;
            double u = ec * 2.5066282746310002 * Math.Exp(x * x / 2);
            return x - u / (1 + x * u / 2);
        }

        /// <summary>Statistiques sur les cases début à fin d'un tableau à une dimension (indices à partir de 0).</summary>
        private static object Statistique(FonctionIntegree f, object[] a, AppelExpr appel)
        {
            Position p = appel.Position;
            if (!(a[0] is TableauValeur tv)) throw new ErreurExecution(p, $"« {f.Nom} » attend un tableau.");
            int debut = a[1] is int d ? d : (int)MoteurExecution.EnNombre(a[1], p);
            int fin = a[2] is int fi ? fi : (int)MoteurExecution.EnNombre(a[2], p);
            int taille = tv.Tailles[0];
            if (debut < 0 || fin >= taille || debut > fin)
                throw new ErreurExecution(p, $"{f.Nom} : les cases {debut} à {fin} ne sont pas dans le tableau « {tv.Nom} » (cases 0 à {taille - 1}).",
                    debut > fin ? "L'indice de début doit être inférieur ou égal à l'indice de fin." : "Les cases d'un tableau sont numérotées à partir de 0.");
            bool entiers = tv.Element.Genre == GenreType.Entier;
            var v = new double[fin - debut + 1];
            for (int i = 0; i < v.Length; i++) v[i] = MoteurExecution.EnNombre(tv.Cases[debut + i], p);
            int n = v.Length;
            double somme = v.Sum();
            switch (f.Nom)
            {
                case "Somme":
                    if (entiers)
                    {
                        long s = 0;
                        for (int i = debut; i <= fin; i++) s += (int)tv.Cases[i];
                        if (s > int.MaxValue || s < int.MinValue) throw new ErreurExecution(p, "Somme : le résultat ne tient pas dans un entier.");
                        return (int)s;
                    }
                    return somme;
                case "Moyenne": return somme / n;
                case "Variance":
                case "EcartType":
                {
                    double m = somme / n, var = 0;
                    foreach (double x in v) var += (x - m) * (x - m);
                    var /= n;
                    return f.Nom == "Variance" ? var : Math.Sqrt(var);
                }
                case "MinTableau":
                case "MaxTableau":
                {
                    int k = 0;
                    for (int i = 1; i < n; i++) if (f.Nom == "MinTableau" ? v[i] < v[k] : v[i] > v[k]) k = i;
                    return tv.Cases[debut + k];
                }
                case "PosMin":
                case "PosMax":
                {
                    int k = 0;
                    for (int i = 1; i < n; i++) if (f.Nom == "PosMin" ? v[i] < v[k] : v[i] > v[k]) k = i;
                    return debut + k;
                }
            }
            Array.Sort(v);
            double Mediane(int d0, int m) => m % 2 == 1 ? v[d0 + m / 2] : (v[d0 + m / 2 - 1] + v[d0 + m / 2]) / 2;
            switch (f.Nom)
            {
                case "Mediane": return Mediane(0, n);
                case "Quartile1": return n / 2 > 0 ? Mediane(0, n / 2) : v[0];
                case "Quartile3": return n - (n + 1) / 2 > 0 ? Mediane((n + 1) / 2, n - (n + 1) / 2) : v[0];
                case "Quartile1Bis": return v[(n + 3) / 4 - 1];
                case "Quartile3Bis": return v[(3 * n + 3) / 4 - 1];
            }
            throw new ErreurExecution(p, $"Fonction « {f.Nom} » non prise en charge.");
        }

        private static int EnEntier(double d, Position p)
        {
            if (d > int.MaxValue || d < int.MinValue || double.IsNaN(d))
                throw new ErreurExecution(p, $"{Valeurs.FormaterReel(d)} ne tient pas dans un entier.");
            return (int)d;
        }
    }
}

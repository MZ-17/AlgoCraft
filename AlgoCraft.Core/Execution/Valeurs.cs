using System;
using System.Globalization;
using System.Linq;
using System.Text;
using AlgoCraft.Core.Diagnostics;
using AlgoCraft.Core.Syntaxe;

namespace AlgoCraft.Core.Execution
{
    /// <summary>Tableau à 1, 2 ou 3 dimensions (ou plus) : cases rangées à plat, indices à partir de 0.</summary>
    public sealed class TableauValeur
    {
        public string Nom { get; }
        public TypeAlgo Element { get; }
        public int[] Tailles { get; }
        public object[] Cases { get; private set; }

        // ── Listes (version 5) : la taille change ──────────────────────────
        // Les cases sont réallouées à chaque changement de taille ; Tailles[0] suit le nombre d'éléments.

        private const int TailleMaxListe = 10_000_000;

        public void Inserer(int position, object valeur)
        {
            if (Cases.Length >= TailleMaxListe) throw new InvalidOperationException($"La liste « {Nom} » est trop grande ({Cases.Length:N0} éléments).");
            var n = new object[Cases.Length + 1];
            Array.Copy(Cases, 0, n, 0, position);
            n[position] = valeur;
            Array.Copy(Cases, position, n, position + 1, Cases.Length - position);
            Cases = n;
            Tailles[0] = n.Length;
        }

        public object Retirer(int position)
        {
            object v = Cases[position];
            var n = new object[Cases.Length - 1];
            Array.Copy(Cases, 0, n, 0, position);
            Array.Copy(Cases, position + 1, n, position, Cases.Length - position - 1);
            Cases = n;
            Tailles[0] = n.Length;
            return v;
        }

        public void Vider() { Cases = new object[0]; Tailles[0] = 0; }

        public TableauValeur(string nom, TypeAlgo element, int[] tailles)
        {
            Nom = nom; Element = element; Tailles = tailles;
            long total = 1;
            foreach (int t in tailles) total *= t;
            if (total > 50_000_000)
                throw new InvalidOperationException($"Le tableau « {nom} » est trop grand ({total:N0} cases).");
            Cases = new object[total];
            for (int i = 0; i < Cases.Length; i++) Cases[i] = Valeurs.ParDefaut(element);
        }

        private TableauValeur(string nom, TypeAlgo element, int[] tailles, object[] cases)
        {
            Nom = nom; Element = element; Tailles = tailles; Cases = cases;
        }

        /// <summary>Copie complète (les structures rangées dans les cases sont copiées elles aussi) :
        /// c'est ce que reçoit une routine quand un tableau lui est passé par valeur.</summary>
        public TableauValeur Copier(string nom = null)
        {
            var cases = new object[Cases.Length];
            for (int i = 0; i < cases.Length; i++) cases[i] = Valeurs.Copier(Cases[i]);
            return new TableauValeur(nom ?? Nom, Element, (int[])Tailles.Clone(), cases);
        }

        public int Rang(int[] indices, Position p)
        {
            int k = 0;
            for (int d = 0; d < Tailles.Length; d++)
            {
                int i = indices[d];
                if (i < 0 || i >= Tailles[d])
                {
                    string ou = Tailles.Length == 1 ? "" : $" (dimension {d + 1})";
                    throw new ErreurExecution(p, $"Indice {i} hors limites pour « {Nom} »{ou} : les indices vont de 0 à {Tailles[d] - 1}.",
                        i == Tailles[d] ? "Les indices commencent à 0 : un tableau de N cases va de 0 à N-1." : null);
                }
                k = k * Tailles[d] + i;
            }
            return k;
        }
    }

    /// <summary>Valeur d'une variable de type structure (copiée lors des affectations et des appels).</summary>
    public sealed class StructureValeur
    {
        public StructureDef Definition { get; }
        public object[] Champs { get; }

        public StructureValeur(StructureDef def)
        {
            Definition = def;
            Champs = def.Champs.Select(c => Valeurs.ParDefaut(c.Type)).ToArray();
        }

        private StructureValeur(StructureDef def, object[] champs) { Definition = def; Champs = champs; }

        public StructureValeur Copier()
        {
            var champs = new object[Champs.Length];
            for (int i = 0; i < champs.Length; i++) champs[i] = Valeurs.Copier(Champs[i]);
            return new StructureValeur(Definition, champs);
        }
    }

    /// <summary>
    /// Passage par référence (paramètre S ou E/S) : l'emplacement du paramètre dans le cadre de la routine contient
    /// cette référence vers la variable, la case ou le champ de l'appelant. Lire ou écrire le paramètre lit ou écrit
    /// directement l'original — c'est un vrai alias, pas une copie rendue à la fin de l'appel.
    /// </summary>
    internal sealed class ReferenceValeur
    {
        private readonly Func<object> _lire;
        private readonly Action<object> _ecrire;
        /// <summary>Description de l'original (« a », « t[3] », « p.x ») pour le pas-à-pas.</summary>
        public string Cible { get; }

        public ReferenceValeur(Func<object> lire, Action<object> ecrire, string cible) { _lire = lire; _ecrire = ecrire; Cible = cible; }
        public object Lire() => _lire();
        public void Ecrire(object v) => _ecrire(v);
    }

    public static class Valeurs
    {
        /// <summary>Copie d'une valeur pour un passage par valeur ou une affectation : les nombres, textes et booléens
        /// sont immuables ; tableaux et structures sont copiés en profondeur.</summary>
        public static object Copier(object v) => v switch
        {
            StructureValeur s => s.Copier(),
            TableauValeur t => t.Copier(),
            _ => v
        };

        public static object ParDefaut(TypeAlgo t) => t.Genre switch
        {
            GenreType.Entier => 0,
            GenreType.Reel => 0.0,
            GenreType.Chaine => "",
            GenreType.Booleen => false,
            GenreType.Structure => t.Structure != null ? new StructureValeur(t.Structure) : null,
            _ => null   // tableau : créé au premier accès (sa taille peut dépendre d'une variable lue plus tôt)
        };

        /// <summary>Affichage d'une valeur, identique dans l'interpréteur et dans le code traduit.</summary>
        public static string Formater(object v, bool anglais = false)
        {
            switch (v)
            {
                case null: return "";
                case bool b: return anglais ? (b ? "True" : "False") : (b ? "Vrai" : "Faux");
                case double d: return FormaterReel(d);
                case int i: return i.ToString(CultureInfo.InvariantCulture);
                case string s: return s;
                case TableauValeur t: return "[" + string.Join(", ", t.Cases.Take(20).Select(c => Formater(c, anglais))) + (t.Cases.Length > 20 ? ", …" : "") + "]";
                case StructureValeur s:
                    return "{" + string.Join(", ", s.Definition.Champs.Select((c, k) => $"{c.Nom} = {Formater(s.Champs[k], anglais)}")) + "}";
                default: return Convert.ToString(v, CultureInfo.InvariantCulture);
            }
        }

        /// <summary>Au plus 10 décimales, sans zéros inutiles : 2.5 → « 2.5 », 3.0 → « 3 », 0.1 + 0.2 → « 0.3 ».</summary>
        public static string FormaterReel(double d)
        {
            if (double.IsNaN(d)) return "NaN";
            if (double.IsPositiveInfinity(d)) return "Infini";
            if (double.IsNegativeInfinity(d)) return "-Infini";
            string s = Math.Round(d, 10).ToString("F10", CultureInfo.InvariantCulture).TrimEnd('0').TrimEnd('.');
            return s == "-0" ? "0" : s;
        }

        public static string NomType(object v) => v switch
        {
            int => "entier", double => "reel", string => "chaine", bool => "booleen", _ => "valeur"
        };

        public static string Decrire(object v) => v is string s ? $"le texte \"{s}\"" : $"la valeur {Formater(v)}";
    }
}

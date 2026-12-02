using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace AlgoCraft.Core.Outils
{
    // ═════════════════════════════════════════════════════════════════════════
    // Version 5.1 — volet enseignant
    //
    //  • CopieRendue (.agcrendu) : le travail rendu par un élève (code, résultats, note), lisible par machine ;
    //  • TableauClasse : synthèse des copies d'une classe (notes par élève et par exercice, réussite par test,
    //    exigences non respectées, élèves en difficulté), recorrection avec les exercices du professeur, export CSV ;
    //  • AssistantExercice : calcul des sorties attendues et vérification d'un exercice à partir d'une solution.
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Résultat d'un test dans une copie rendue.</summary>
    public sealed class TestRendu
    {
        public int Numero { get; set; }
        public bool Cache { get; set; }
        public bool Reussi { get; set; }
    }

    /// <summary>Exigence (Fonction, Pour, ParReference…) et son respect dans une copie rendue.</summary>
    public sealed class ExigenceRendue
    {
        public string Nom { get; set; }
        public bool Respectee { get; set; }
    }

    /// <summary>
    /// Travail rendu par un élève (fichier .agcrendu, JSON) : de quoi noter, comparer et recorriger.
    /// La note enregistrée est celle calculée chez l'élève ; le tableau de bord peut la recalculer
    /// à partir du code et de l'exercice du professeur (voir <see cref="TableauClasse.Recorriger"/>).
    /// </summary>
    public sealed class CopieRendue
    {
        public const string Extension = ".agcrendu";

        public string Format { get; set; } = "AlgoCraft-rendu/1";
        public string Eleve { get; set; } = "";
        public string Classe { get; set; } = "";
        public string Exercice { get; set; } = "";
        /// <summary>Nom du fichier .agcexo (aide à retrouver l'exercice pour la recorrection).</summary>
        public string FichierExercice { get; set; } = "";
        public DateTime Date { get; set; } = DateTime.Now;
        public string Code { get; set; } = "";
        public double Note { get; set; }
        public int TestsReussis { get; set; }
        public int TestsTotal { get; set; }
        public int IndicesVus { get; set; }
        public int IndicesTotal { get; set; }
        public List<TestRendu> Tests { get; set; } = new List<TestRendu>();
        public List<ExigenceRendue> Exigences { get; set; } = new List<ExigenceRendue>();
        public List<string> Erreurs { get; set; } = new List<string>();
        /// <summary>Vrai quand la note a été recalculée par le professeur avec son exercice.</summary>
        public bool Recorrigee { get; set; }
        public string Version { get; set; } = "5.1";

        /// <summary>Chemin du fichier lu (non enregistré).</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public string Chemin { get; set; }

        /// <summary>Copie à partir du résultat de la correction faite chez l'élève.</summary>
        public static CopieRendue Depuis(ResultatCorrection r, string eleve, string classe, string code, string fichierExercice, int indicesVus)
        {
            var c = new CopieRendue
            {
                Eleve = (eleve ?? "").Trim(), Classe = (classe ?? "").Trim(), Exercice = r.Exercice.Titre,
                FichierExercice = fichierExercice == null ? "" : Path.GetFileName(fichierExercice),
                Code = code ?? "", IndicesVus = indicesVus, IndicesTotal = r.Exercice.Indices.Count
            };
            c.AppliquerCorrection(r);
            return c;
        }

        /// <summary>Remplace les résultats par ceux d'une correction (initiale ou recorrection).</summary>
        public void AppliquerCorrection(ResultatCorrection r)
        {
            Note = r.Note;
            TestsReussis = r.TestsReussis;
            TestsTotal = r.Tests.Count;
            Tests = r.Tests.Select((t, i) => new TestRendu { Numero = i + 1, Cache = t.Test.Cache, Reussi = t.Reussi }).ToList();
            Exigences = r.Exigences.Select(e => new ExigenceRendue { Nom = e.Nom, Respectee = e.Respectee }).ToList();
            Erreurs = r.Erreurs.Select(e => e.ToString()).ToList();
        }

        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions { WriteIndented = true };

        public string EnJson() => JsonSerializer.Serialize(this, Options);

        public void Enregistrer(string chemin) => File.WriteAllText(chemin, EnJson(), new UTF8Encoding(false));

        public static CopieRendue Lire(string json)
        {
            var c = JsonSerializer.Deserialize<CopieRendue>(json) ?? throw new FormatException("Copie vide.");
            if (c.Format == null || !c.Format.StartsWith("AlgoCraft-rendu", StringComparison.Ordinal))
                throw new FormatException("Ce fichier n'est pas une copie AlgoCraft (.agcrendu).");
            c.Tests ??= new List<TestRendu>();
            c.Exigences ??= new List<ExigenceRendue>();
            c.Erreurs ??= new List<string>();
            return c;
        }

        public static CopieRendue Charger(string chemin)
        {
            var c = Lire(File.ReadAllText(chemin));
            c.Chemin = chemin;
            return c;
        }

        /// <summary>Nom de fichier proposé : « Élève - Exercice.agcrendu ».</summary>
        public string NomFichier()
        {
            string brut = $"{(Eleve.Length > 0 ? Eleve : "eleve")} - {Exercice}";
            return new string(brut.Select(ch => Path.GetInvalidFileNameChars().Contains(ch) ? '_' : ch).ToArray()) + Extension;
        }
    }

    /// <summary>Statistiques d'un exercice sur toute la classe.</summary>
    public sealed class StatistiquesExercice
    {
        public string Exercice { get; init; }
        public int Copies { get; init; }
        public double Moyenne { get; init; }
        public double Mediane { get; init; }
        public double Minimum { get; init; }
        public double Maximum { get; init; }
        /// <summary>Copies ayant au moins 10 / 20.</summary>
        public int Reussites { get; init; }
        /// <summary>Taux de réussite de chaque test (numéro → proportion de 0 à 1).</summary>
        public IReadOnlyList<(int numero, bool cache, double taux)> ReussiteParTest { get; init; }
        /// <summary>Exigences non respectées (nom → nombre de copies).</summary>
        public IReadOnlyList<(string nom, int copies)> ExigencesManquees { get; init; }
        /// <summary>Copies qui ne compilent pas.</summary>
        public int CopiesAvecErreurs { get; init; }
    }

    /// <summary>Synthèse des copies d'une classe : une ligne par élève, une colonne par exercice.</summary>
    public sealed class TableauClasse
    {
        public List<CopieRendue> Copies { get; } = new List<CopieRendue>();

        public TableauClasse(IEnumerable<CopieRendue> copies) { Copies.AddRange(copies ?? Enumerable.Empty<CopieRendue>()); }

        private static string Cle(string s) => (s ?? "").Trim().ToUpperInvariant();

        /// <summary>Élèves, dans l'ordre alphabétique (un élève sans nom apparaît sous « (sans nom) »).</summary>
        public IReadOnlyList<string> Eleves =>
            Copies.Select(c => c.Eleve.Length > 0 ? c.Eleve : "(sans nom)").GroupBy(Cle).Select(g => g.First()).OrderBy(e => e, StringComparer.CurrentCultureIgnoreCase).ToList();

        public IReadOnlyList<string> Exercices =>
            Copies.Select(c => c.Exercice).GroupBy(Cle).Select(g => g.First()).OrderBy(e => e, StringComparer.CurrentCultureIgnoreCase).ToList();

        /// <summary>Copie retenue pour un élève et un exercice : la meilleure note, puis la plus récente.</summary>
        public CopieRendue Copie(string eleve, string exercice)
        {
            string ke = Cle(eleve == "(sans nom)" ? "" : eleve), kx = Cle(exercice);
            return Copies.Where(c => Cle(c.Eleve) == ke && Cle(c.Exercice) == kx).OrderByDescending(c => c.Note).ThenByDescending(c => c.Date).FirstOrDefault();
        }

        /// <summary>Moyenne d'un élève sur les exercices rendus.</summary>
        public double? MoyenneEleve(string eleve)
        {
            var notes = Exercices.Select(x => Copie(eleve, x)).Where(c => c != null).Select(c => c.Note).ToList();
            return notes.Count == 0 ? null : Math.Round(notes.Average(), 2);
        }

        public StatistiquesExercice Statistiques(string exercice)
        {
            var copies = Eleves.Select(e => Copie(e, exercice)).Where(c => c != null).ToList();
            var notes = copies.Select(c => c.Note).OrderBy(n => n).ToList();
            double mediane = notes.Count == 0 ? 0 : notes.Count % 2 == 1 ? notes[notes.Count / 2] : (notes[notes.Count / 2 - 1] + notes[notes.Count / 2]) / 2;
            int nbTests = copies.Select(c => c.Tests.Count).DefaultIfEmpty(0).Max();
            var parTest = Enumerable.Range(1, nbTests).Select(n =>
            {
                var avec = copies.Where(c => c.Tests.Count >= n && c.Erreurs.Count == 0).ToList();
                bool cache = avec.Any(c => c.Tests[n - 1].Cache);
                double taux = avec.Count == 0 ? 0 : (double)avec.Count(c => c.Tests[n - 1].Reussi) / avec.Count;
                return (n, cache, taux);
            }).ToList();
            var manquees = copies.SelectMany(c => c.Exigences.Where(e => !e.Respectee).Select(e => e.Nom))
                .GroupBy(n => n).Select(g => (g.Key, g.Count())).OrderByDescending(x => x.Item2).ToList();
            return new StatistiquesExercice
            {
                Exercice = exercice, Copies = copies.Count,
                Moyenne = notes.Count == 0 ? 0 : Math.Round(notes.Average(), 2), Mediane = mediane,
                Minimum = notes.Count == 0 ? 0 : notes.First(), Maximum = notes.Count == 0 ? 0 : notes.Last(),
                Reussites = notes.Count(n => n >= 10), ReussiteParTest = parTest, ExigencesManquees = manquees,
                CopiesAvecErreurs = copies.Count(c => c.Erreurs.Count > 0)
            };
        }

        /// <summary>Élèves dont la moyenne est sous le seuil (en difficulté), du plus faible au moins faible.</summary>
        public IReadOnlyList<(string eleve, double moyenne)> EnDifficulte(double seuil = 10) =>
            Eleves.Select(e => (e, MoyenneEleve(e) ?? 0)).Where(x => x.Item2 < seuil).OrderBy(x => x.Item2).ToList();

        /// <summary>
        /// Recalcule chaque copie avec l'exercice du professeur (par titre, ou par nom de fichier) : la note ne dépend
        /// plus de la machine de l'élève, et les tests cachés ajoutés depuis sont pris en compte.
        /// Renvoie le nombre de copies recorrigées.
        /// </summary>
        public int Recorriger(IEnumerable<(string chemin, Exercice exercice)> exercices, Action<int, int> progression = null)
        {
            var liste = exercices.ToList();
            int n = 0, k = 0;
            foreach (var c in Copies)
            {
                progression?.Invoke(++k, Copies.Count);
                var ex = liste.FirstOrDefault(e => Cle(e.exercice.Titre) == Cle(c.Exercice)).exercice
                      ?? liste.FirstOrDefault(e => string.Equals(Path.GetFileName(e.chemin), c.FichierExercice, StringComparison.OrdinalIgnoreCase)).exercice;
                if (ex == null) continue;
                c.AppliquerCorrection(Correcteur.Corriger(ex, c.Code));
                c.Exercice = ex.Titre;
                c.Recorrigee = true;
                n++;
            }
            return n;
        }

        /// <summary>Export pour Excel / LibreOffice : séparateur « ; », virgule décimale française si demandé.</summary>
        public string EnCsv(bool anglais = false)
        {
            var culture = anglais ? CultureInfo.InvariantCulture : CultureInfo.GetCultureInfo("fr-FR");
            string sep = anglais ? "," : ";";
            string Q(string s) => "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";
            string N(double? v) => v.HasValue ? v.Value.ToString("0.##", culture) : "";
            var sb = new StringBuilder();
            sb.Append(Q(anglais ? "Student" : "Élève"));
            foreach (var x in Exercices) sb.Append(sep).Append(Q(x));
            sb.Append(sep).Append(Q(anglais ? "Average" : "Moyenne")).Append("\r\n");
            foreach (var e in Eleves)
            {
                sb.Append(Q(e));
                foreach (var x in Exercices) sb.Append(sep).Append(N(Copie(e, x)?.Note));
                sb.Append(sep).Append(N(MoyenneEleve(e))).Append("\r\n");
            }
            sb.Append(Q(anglais ? "Class average" : "Moyenne de la classe"));
            foreach (var x in Exercices) sb.Append(sep).Append(N(Statistiques(x).Moyenne));
            sb.Append("\r\n");
            return sb.ToString();
        }
    }

    /// <summary>Aide à la création d'exercices à partir d'une solution de référence.</summary>
    public static class AssistantExercice
    {
        /// <summary>
        /// Calcule la sortie attendue de chaque test en exécutant la solution avec ses saisies.
        /// Seuls les tests sans sortie sont remplis, sauf si <paramref name="tous"/>. Renvoie les erreurs rencontrées.
        /// </summary>
        public static List<string> CalculerSorties(Exercice ex, string solution, bool tous = false, bool anglais = false)
        {
            var erreurs = new List<string>();
            for (int i = 0; i < ex.Tests.Count; i++)
            {
                var t = ex.Tests[i];
                if (!tous && t.SortieAttendue.Length > 0) continue;
                var (sortie, erreur) = Correcteur.Executer(solution, t.Entrees);
                if (erreur != null) { erreurs.Add((anglais ? "Test " : "Test ") + (i + 1) + " : " + erreur); continue; }
                ex.Tests[i] = new TestExercice { Entrees = t.Entrees, Cache = t.Cache, Ligne = t.Ligne, SortieAttendue = ResultatCorrection.Lignes(sortie) };
            }
            return erreurs;
        }

        /// <summary>Corrige la solution de référence : un exercice bien construit lui donne 20 / 20.</summary>
        public static ResultatCorrection Verifier(Exercice ex, string solution) => Correcteur.Corriger(ex, solution);
    }
}

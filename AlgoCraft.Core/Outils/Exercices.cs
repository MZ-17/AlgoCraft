using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AlgoCraft.Core.Diagnostics;
using AlgoCraft.Core.Execution;
using AlgoCraft.Core.Lexique;
using AlgoCraft.Core.Syntaxe;

namespace AlgoCraft.Core.Outils
{
    // ═════════════════════════════════════════════════════════════════════════
    // Version 5 — exercices corrigés automatiquement
    //
    // Un exercice est un fichier texte « .agcexo » que le professeur écrit à la main :
    //
    //   Titre : Factorielle
    //   Enonce :
    //     Écrire une fonction Factorielle(n) qui renvoie n!, puis afficher Factorielle du nombre lu.
    //   Indice : Commencez avec un résultat égal à 1.
    //   Indice : Multipliez le résultat par chaque nombre de 2 à n.
    //   Exige : Fonction
    //   Test : 5 => 120
    //   Test cache : 0 => 1
    //   Test cache : 3 | 4 => 7          (plusieurs saisies ou plusieurs lignes affichées : séparées par « | »)
    //   Modele :
    //     Algorithme Factorielle
    //     ...                            (code de départ donné à l'élève, jusqu'à la fin du fichier)
    //
    // Les tests visibles montrent à l'élève l'entrée, la sortie attendue et la sienne ; les tests cachés
    // disent seulement « réussi » ou « échoué » (on ne peut pas tricher en affichant la réponse attendue).
    // Les indices s'affichent un par un, à la demande. La note est sur 20.
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Un test : saisies données au programme et lignes qu'il doit afficher.</summary>
    public sealed class TestExercice
    {
        public string[] Entrees { get; init; } = Array.Empty<string>();
        public string[] SortieAttendue { get; init; } = Array.Empty<string>();
        public bool Cache { get; init; }
        public int Ligne { get; init; }
    }

    public sealed class Exercice
    {
        public string Titre { get; set; } = "";
        public string Enonce { get; set; } = "";
        public List<string> Indices { get; } = new List<string>();
        /// <summary>Constructions imposées : Fonction, Procedure, Recursivite, ParReference, Pour, TantQue, Repeter, Tableau, Liste, Structure.</summary>
        public List<string> Exigences { get; } = new List<string>();
        public List<TestExercice> Tests { get; } = new List<TestExercice>();
        public string Modele { get; set; } = "";
        /// <summary>Erreurs de lecture du fichier (ligne + message) : à corriger par le professeur.</summary>
        public List<string> Problemes { get; } = new List<string>();

        public static readonly string[] ExigencesConnues =
            { "Fonction", "Procedure", "Recursivite", "ParReference", "Pour", "TantQue", "Repeter", "Tableau", "Liste", "Structure" };

        /// <summary>Lit un fichier d'exercice (format décrit en tête de ce fichier).</summary>
        public static Exercice Lire(string texte)
        {
            var ex = new Exercice();
            var lignes = (texte ?? "").Replace("\r\n", "\n").Split('\n');
            string section = null;   // "enonce" ou "modele" : lignes suivantes ajoutées au bloc
            var enonce = new StringBuilder();
            var modele = new StringBuilder();
            for (int n = 0; n < lignes.Length; n++)
            {
                string brute = lignes[n];
                if (section == "modele") { modele.Append(brute).Append('\n'); continue; }
                string l = brute.Trim();
                int deuxPoints = l.IndexOf(':');
                string cle = deuxPoints > 0 ? Normaliser(l.Substring(0, deuxPoints)) : null;
                string valeur = deuxPoints > 0 ? l.Substring(deuxPoints + 1).Trim() : "";
                bool estCle = cle is "titre" or "title" or "enonce" or "statement" or "indice" or "hint" or "exige" or "requires"
                    or "test" or "testcache" or "hiddentest" or "modele" or "template" or "starter";
                if (!estCle)
                {
                    if (section == "enonce") enonce.Append(brute.TrimEnd()).Append('\n');
                    else if (l.Length > 0 && !l.StartsWith("#") && !l.StartsWith("//"))
                        ex.Problemes.Add($"Ligne {n + 1} : « {l} » n'est pas compris (Titre, Enonce, Indice, Exige, Test, Test cache ou Modele attendu).");
                    continue;
                }
                section = null;
                switch (cle)
                {
                    case "titre": case "title": ex.Titre = valeur; break;
                    case "enonce": case "statement":
                        section = "enonce";
                        if (valeur.Length > 0) enonce.Append(valeur).Append('\n');
                        break;
                    case "indice": case "hint": if (valeur.Length > 0) ex.Indices.Add(valeur); break;
                    case "exige": case "requires":
                        foreach (var e in valeur.Split(',', ';').Select(x => x.Trim()).Where(x => x.Length > 0))
                        {
                            var connue = ExigencesConnues.FirstOrDefault(k => Normaliser(k) == Normaliser(e));
                            if (connue == null) ex.Problemes.Add($"Ligne {n + 1} : exigence « {e} » inconnue ({string.Join(", ", ExigencesConnues)}).");
                            else ex.Exigences.Add(connue);
                        }
                        break;
                    case "test": case "testcache": case "hiddentest":
                    {
                        int fleche = valeur.IndexOf("=>", StringComparison.Ordinal);
                        if (fleche < 0) { ex.Problemes.Add($"Ligne {n + 1} : un test s'écrit « saisies => sortie attendue »."); break; }
                        string[] Morceaux(string s) => s.Trim().Length == 0 ? Array.Empty<string>() : s.Split('|').Select(x => x.Trim()).ToArray();
                        ex.Tests.Add(new TestExercice
                        {
                            Entrees = Morceaux(valeur.Substring(0, fleche)),
                            SortieAttendue = Morceaux(valeur.Substring(fleche + 2)),
                            Cache = cle != "test",
                            Ligne = n + 1
                        });
                        break;
                    }
                    case "modele": case "template": case "starter": section = "modele"; break;
                }
            }
            ex.Enonce = Desindenter(enonce.ToString()).Trim('\n');
            ex.Modele = Desindenter(modele.ToString()).TrimEnd('\n');
            if (ex.Titre.Length == 0) ex.Problemes.Add("Titre manquant (« Titre : … »).");
            if (ex.Tests.Count == 0) ex.Problemes.Add("Aucun test (« Test : saisies => sortie attendue »).");
            return ex;
        }

        public static Exercice Charger(string chemin) => Lire(File.ReadAllText(chemin));

        /// <summary>Texte du fichier .agcexo (pour enregistrer un exercice créé dans l'interface).</summary>
        public string EnTexte()
        {
            var sb = new StringBuilder();
            sb.Append("# Exercice AlgoCraft (.agcexo)\n");
            sb.Append("Titre : ").Append(Titre).Append('\n');
            sb.Append("Enonce :\n");
            foreach (var l in Enonce.Replace("\r\n", "\n").Split('\n')) sb.Append("  ").Append(l).Append('\n');
            foreach (var i in Indices) sb.Append("Indice : ").Append(i).Append('\n');
            if (Exigences.Count > 0) sb.Append("Exige : ").Append(string.Join(", ", Exigences)).Append('\n');
            foreach (var t in Tests)
                sb.Append(t.Cache ? "Test cache : " : "Test : ").Append(string.Join(" | ", t.Entrees)).Append(" => ").Append(string.Join(" | ", t.SortieAttendue)).Append('\n');
            if (Modele.Length > 0) sb.Append("Modele :\n").Append(Modele).Append('\n');
            return sb.ToString();
        }

        private static string Normaliser(string s) =>
            AnalyseurLexical.Normaliser(new string((s ?? "").Where(c => !char.IsWhiteSpace(c) && c != '/' && c != '-').ToArray()));

        private static string Desindenter(string s)
        {
            var lignes = s.Split('\n');
            int min = lignes.Where(l => l.Trim().Length > 0).Select(l => l.Length - l.TrimStart().Length).DefaultIfEmpty(0).Min();
            return string.Join("\n", lignes.Select(l => l.Length >= min ? l.Substring(min) : l.TrimStart()));
        }
    }

    // ── Correction ───────────────────────────────────────────────────────────

    public sealed class ResultatTest
    {
        public TestExercice Test { get; init; }
        public bool Reussi { get; init; }
        /// <summary>Sortie du programme de l'élève (montrée seulement pour un test visible).</summary>
        public string Obtenu { get; init; }
        /// <summary>Erreur d'exécution ou délai dépassé.</summary>
        public string Erreur { get; init; }
    }

    public sealed class ResultatExigence
    {
        public string Nom { get; init; }
        public bool Respectee { get; init; }
        public string Explication { get; init; }
    }

    public sealed class ResultatCorrection
    {
        public Exercice Exercice { get; init; }
        /// <summary>Erreurs de compilation : aucun test n'a pu être lancé.</summary>
        public IReadOnlyList<Diagnostic> Erreurs { get; init; } = Array.Empty<Diagnostic>();
        public List<ResultatTest> Tests { get; } = new List<ResultatTest>();
        public List<ResultatExigence> Exigences { get; } = new List<ResultatExigence>();
        public int TestsReussis => Tests.Count(t => t.Reussi);

        /// <summary>
        /// Note sur 20 : les tests comptent pour 16 points (20 sans exigence), les exigences pour 4.
        /// Un programme qui ne compile pas a 0.
        /// </summary>
        public double Note
        {
            get
            {
                if (Erreurs.Count > 0 || Tests.Count == 0) return 0;
                double partTests = Exigences.Count == 0 ? 20 : 16;
                double note = partTests * TestsReussis / Tests.Count;
                if (Exigences.Count > 0) note += 4.0 * Exigences.Count(e => e.Respectee) / Exigences.Count;
                return Math.Round(note * 2, MidpointRounding.AwayFromZero) / 2;   // au demi-point
            }
        }

        /// <summary>Compte rendu en texte (lignes) : fenêtre de correction et export PDF pour le professeur.</summary>
        public List<string> Rapport(bool anglais = false)
        {
            string T(string fr, string en) => anglais ? en : fr;
            var r = new List<string> { $"{T("Exercice", "Exercise")} : {Exercice.Titre}" };
            if (Erreurs.Count > 0)
            {
                r.Add(T("Le programme contient des erreurs : aucun test lancé.", "The program has errors: no test was run."));
                r.AddRange(Erreurs.Take(5).Select(e => "  " + e));
            }
            int k = 0;
            foreach (var t in Tests)
            {
                k++;
                string etat = t.Reussi ? T("réussi", "passed") : T("échoué", "failed");
                if (t.Test.Cache) r.Add($"{T("Test caché", "Hidden test")} {k} : {etat}");
                else
                {
                    r.Add($"Test {k} : {etat} — {T("saisies", "inputs")} [{string.Join(", ", t.Test.Entrees)}]");
                    if (!t.Reussi)
                    {
                        r.Add($"    {T("attendu", "expected")} : {string.Join(" | ", t.Test.SortieAttendue)}");
                        r.Add($"    {T("obtenu", "got")}   : {t.Erreur ?? string.Join(" | ", Lignes(t.Obtenu))}");
                    }
                }
            }
            foreach (var e in Exigences) r.Add($"{T("Exigence", "Requirement")} {e.Nom} : {(e.Respectee ? T("respectée", "met") : T("non respectée — ", "not met — ") + e.Explication)}");
            r.Add($"{T("Tests réussis", "Tests passed")} : {TestsReussis} / {Tests.Count}");
            r.Add($"Note : {Note.ToString("0.#", CultureInfo.InvariantCulture)} / 20");
            return r;
        }

        internal static string[] Lignes(string sortie) =>
            (sortie ?? "").Replace("\r\n", "\n").TrimEnd('\n').Split('\n').Select(l => l.TrimEnd()).ToArray();
    }

    public static class Correcteur
    {
        /// <summary>Temps maximal par test : une boucle sans fin ne bloque pas la correction.</summary>
        public static double SecondesParTest { get; set; } = 3;

        /// <summary>Corrige le code de l'élève : chaque test est lancé séparément, avec ses propres saisies.</summary>
        public static ResultatCorrection Corriger(Exercice ex, string code, string cheminFichier = null)
        {
            var analyse = Compilateur.Analyser(code, cheminFichier);
            if (!analyse.Reussi)
                return new ResultatCorrection { Exercice = ex, Erreurs = analyse.Erreurs.ToList() };

            var res = new ResultatCorrection { Exercice = ex };
            bool recursif = false;
            foreach (var t in ex.Tests)
            {
                var (rt, rec) = Lancer(code, cheminFichier, t);
                recursif |= rec;
                res.Tests.Add(rt);
            }
            foreach (var e in ex.Exigences) res.Exigences.Add(Verifier(e, code, analyse.Programme, recursif));
            return res;
        }

        /// <summary>
        /// Version 5.1 (enseignant) : exécute un algorithme avec des saisies données, dans les mêmes conditions que la
        /// correction (délai, hasard fixe). Sert à calculer les sorties attendues à partir d'une solution de référence.
        /// </summary>
        public static (string sortie, string erreur) Executer(string code, string[] entrees, string cheminFichier = null)
        {
            var analyse = Compilateur.Analyser(code, cheminFichier);
            if (!analyse.Reussi) return ("", analyse.Erreurs.First().ToString());
            var (r, _) = Lancer(code, cheminFichier, new TestExercice { Entrees = entrees ?? Array.Empty<string>() });
            return (r.Obtenu ?? "", r.Erreur);
        }

        private static (ResultatTest, bool recursif) Lancer(string code, string cheminFichier, TestExercice t)
        {
            // Chaque test part d'un programme neuf (aucun état partagé entre les tests)
            var analyse = Compilateur.Analyser(code, cheminFichier);
            var es = new EntreeSortieMemoire(t.Entrees);
            var m = new MoteurExecution(analyse.Programme, es)
            {
                DureeMaxSecondes = SecondesParTest,
                ObserverAppels = true,
                Hasard = new Random(12345),
                DossierFichiers = cheminFichier != null ? Path.GetDirectoryName(Path.GetFullPath(cheminFichier)) : null
            };
            string erreur = null;
            using (var cts = new CancellationTokenSource(TimeSpan.FromSeconds(SecondesParTest * 2)))
            {
                m.Annulation = cts.Token;
                try
                {
                    // Pile dédiée : une récursivité très profonde ne fait pas tomber l'interface
                    var th = new Thread(() =>
                    {
                        try { m.Executer(); }
                        catch (ErreurAlgo e) { erreur = e.Diagnostic.ToString(); }
                        catch (OperationCanceledException) { erreur = cts.IsCancellationRequested ? "Délai dépassé (boucle sans fin ?)" : "Saisies insuffisantes : le programme demande plus de valeurs que le test n'en donne."; }
                        catch (Exception e) { erreur = e.Message; }
                    }, 64 * 1024 * 1024);
                    th.Start();
                    if (!th.Join(TimeSpan.FromSeconds(SecondesParTest * 3))) { cts.Cancel(); th.Join(2000); erreur ??= "Délai dépassé (boucle sans fin ?)"; }
                }
                catch (Exception e) { erreur = e.Message; }
            }
            string obtenu = es.Sortie.ToString();
            var lignes = ResultatCorrection.Lignes(obtenu);
            var attendu = t.SortieAttendue.Select(l => l.TrimEnd()).ToArray();
            bool ok = erreur == null && lignes.Length == attendu.Length && lignes.Zip(attendu, Egales).All(x => x);
            bool recursif = m.ArbreAppels != null && ContientRecursion(m.ArbreAppels);
            return (new ResultatTest { Test = t, Reussi = ok, Obtenu = t.Cache ? null : obtenu, Erreur = t.Cache ? null : erreur }, recursif);
        }

        /// <summary>Deux lignes sont égales au texte près ; les nombres sont comparés à 1e-6 près (3.14159265 ≈ 3.1415927).</summary>
        private static bool Egales(string obtenu, string attendu)
        {
            if (obtenu == attendu) return true;
            var a = obtenu.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var b = attendu.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] == b[i]) continue;
                if (double.TryParse(a[i], NumberStyles.Float, CultureInfo.InvariantCulture, out var x) &&
                    double.TryParse(b[i], NumberStyles.Float, CultureInfo.InvariantCulture, out var y) &&
                    Math.Abs(x - y) <= 1e-6 * Math.Max(1, Math.Abs(y))) continue;
                return false;
            }
            return true;
        }

        private static bool ContientRecursion(NoeudAppel n)
        {
            foreach (var e in n.Enfants)
            {
                if (n.Routine.Length > 0 && string.Equals(e.Routine, n.Routine, StringComparison.OrdinalIgnoreCase)) return true;
                if (ContientRecursion(e)) return true;
            }
            return false;
        }

        private static ResultatExigence Verifier(string exigence, string code, Programme p, bool recursif)
        {
            var mots = new HashSet<string>(AnalyseurLexical.Decouper(code).Where(j => j.Type == TypeJeton.Mot).Select(j => j.Norme));
            bool ok; string explication;
            switch (exigence)
            {
                case "Fonction": ok = p.Routines.Any(r => r.EstFonction && r.FichierOrigine == null); explication = "écrivez au moins une Fonction."; break;
                case "Procedure": ok = p.Routines.Any(r => !r.EstFonction && r.FichierOrigine == null); explication = "écrivez au moins une Procédure."; break;
                case "Recursivite": ok = recursif; explication = "une routine doit s'appeler elle-même (pendant les tests)."; break;
                case "ParReference": ok = p.Routines.Any(r => r.Parametres.Any(x => x.ParReference)); explication = "utilisez un paramètre S ou E/S (passage par référence)."; break;
                case "Pour": ok = mots.Contains("pour") || mots.Contains("for"); explication = "utilisez une boucle Pour."; break;
                case "TantQue": ok = mots.Contains("tantque") || mots.Contains("while") || (mots.Contains("tant") && mots.Contains("que")); explication = "utilisez une boucle TantQue."; break;
                case "Repeter": ok = mots.Contains("repeter") || mots.Contains("repeat"); explication = "utilisez une boucle Répéter … Jusqu'à."; break;
                case "Tableau": ok = p.Globales.Concat(p.Routines.SelectMany(r => r.Symboles)).Any(s => s.Type.EstTableau && !s.Type.EstListe); explication = "utilisez un tableau."; break;
                case "Liste": ok = p.Globales.Concat(p.Routines.SelectMany(r => r.Symboles)).Any(s => s.Type.EstListe); explication = "utilisez une liste, une pile ou une file."; break;
                case "Structure": ok = p.Structures.Count > 0; explication = "définissez une Structure."; break;
                default: ok = true; explication = ""; break;
            }
            return new ResultatExigence { Nom = exigence, Respectee = ok, Explication = ok ? "" : explication };
        }
    }
}

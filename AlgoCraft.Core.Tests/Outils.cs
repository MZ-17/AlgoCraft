using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using AlgoCraft.Core;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AlgoCraft.Core.Tests
{
    /// <summary>Accès aux algorithmes de référence (dossier Algorithmes : .agc, .entrees, .attendu).</summary>
    internal static class Reference
    {
        public static string Dossier => Path.Combine(AppContext.BaseDirectory, "Algorithmes");

        public static string[] Noms() =>
            Directory.GetFiles(Dossier, "*.agc").Where(f => !f.EndsWith(".bib.agc")).Select(Path.GetFileNameWithoutExtension).OrderBy(n => n).ToArray();

        public static string Code(string nom) => File.ReadAllText(Path.Combine(Dossier, nom + ".agc"));

        public static string[] Entrees(string nom)
        {
            string f = Path.Combine(Dossier, nom + ".entrees");
            return File.Exists(f) ? File.ReadAllLines(f) : Array.Empty<string>();
        }

        public static string Attendu(string nom) => Normaliser(File.ReadAllText(Path.Combine(Dossier, nom + ".attendu")));

        public static string Normaliser(string s) => s.Replace("\r\n", "\n").TrimEnd('\n');

        /// <summary>
        /// Langages dans lesquels l'algorithme ne peut pas être traduit (fichier « nom.langages-exclus », un par ligne).
        /// Exemple : les listes de taille variable n'existent pas en C.
        /// </summary>
        public static string[] LangagesExclus(string nom)
        {
            string f = Path.Combine(Dossier, nom + ".langages-exclus");
            return File.Exists(f) ? File.ReadAllLines(f).Select(l => l.Trim()).Where(l => l.Length > 0).ToArray() : Array.Empty<string>();
        }

        /// <summary>Dossier temporaire neuf, où l'algorithme lit et écrit ses fichiers (algorithmes de fichiers et d'importation).</summary>
        public static string DossierTemporaire(string nom)
        {
            string d = Path.Combine(Path.GetTempPath(), "algocraft-tests", "interpreteur", nom + "-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(d);
            foreach (var lib in Directory.GetFiles(Dossier, "*.bib.agc")) File.Copy(lib, Path.Combine(d, Path.GetFileName(lib)), true);
            return d;
        }

        /// <summary>Exécute du pseudo-code dans un dossier temporaire (les bibliothèques « *.bib.agc » y sont copiées).</summary>
        public static string Executer(string nom, string code, string[] entrees) =>
            Compilateur.ExecuterDansDossier(code, DossierTemporaire(nom), entrees);

        /// <summary>Exécute l'algorithme avec ses entrées et compare à la sortie attendue.</summary>
        public static void Verifier(string nom)
        {
            var analyse = Compilateur.Analyser(Code(nom), Path.Combine(Dossier, nom + ".agc"));
            Assert.IsTrue(analyse.Reussi, $"{nom} ne devrait pas avoir d'erreur : {string.Join(" | ", analyse.Erreurs)}");
            string sortie = Executer(nom, Code(nom), Entrees(nom));
            Assert.AreEqual(Attendu(nom), Normaliser(sortie), $"Sortie différente pour {nom}");
        }
    }

    /// <summary>Lancement d'un programme externe (compilateurs et interpréteurs des langages cibles).</summary>
    internal static class Commande
    {
        public static bool Existe(string programme, string argument = "--version")
        {
            try
            {
                var r = Executer(programme, argument, null, Path.GetTempPath(), 30);
                return r.Code == 0;
            }
            catch { return false; }
        }

        public static (int Code, string Sortie, string Erreurs) Executer(string programme, string arguments, string entree, string dossier, int secondes = 120)
        {
            var info = new ProcessStartInfo(programme, arguments)
            {
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                WorkingDirectory = dossier,
                StandardOutputEncoding = System.Text.Encoding.UTF8,
                StandardErrorEncoding = System.Text.Encoding.UTF8,
            };
            info.Environment["PYTHONIOENCODING"] = "utf-8";
            info.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
            using var p = Process.Start(info);
            var sortie = p.StandardOutput.ReadToEndAsync();
            var erreurs = p.StandardError.ReadToEndAsync();
            try
            {
                if (entree != null)
                {
                    using var w = new StreamWriter(p.StandardInput.BaseStream, new System.Text.UTF8Encoding(false));
                    w.Write(entree);
                }
                else p.StandardInput.Close();
            }
            catch (IOException) { /* le programme s'est terminé sans lire toutes les saisies */ }
            if (!p.WaitForExit(secondes * 1000)) { try { p.Kill(true); } catch { } throw new TimeoutException($"{programme} {arguments} : délai dépassé"); }
            return (p.ExitCode, sortie.Result, erreurs.Result);
        }
    }
}

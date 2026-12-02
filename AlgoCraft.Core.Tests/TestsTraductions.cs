using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using AlgoCraft.Core.Generation;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AlgoCraft.Core.Tests
{
    /// <summary>
    /// Les traductions doivent produire exactement la même sortie que l'interpréteur.
    /// Chaque algorithme de référence est traduit, puis compilé et exécuté avec le vrai compilateur
    /// du langage s'il est installé sur la machine (sinon le test est « non concluant »).
    /// </summary>
    [TestClass]
    public class TestsTraductions
    {
        private static readonly string[] Langages = { "Python", "C", "C++", "C#", "Java", "JavaScript" };

        [TestMethod]
        public void ChaqueAlgorithmeSeTraduitDansChaqueLangage()
        {
            foreach (var nom in Reference.Noms())
                foreach (var langage in Langages)
                {
                    var r = Traducteur.Traduire(Reference.Code(nom), langage, Path.Combine(Reference.Dossier, nom + ".agc"));
                    if (Reference.LangagesExclus(nom).Contains(langage))
                    {
                        // Langage exclu : la traduction doit être refusée avec une explication claire.
                        Assert.IsFalse(r.Reussi, $"{nom} → {langage} : un refus était attendu");
                        Assert.IsTrue(r.Diagnostics.Count > 0, $"{nom} → {langage} : refus sans explication");
                        continue;
                    }
                    Assert.IsTrue(r.Reussi, $"{nom} → {langage} : {string.Join(" | ", r.Diagnostics)}");
                    Assert.IsFalse(string.IsNullOrWhiteSpace(r.Code), $"{nom} → {langage} : code vide");
                    StringAssert.Contains(r.Code, "AlgoCraft", $"{nom} → {langage} : en-tête manquant");
                }
        }

        [TestMethod]
        public void LeRegistreConnaitLesLangagesDemandes()
        {
            foreach (var l in new[] { "Python", "C", "C#", "Java", "JavaScript", "C++", "js", "csharp", "cpp", "py" })
                Assert.IsNotNull(Traducteur.Generateur(l), l);
            Assert.ThrowsException<ArgumentException>(() => Traducteur.Generateur("Cobol"));
        }

        [TestMethod, TestCategory("Traductions exécutées")]
        public void Python() => Comparer("Python", ".py", (d, f) => Executable("python3", "python") is string py
            ? new[] { (py, $"\"{f}\"") } : null);

        [TestMethod, TestCategory("Traductions exécutées")]
        public void JavaScript() => Comparer("JavaScript", ".js", (d, f) => Commande.Existe("node") ? new[] { ("node", $"\"{f}\"") } : null);

        [TestMethod, TestCategory("Traductions exécutées")]
        public void Java() => Comparer("Java", ".java", (d, f) =>
            Commande.Existe("javac", "-version") ? new[]
            {
                ("javac", $"-encoding UTF-8 \"{f}\""),
                ("java", "-Dstdout.encoding=UTF-8 -Dfile.encoding=UTF-8 -cp . Main")
            } : null, "Main");

        [TestMethod, TestCategory("Traductions exécutées")]
        public void C() => Comparer("C", ".c", (d, f) => Commande.Existe("gcc") ? new[]
        {
            ("gcc", $"-std=c99 -Wall -o programme \"{f}\" -lm"),
            (Path.Combine(d, ExecutableLocal("programme")), "")
        } : null);

        [TestMethod, TestCategory("Traductions exécutées")]
        public void Cpp() => Comparer("C++", ".cpp", (d, f) => Commande.Existe("g++") ? new[]
        {
            ("g++", $"-std=c++17 -Wall -o programme \"{f}\""),
            (Path.Combine(d, ExecutableLocal("programme")), "")
        } : null);

        [TestMethod, TestCategory("Traductions exécutées")]
        public void CSharp() => Comparer("C#", ".cs", (d, f) =>
        {
            File.WriteAllText(Path.Combine(d, "p.csproj"),
                "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework>" +
                "<ImplicitUsings>disable</ImplicitUsings><Nullable>disable</Nullable><AssemblyName>p</AssemblyName></PropertyGroup></Project>");
            return new[] { ("dotnet", "build -nologo -v q -o out"), ("dotnet", Path.Combine("out", "p.dll")) };
        }, "Program");

        // ── Outils ───────────────────────────────────────────────────────────

        private static string ExecutableLocal(string nom) => RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? nom + ".exe" : nom;

        private static string Executable(params string[] candidats)
        {
            foreach (var c in candidats) if (Commande.Existe(c)) return c;
            return null;
        }

        /// <summary>
        /// Traduit chaque algorithme de référence, l'écrit dans un dossier temporaire, lance les commandes
        /// (compilation puis exécution ; la dernière reçoit les saisies) et compare la sortie à celle attendue.
        /// </summary>
        private static void Comparer(string langage, string extension, Func<string, string, (string, string)[]> commandes, string nomFichier = "programme")
        {
            var echecs = new List<string>();
            bool outilAbsent = false;
            foreach (var nom in Reference.Noms())
            {
                if (Reference.LangagesExclus(nom).Contains(langage)) continue;
                string dossier = Path.Combine(Path.GetTempPath(), "algocraft-tests", langage.Replace("#", "sharp").Replace("+", "p"), nom);
                Directory.CreateDirectory(dossier);
                string fichier = Path.Combine(dossier, nomFichier + extension);
                var t = Traducteur.Traduire(Reference.Code(nom), langage, Path.Combine(Reference.Dossier, nom + ".agc"));
                Assert.IsTrue(t.Reussi, $"{nom} : traduction impossible");
                File.WriteAllText(fichier, t.Code);

                var etapes = commandes(dossier, fichier);
                if (etapes == null) { outilAbsent = true; break; }
                string sortie = null;
                for (int k = 0; k < etapes.Length; k++)
                {
                    bool derniere = k == etapes.Length - 1;
                    var (programme, args) = etapes[k];
                    var r = Commande.Executer(programme, args, derniere ? string.Join("\n", Reference.Entrees(nom)) + "\n" : null, dossier);
                    if (r.Code != 0)
                    {
                        echecs.Add($"{nom} : « {programme} {args} » a échoué ({r.Code}) : {Premiere(r.Erreurs + r.Sortie)}");
                        sortie = null;
                        break;
                    }
                    if (derniere) sortie = r.Sortie;
                }
                if (sortie != null && Reference.Normaliser(sortie) != Reference.Attendu(nom))
                    echecs.Add($"{nom} : sortie différente.\nAttendu :\n{Reference.Attendu(nom)}\nObtenu :\n{Reference.Normaliser(sortie)}");
            }
            if (outilAbsent) Assert.Inconclusive($"Compilateur ou interpréteur {langage} introuvable sur cette machine : test ignoré.");
            if (echecs.Count > 0) Assert.Fail($"{echecs.Count} échec(s) en {langage} :\n" + string.Join("\n\n", echecs));
        }

        private static string Premiere(string s)
        {
            s = s.Trim();
            int i = s.IndexOf('\n');
            return i < 0 ? s : s.Substring(0, Math.Min(i, 300));
        }
    }
}

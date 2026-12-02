using System;
using System.IO;
using System.Linq;
using AlgoCraft.Core.Generation;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AlgoCraft.Core.Tests
{
    /// <summary>
    /// Version 5 : les exemples livrés (dossier Examples) se compilent, s'exécutent sans erreur quand ils ne demandent
    /// pas de saisie, et se traduisent dans chaque langage (le C peut refuser les listes, avec une explication).
    /// </summary>
    [TestClass]
    public class TestsExemplesLivres5
    {
        private static string Dossier => Path.Combine(AppContext.BaseDirectory, "Examples");
        private static readonly string[] Langages = { "Python", "C", "C++", "C#", "Java", "JavaScript" };

        [TestMethod]
        public void ChaqueExempleSeCompileEtSExecute()
        {
            var fichiers = Directory.GetFiles(Dossier, "*.agc");
            Assert.IsTrue(fichiers.Count(f => Path.GetFileName(f).StartsWith("V5_")) >= 6, "exemples version 5 manquants");
            string temp = Path.Combine(Path.GetTempPath(), "algocraft-tests", "exemples-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(temp);
            foreach (var f in fichiers) File.Copy(f, Path.Combine(temp, Path.GetFileName(f)));
            foreach (var f in fichiers)
            {
                string nom = Path.GetFileName(f), code = File.ReadAllText(f), chemin = Path.Combine(temp, nom);
                var r = Compilateur.Analyser(code, chemin);
                Assert.IsTrue(r.Reussi, $"{nom} : {string.Join(" | ", r.Erreurs)}");
                if (!code.Contains("Lire(") && r.Programme.Corps.Instructions.Count > 0)
                    Assert.IsFalse(string.IsNullOrEmpty(Compilateur.ExecuterDansDossier(code, temp)), $"{nom} : aucune sortie");
                foreach (var l in Langages)
                {
                    var t = Traducteur.Traduire(code, l, chemin);
                    Assert.IsTrue(t.Reussi || (l == "C" && t.Diagnostics.Count > 0), $"{nom} → {l} : {string.Join(" | ", t.Diagnostics)}");
                }
            }
        }

        [TestMethod]
        public void LesExemplesVersion5SontCommentes()
        {
            foreach (var f in Directory.GetFiles(Dossier, "V5_*.agc"))
            {
                var lignes = File.ReadAllLines(f);
                int commentaires = lignes.Count(l => l.Contains("//"));
                Assert.IsTrue(commentaires * 4 >= lignes.Length, $"{Path.GetFileName(f)} : pas assez de commentaires ({commentaires}/{lignes.Length})");
            }
        }
    }
}

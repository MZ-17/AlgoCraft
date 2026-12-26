using System;
using System.IO;
using System.Linq;
using System.Text;
using AlgoCraft.Core.Generation;
using AlgoCraft.Core.Outils;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AlgoCraft.Core.Tests
{
    /// <summary>Traductions fidèles à AlgoCraft dans les cas limites, et enregistrement sans perte.</summary>
    [TestClass]
    public class TestsFiabilite
    {
        private static string Traduire(string code, string langage)
        {
            var r = Traducteur.Traduire(code, langage);
            Assert.IsTrue(r.Reussi, string.Join(" | ", r.Diagnostics));
            return r.Code;
        }

        private const string Factorielle = "Variables\n f, i, n : entier\nDebut\n Lire(n)\n f <- 1\n Pour i de 1 à n\n  f <- f * i\n FinPour\n Ecrire(f)\nFin";

        [TestMethod]
        public void UnProduitQuiPeutDeborderEstVerifie()
        {
            StringAssert.Contains(Traduire(Factorielle, "C"), "f = produit_sur(f, i);");
            StringAssert.Contains(Traduire(Factorielle, "C++"), "f = produit_sur(f, i);");
            StringAssert.Contains(Traduire(Factorielle, "C#"), "f = checked(f * i);");
            StringAssert.Contains(Traduire(Factorielle, "Java"), "f = Math.multiplyExact(f, i);");
        }

        [TestMethod]
        public void UnCalculQuiNePeutPasDeborderResteSimple()
        {
            string table = "Variables\n i, j : entier\nDebut\n Pour i de 1 à 10\n  Pour j de 1 à 10\n   Ecrire(i * j)\n  FinPour\n FinPour\nFin";
            foreach (var l in new[] { "C", "C++", "C#", "Java" })
            {
                string code = Traduire(table, l);
                StringAssert.Contains(code, "i * j", l);
                Assert.IsFalse(code.Contains("_sur") || code.Contains("checked") || code.Contains("Exact"), l);
            }
        }

        [TestMethod]
        public void LaVerificationDesDebordementsSeDesactive()
        {
            try
            {
                GenerateurCode.VerifierDebordements = false;
                StringAssert.Contains(Traduire(Factorielle, "Java"), "f = f * i;");
            }
            finally { GenerateurCode.VerifierDebordements = true; }
        }

        [TestMethod]
        public void BorneFixeSansVariableSupplementaire() =>
            StringAssert.Contains(Traduire(Factorielle, "C"), "for (i = 1; i <= n; i++)");

        [TestMethod]
        public void DivisionParZeroSignaleeEnJavaScript()
        {
            string code = Traduire("Variables\n a : entier\nDebut\n Lire(a)\n Ecrire(5 div a, 5 mod a, 7 div 2)\nFin", "JavaScript");
            StringAssert.Contains(code, "div(5, a)");
            StringAssert.Contains(code, "mod(5, a)");
            StringAssert.Contains(code, "Math.trunc(7 / 2)");   // diviseur écrit en dur : écriture simple
        }

        [TestMethod]
        public void EnregistrerRemplaceSansLaisserDeCopie()
        {
            string dossier = Reference.DossierTemporaire("fichier-sur"), f = Path.Combine(dossier, "élève.agc");
            FichierSur.Ecrire(f, "un", Encoding.UTF8);
            FichierSur.Ecrire(f, "deux é", Encoding.UTF8);
            Assert.AreEqual("deux é", File.ReadAllText(f));
            Assert.AreEqual(0, Directory.GetFiles(dossier, "*.tmp").Length);
        }

        [TestMethod]
        public void EnregistrerUnFichierEnLectureSeuleEchoueSansLAbimer()
        {
            string dossier = Reference.DossierTemporaire("lecture-seule"), f = Path.Combine(dossier, "a.agc");
            File.WriteAllText(f, "original");
            File.SetAttributes(f, FileAttributes.ReadOnly);
            try
            {
                try { FichierSur.Ecrire(f, "autre"); } catch (UnauthorizedAccessException) { }
                if (Environment.UserName != "root") Assert.AreEqual("original", File.ReadAllText(f));
            }
            finally { File.SetAttributes(f, FileAttributes.Normal); }
        }
    }
}

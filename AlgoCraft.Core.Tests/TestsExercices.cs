using System;
using System.IO;
using System.Linq;
using AlgoCraft.Core.Outils;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AlgoCraft.Core.Tests
{
    /// <summary>Version 5 : exercices .agcexo (tests visibles et cachés, indices, exigences, note sur 20).</summary>
    [TestClass]
    public class TestsExercices
    {
        private static string Dossier => Path.Combine(AppContext.BaseDirectory, "Exercices");
        private static Exercice Charger(string nom) => Exercice.Charger(Path.Combine(Dossier, nom + ".agcexo"));

        private const string SolutionFactorielle =
            "Fonction Factorielle(n : entier) : entier\nVariables\n r, i : entier\nDebut\n r <- 1\n Pour i de 2 à n\n  r <- r * i\n FinPour\n Retourne r\nFinFonction\n" +
            "Variables\n n : entier\nDebut\n Lire(n)\n Ecrire(n, \"! = \", Factorielle(n))\nFin";

        [TestMethod]
        public void LesExercicesLivresSontBienEcrits()
        {
            var fichiers = Directory.GetFiles(Dossier, "*.agcexo");
            Assert.IsTrue(fichiers.Length >= 3, "exercices manquants");
            foreach (var f in fichiers)
            {
                var ex = Exercice.Charger(f);
                Assert.AreEqual(0, ex.Problemes.Count, $"{Path.GetFileName(f)} : {string.Join(" | ", ex.Problemes)}");
                Assert.IsTrue(ex.Indices.Count >= 2, $"{Path.GetFileName(f)} : au moins deux indices");
                Assert.IsTrue(ex.Tests.Any(t => t.Cache) && ex.Tests.Any(t => !t.Cache), $"{Path.GetFileName(f)} : tests visibles et cachés");
                Assert.IsTrue(Compilateur.Analyser(ex.Modele).Diagnostics.All(d => d.Gravite != Diagnostics.Gravite.Erreur || ex.Modele.Contains("compléter")),
                    $"{Path.GetFileName(f)} : modèle illisible");
            }
        }

        [TestMethod]
        public void UneBonneSolutionObtientVingt()
        {
            var r = Correcteur.Corriger(Charger("01_Factorielle"), SolutionFactorielle);
            Assert.AreEqual(20, r.Note, string.Join("\n", r.Rapport()));
            Assert.AreEqual(4, r.TestsReussis);
        }

        [TestMethod]
        public void LeModeleNonCompleteEstUneErreurOuZero()
        {
            var ex = Charger("01_Factorielle");
            Assert.IsTrue(Correcteur.Corriger(ex, ex.Modele).Note < 10);
        }

        [TestMethod]
        public void SansESLaProcedureEchoueEtLExigenceLeDit()
        {
            const string sansES =
                "Procedure Ordonner(a : entier, b : entier)\nVariables\n t : entier\nDebut\n Si a > b Alors\n  t <- a\n  a <- b\n  b <- t\n FinSi\nFin\n" +
                "Variables\n x, y : entier\nDebut\n Lire(x)\n Lire(y)\n Ordonner(x, y)\n Ecrire(x, y)\nFin";
            var ex = Charger("02_Echange_ES");
            var r = Correcteur.Corriger(ex, sansES);
            Assert.IsFalse(r.Exigences.First(e => e.Nom == "ParReference").Respectee);
            Assert.IsTrue(r.TestsReussis < r.Tests.Count);
            var avecES = Correcteur.Corriger(ex, sansES.Replace("(a : entier, b : entier)", "(E/S a : entier, E/S b : entier)"));
            Assert.AreEqual(20, avecES.Note, string.Join("\n", avecES.Rapport()));
        }

        [TestMethod]
        public void LesTestsCachesNeMontrentPasLaReponse()
        {
            var r = Correcteur.Corriger(Charger("01_Factorielle"), SolutionFactorielle.Replace("r <- 1\n", "r <- 2\n"));
            foreach (var t in r.Tests.Where(t => t.Test.Cache)) { Assert.IsNull(t.Obtenu); Assert.IsFalse(t.Reussi); }
            string rapport = string.Join("\n", r.Rapport());
            Assert.IsFalse(rapport.Contains("3628800"), "la réponse d'un test caché ne doit pas apparaître");
        }

        [TestMethod]
        public void UneBoucleSansFinNeBloquePasLaCorrection()
        {
            Correcteur.SecondesParTest = 1;
            try
            {
                var r = Correcteur.Corriger(Charger("01_Factorielle"),
                    SolutionFactorielle.Replace(" Pour i de 2 à n\n  r <- r * i\n FinPour\n", " TantQue Vrai Faire\n  r <- 1\n FinTantQue\n"));
                Assert.AreEqual(0, r.TestsReussis);
                Assert.IsNotNull(r.Tests[0].Erreur);   // « Boucle arrêtée après 1 secondes… »
            }
            finally { Correcteur.SecondesParTest = 3; }
        }

        [TestMethod]
        public void LaPileDesParenthesesEstCorrigee()
        {
            const string solution =
                "Variables\n e, c, h : chaine\n p : pile de chaine\n i : entier\n ok : booleen\nDebut\n Lire(e)\n ok <- Vrai\n" +
                " Pour i de 0 à Longueur(e) - 1\n  c <- e[i]\n  Si c = \"(\" ou c = \"[\" ou c = \"{\" Alors\n   Empiler(p, c)\n" +
                "  SinonSi c = \")\" ou c = \"]\" ou c = \"}\" Alors\n   Si EstVide(p) Alors\n    ok <- Faux\n   Sinon\n    h <- Depiler(p)\n" +
                "    Si (h = \"(\" et c <> \")\") ou (h = \"[\" et c <> \"]\") ou (h = \"{\" et c <> \"}\") Alors\n     ok <- Faux\n    FinSi\n   FinSi\n  FinSi\n FinPour\n" +
                " Si ok et EstVide(p) Alors\n  Ecrire(\"équilibrée\")\n Sinon\n  Ecrire(\"non équilibrée\")\n FinSi\nFin";
            var r = Correcteur.Corriger(Charger("03_Parentheses_Pile"), solution);
            Assert.AreEqual(20, r.Note, string.Join("\n", r.Rapport()));
        }

        [TestMethod]
        public void UnExerciceSeRelitApresEnregistrement()
        {
            var ex = Charger("02_Echange_ES");
            var relu = Exercice.Lire(ex.EnTexte());
            Assert.AreEqual(ex.Titre, relu.Titre);
            Assert.AreEqual(ex.Enonce, relu.Enonce);
            Assert.AreEqual(ex.Tests.Count, relu.Tests.Count);
            Assert.AreEqual(ex.Modele, relu.Modele);
            Assert.AreEqual(0, relu.Problemes.Count, string.Join(" | ", relu.Problemes));
        }

        [TestMethod]
        public void UnFichierMalEcritEstSignaleAuProfesseur()
        {
            var ex = Exercice.Lire("Titre : X\nTest : 1 2\nExige : Boucle\nn'importe quoi");
            Assert.AreEqual(4, ex.Problemes.Count, string.Join(" | ", ex.Problemes));   // test mal écrit, exigence inconnue, ligne incomprise, aucun test valide
        }
    }
}

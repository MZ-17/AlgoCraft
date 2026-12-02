using System;
using System.IO;
using System.Linq;
using AlgoCraft.Core.Outils;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AlgoCraft.Core.Tests
{
    /// <summary>Version 5.1 — volet enseignant : copies rendues, tableau de bord de la classe, assistant d'exercice.</summary>
    [TestClass]
    public class TestsEnseignant
    {
        private const string Exercice = @"Titre : Double
Enonce :
  Lire un entier n et afficher son double.
Exige : Pour
Test : 3 => 6
Test cache : 10 => 20
Modele :
Algorithme Double
";

        private const string Juste = @"Algorithme Double
Variables
    n, i, d : entier
Debut
    Lire(n)
    d <- 0
    Pour i allant de 1 à 2 Faire
        d <- d + n
    FinPour
    Ecrire(d)
Fin
";

        private const string Faux = @"Algorithme Double
Variables
    n : entier
Debut
    Lire(n)
    Ecrire(n + 2)
Fin
";

        private static CopieRendue Rendre(string eleve, string code, double? forcerNote = null)
        {
            var ex = Outils.Exercice.Lire(Exercice);
            var c = CopieRendue.Depuis(Correcteur.Corriger(ex, code), eleve, "TIPDA-2", code, "double.agcexo", 1);
            if (forcerNote.HasValue) c.Note = forcerNote.Value;
            return c;
        }

        [TestMethod]
        public void UneCopieSeRelitALIdentique()
        {
            var c = Rendre("Awa", Juste);
            Assert.AreEqual(20, c.Note);
            Assert.AreEqual(2, c.TestsTotal);
            string chemin = Path.Combine(Path.GetTempPath(), "algocraft-tests", Guid.NewGuid().ToString("N") + CopieRendue.Extension);
            Directory.CreateDirectory(Path.GetDirectoryName(chemin));
            c.Enregistrer(chemin);
            var lue = CopieRendue.Charger(chemin);
            Assert.AreEqual("Awa", lue.Eleve);
            Assert.AreEqual("Double", lue.Exercice);
            Assert.AreEqual(20, lue.Note);
            Assert.AreEqual(Juste, lue.Code);
            Assert.IsTrue(lue.Tests[1].Cache);
            Assert.AreEqual("Awa - Double.agcrendu", lue.NomFichier());
        }

        [TestMethod]
        public void UnFichierQuelconqueEstRefuse()
        {
            Assert.ThrowsException<FormatException>(() => CopieRendue.Lire("{\"Format\":\"autre\"}"));
        }

        [TestMethod]
        public void LeTableauCalculeMoyennesEtReussiteParTest()
        {
            var t = new TableauClasse(new[] { Rendre("Awa", Juste), Rendre("Paul", Faux), Rendre("Inès", Juste) });
            CollectionAssert.AreEqual(new[] { "Awa", "Inès", "Paul" }, t.Eleves.ToArray());
            var s = t.Statistiques("Double");
            Assert.AreEqual(3, s.Copies);
            Assert.AreEqual(2, s.Reussites);
            Assert.AreEqual(20, s.Maximum);
            Assert.AreEqual(2.0 / 3, s.ReussiteParTest[0].taux, 1e-9);
            Assert.IsTrue(s.ExigencesManquees.Any(e => e.nom == "Pour" && e.copies == 1));
            Assert.AreEqual("Paul", t.EnDifficulte().Single().eleve);
            StringAssert.Contains(t.EnCsv(), "\"Paul\";");
        }

        [TestMethod]
        public void LaMeilleureCopieDUnEleveEstRetenue()
        {
            var t = new TableauClasse(new[] { Rendre("Awa", Faux), Rendre("awa", Juste) });
            Assert.AreEqual(1, t.Eleves.Count);
            Assert.AreEqual(20, t.Copie("Awa", "Double").Note);
        }

        [TestMethod]
        public void LaRecorrectionIgnoreUneNoteModifieeParLEleve()
        {
            var triche = Rendre("Paul", Faux, forcerNote: 20);
            var t = new TableauClasse(new[] { triche });
            int n = t.Recorriger(new[] { ("double.agcexo", Outils.Exercice.Lire(Exercice)) });
            Assert.AreEqual(1, n);
            Assert.IsTrue(triche.Recorrigee);
            Assert.IsTrue(triche.Note < 10);
        }

        [TestMethod]
        public void LAssistantCalculeLesSortiesDepuisLaSolution()
        {
            var ex = Outils.Exercice.Lire("Titre : Carré\nEnonce :\n  n²\nTest : 4 => \nTest cache : 7 => \n");
            var erreurs = AssistantExercice.CalculerSorties(ex, "Algorithme C\nVariables\n    n : entier\nDebut\n    Lire(n)\n    Ecrire(n * n)\nFin\n");
            Assert.AreEqual(0, erreurs.Count);
            CollectionAssert.AreEqual(new[] { "16" }, ex.Tests[0].SortieAttendue);
            CollectionAssert.AreEqual(new[] { "49" }, ex.Tests[1].SortieAttendue);
            var relu = Outils.Exercice.Lire(ex.EnTexte());
            Assert.AreEqual("49", relu.Tests[1].SortieAttendue.Single());
            Assert.IsTrue(relu.Tests[1].Cache);
        }
    }
}

using System;
using System.IO;
using System.Linq;
using AlgoCraft.Core.Diagnostics;
using AlgoCraft.Core.Generation;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AlgoCraft.Core.Tests
{
    /// <summary>
    /// Version 5 : listes / piles / files, fichiers texte (bac à sable) et « Importer ».
    /// </summary>
    [TestClass]
    public class TestsVersion5
    {
        private static string Dossier()
        {
            string d = Path.Combine(Path.GetTempPath(), "algocraft-tests", "v5-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(d);
            return d;
        }

        private static string Executer(string code, string dossier = null, params string[] entrees) =>
            Reference.Normaliser(Compilateur.ExecuterDansDossier(code, dossier, entrees));

        private static ErreurExecution ErreurExecution(string code, string dossier)
        {
            try { Compilateur.ExecuterDansDossier(code, dossier); }
            catch (ErreurExecution e) { return e; }
            Assert.Fail("Une erreur d'exécution était attendue.");
            return null;
        }

        // ── Listes ──────────────────────────────────────────────────────────

        [TestMethod]
        public void UneListeCommenceVideEtGrandit()
        {
            Assert.AreEqual("0\n3\n7", Executer(
                "Variables\n l : liste de entier\nDebut\n Ecrire(Longueur(l))\n Ajouter(l, 5)\n Ajouter(l, 7)\n Inserer(l, 0, 1)\n" +
                " Ecrire(Longueur(l))\n Ecrire(l[2])\nFin"));
        }

        [TestMethod]
        public void PileEtFileRespectentLeurOrdre()
        {
            Assert.AreEqual("3 2 1\n1 2 3", Executer(
                "Variables\n p : pile de entier\n f : file de entier\n i : entier\nDebut\n" +
                " Pour i de 1 à 3\n  Empiler(p, i)\n  Enfiler(f, i)\n FinPour\n" +
                " Ecrire(Depiler(p), \" \", Depiler(p), \" \", Depiler(p))\n" +
                " Ecrire(Defiler(f), \" \", Defiler(f), \" \", Defiler(f))\nFin"));
        }

        [TestMethod]
        public void DepilerUnePileVideEstUneErreurClaire()
        {
            var e = ErreurExecution("Variables\n p : pile de entier\nDebut\n Ecrire(Depiler(p))\nFin", null);
            Assert.AreEqual(4, e.Diagnostic.Ligne);
        }

        [TestMethod]
        public void AjouterUnTexteDansUneListeDEntiersEstRefuse()
        {
            var r = Compilateur.Analyser("Variables\n l : liste de entier\nDebut\n Ajouter(l, \"a\")\nFin");
            Assert.IsFalse(r.Reussi);
        }

        [TestMethod]
        public void LesListesSontRefuseesEnCAvecUneExplication()
        {
            var t = Traducteur.Traduire("Variables\n l : liste de entier\nDebut\n Ajouter(l, 1)\nFin", "C");
            Assert.IsFalse(t.Reussi);
            StringAssert.Contains(string.Join(" ", t.Diagnostics), "C");
            Assert.IsTrue(Traducteur.Traduire("Variables\n l : liste de entier\nDebut\n Ajouter(l, 1)\nFin", "C++").Reussi);
        }

        // ── Fichiers : bac à sable ──────────────────────────────────────────

        [TestMethod]
        public void SansDossierLesFichiersDemandentDEnregistrer()
        {
            var e = ErreurExecution("Debut\n Ecrire(LireFichier(\"a.txt\"))\nFin", null);
            StringAssert.Contains(e.Diagnostic.Message, "enregistrez");
        }

        [TestMethod]
        public void LesCheminsQuiSortentDuDossierSontRefuses()
        {
            string d = Dossier();
            foreach (var chemin in new[] { "../secret.txt", "/etc/passwd.txt", "C:/Windows/a.txt", "sous/../../a.txt" })
                ErreurExecution($"Debut\n EcrireFichier(\"{chemin}\", \"x\")\nFin", d);
            Assert.AreEqual(0, Directory.GetFiles(Path.GetDirectoryName(d), "secret.txt").Length);
        }

        [TestMethod]
        public void SeulsLesFichiersTexteSontPermis()
        {
            string d = Dossier();
            var e = ErreurExecution("Debut\n EcrireFichier(\"virus.exe\", \"x\")\nFin", d);
            StringAssert.Contains(e.Diagnostic.Message, ".exe");
            Assert.IsFalse(File.Exists(Path.Combine(d, "virus.exe")));
        }

        [TestMethod]
        public void EcrireLirePuisAjouterDansLeDossier()
        {
            string d = Dossier();
            Assert.AreEqual("Vrai\n2\nb", Executer(
                "Variables\n l : liste de chaine\nDebut\n EcrireFichier(\"t.txt\", \"a\")\n AjouterFichier(\"t.txt\", \"\")\n AjouterFichier(\"t.txt\", \"b\")\n" +
                " Ecrire(FichierExiste(\"t.txt\"))\n l <- LignesFichier(\"t.txt\")\n Ecrire(Longueur(l))\n Ecrire(l[1])\nFin", d));
            Assert.IsTrue(File.Exists(Path.Combine(d, "t.txt")));
        }

        // ── Importer ────────────────────────────────────────────────────────

        [TestMethod]
        public void ImporterUtiliseLesRoutinesDUnAutreFichier()
        {
            string d = Dossier();
            File.WriteAllText(Path.Combine(d, "maths.agc"), "Fonction Carre(x : entier) : entier\nDebut\n Retourne x * x\nFinFonction\n");
            Assert.AreEqual("49", Executer("Importer \"maths\"\nDebut\n Ecrire(Carre(7))\nFin", d));
        }

        [TestMethod]
        public void ImporterSansEnregistrerOuFichierAbsentEstSignale()
        {
            Assert.IsFalse(Compilateur.Analyser("Importer \"maths.agc\"\nDebut\nFin").Reussi);
            string d = Dossier();
            var r = Compilateur.Analyser("Importer \"absent.agc\"\nDebut\nFin", Path.Combine(d, "a.agc"));
            Assert.IsFalse(r.Reussi);
            Assert.AreEqual(1, r.Erreurs.First().Ligne);
        }

        [TestMethod]
        public void ImportationCirculaireDetectee()
        {
            string d = Dossier();
            File.WriteAllText(Path.Combine(d, "a.agc"), "Importer \"b.agc\"\nProcedure A()\nDebut\nFin\n");
            File.WriteAllText(Path.Combine(d, "b.agc"), "Importer \"a.agc\"\nProcedure B()\nDebut\nFin\n");
            var r = Compilateur.Analyser(File.ReadAllText(Path.Combine(d, "a.agc")), Path.Combine(d, "a.agc"));
            Assert.IsFalse(r.Reussi);
        }

        [TestMethod]
        public void ImporterRefuseLesCheminsAbsolus()
        {
            string d = Dossier();
            var r = Compilateur.Analyser("Importer \"../x.agc\"\nDebut\nFin", Path.Combine(d, "a.agc"));
            Assert.IsFalse(r.Reussi);
        }

        // ── Traduction des mots-clés ────────────────────────────────────────

        [TestMethod]
        public void LesMotsDesListesSeTraduisentEnAnglais()
        {
            string en = Lexique.TraducteurMotsCles.VersAnglais("Importer \"x.agc\"\nVariables\n file : file de entier\n p : pile de reel\nDebut\n Enfiler(file, 1)\nFin");
            StringAssert.Contains(en, "Import \"x.agc\"");
            StringAssert.Contains(en, "file : queue of integer");
            StringAssert.Contains(en, "p : stack of real");
            StringAssert.Contains(en, "Enqueue(file, 1)");
        }
    }
}

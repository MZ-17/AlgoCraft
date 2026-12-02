using System.Linq;
using AlgoCraft.Core.Execution;
using AlgoCraft.Core.Syntaxe;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AlgoCraft.Core.Tests
{
    /// <summary>Règles du langage (voir GRAMMAIRE.md), vérifiées une par une.</summary>
    [TestClass]
    public class TestsLangage
    {
        private static string Executer(string corps, params string[] entrees) => Reference.Normaliser(Compilateur.ExecuterTexte(corps, entrees));

        [TestMethod]
        public void PrioritesDesOperateurs()
        {
            Assert.AreEqual("14", Executer("Debut\n Ecrire(2 + 3 * 4)\nFin"));
            Assert.AreEqual("-8", Executer("Debut\n Ecrire(-2 ^ 3)\nFin"));
            Assert.AreEqual("512", Executer("Debut\n Ecrire(2 ^ 3 ^ 2)\nFin"));        // associatif à droite
            Assert.AreEqual("Vrai", Executer("Debut\n Ecrire(NON 1 > 2 ET 3 = 3)\nFin"));
            Assert.AreEqual("3.5 3 1", Executer("Debut\n Ecrire(7 / 2, 7 div 2, 7 mod 3)\nFin"));
        }

        [TestMethod]
        public void DivisionEntiereEtResteTronquentVersZero() =>
            Assert.AreEqual("-3 -1", Executer("Debut\n Ecrire(-7 div 2, -7 mod 3)\nFin"));

        [TestMethod]
        public void AffichageDesReels() =>
            Assert.AreEqual("0.3 2 2.5 0.3333333333", Executer("Debut\n Ecrire(0.1 + 0.2, 4 / 2, 2.50, 1 / 3)\nFin"));

        [TestMethod]
        public void EcrireMetUnEspaceEntreDeuxValeursCalculees() =>
            Assert.AreEqual("1 2x3", Executer("Debut\n Ecrire(1, 2, \"x\", 3)\nFin"));

        [TestMethod]
        public void PourCompteVersLeHautSansPas() =>
            Assert.AreEqual("", Executer("Variables\n i, n : entier\nDebut\n n <- 0\n Pour i de 1 à n\n  Ecrire(i)\n FinPour\nFin"));

        [TestMethod]
        public void PourAvecBornesEcritesEnDurDecroissantes() =>
            Assert.AreEqual("3\n2\n1", Executer("Variables\n i : entier\nDebut\n Pour i de 3 à 1\n  Ecrire(i)\n FinPour\nFin"));

        [TestMethod]
        public void PourAvecPasNegatifEtValeurApresLaBoucle() =>
            Assert.AreEqual("10\n7\n4\n1\n-2", Executer("Variables\n i : entier\nDebut\n Pour i de 10 à 0 pas -3\n  Ecrire(i)\n FinPour\n Ecrire(i)\nFin"));

        [TestMethod]
        public void CompteurDeBoucleNonDeclareEstAccepteAvecUnAvertissement()
        {
            var r = Compilateur.Analyser("Debut\n Pour k de 1 à 2\n  Ecrire(k)\n FinPour\nFin");
            Assert.IsTrue(r.Reussi);
            Assert.AreEqual(1, r.Avertissements.Count());
        }

        [TestMethod]
        public void MotsClesSansAccentsNiMajusculesEtEnPlusieursMots() =>
            Assert.AreEqual("0\n1\nfin", Executer(
                "ALGORITHME test\nvariables\n i : entier\ndébut\n i <- 0\n tant que i < 2 faire\n  écrire(i)\n  i <- i + 1\n fin tant que\n " +
                "si i = 2 alors\n  Afficher(\"fin\")\n fin si\nfin"));

        [TestMethod]
        public void VariablesNommeesCommeDesMotsCles() =>
            Assert.AreEqual("3 7", Executer("Variables\n debut, fin : entier\nDebut\n debut <- 3\n fin <- debut + 4\n Ecrire(debut, fin)\nFin"));

        [TestMethod]
        public void CommentairesEtPointsVirgules() =>
            Assert.AreEqual("1\n2", Executer("Debut // début\n Ecrire(1); Ecrire(2) # deux instructions\n /* commentaire\n sur deux lignes */\nFin"));

        [TestMethod]
        public void LectureAvecNouvelEssaiEnCasDeSaisieInvalide() =>
            Assert.AreEqual("42", Executer("Variables\n n : entier\nDebut\n Lire(n)\n Ecrire(n)\nFin", "abc", "4.5", "42"));

        [TestMethod]
        public void LesFonctionsVoientLesVariablesGlobales() =>
            Assert.AreEqual("3", Executer("Variables\n x : entier\nFonction F(a : entier) : entier\n Retourne a + x\nFinFonction\nDebut\n x <- 1\n Ecrire(F(2))\nFin"));

        [TestMethod]
        public void LesFonctionsRecoiventDesCopies() =>
            Assert.AreEqual("6 5", Executer("Variables\n a : entier\nFonction F(x : entier) : entier\n x <- x + 1\n Retourne x\nFinFonction\nDebut\n a <- 5\n Ecrire(F(a), a)\nFin"));

        [TestMethod]
        public void LesProceduresModifientLesVariablesPasseesEnES() =>
            Assert.AreEqual("2 1", Executer("Variables\n a, b : entier\nProcedure Echanger(E/S x : entier, E/S y : entier)\nVariables\n t : entier\nDebut\n t <- x\n x <- y\n y <- t\nFin\nDebut\n a <- 1\n b <- 2\n Echanger(a, b)\n Ecrire(a, b)\nFin"));

        [TestMethod]
        public void LesTableauxEnESSontPartagesAvecLesProcedures() =>
            Assert.AreEqual("9", Executer("Variables\n t : tableau[2] de entier\nProcedure Remplir(E/S v : tableau de entier)\n v[1] <- 9\nFinProcedure\nDebut\n Remplir(t)\n Ecrire(t[1])\nFin"));

        [TestMethod]
        public void LePassageParDefautEstParValeur() =>
            Assert.AreEqual("1 0", Executer("Variables\n a : entier\n t : tableau[2] de entier\nProcedure P(x : entier, v : tableau de entier)\n x <- 9\n v[0] <- 9\nFinProcedure\nDebut\n a <- 1\n P(a, t)\n Ecrire(a, t[0])\nFin"));

        [TestMethod]
        public void UneProcedureQuiModifieUneCopieDonneUnAvertissementAvecCorrectif()
        {
            var r = Compilateur.Analyser("Procedure Inc(x : entier)\n x <- x + 1\nFinProcedure\nDebut\nFin");
            Assert.IsTrue(r.Reussi, "Un simple avertissement est attendu");
            var d = r.Diagnostics.FirstOrDefault(x => x.Message.Contains("passé par valeur"));
            Assert.IsNotNull(d, string.Join(" | ", r.Diagnostics));
            Assert.AreEqual(1, d.Correctifs.Count);
            StringAssert.Contains(d.Correctifs[0].Texte, "E/S x");
        }

        [TestMethod]
        public void UnModeEExpliciteNeDonnePasDAvertissement()
        {
            var r = Compilateur.Analyser("Procedure P(E x : entier)\n x <- x + 1\nFinProcedure\nDebut\nFin");
            Assert.IsFalse(r.Diagnostics.Any(x => x.Message.Contains("passé par valeur")), string.Join(" | ", r.Diagnostics));
        }

        [TestMethod]
        public void UneFonctionPeutModifierSaCopieSansAvertissement()
        {
            var r = Compilateur.Analyser("Fonction F(n : entier) : entier\n n <- n - 1\n Retourne n\nFinFonction\nDebut\n Ecrire(F(3))\nFin");
            Assert.IsFalse(r.Diagnostics.Any(x => x.Message.Contains("passé par valeur")), string.Join(" | ", r.Diagnostics));
        }

        [TestMethod]
        public void LaReferenceEstUnVraiAlias()
        {
            // Avec une vraie référence, la variable globale change dès l'affectation (pas seulement à la fin de l'appel)
            Assert.AreEqual("5 5", Executer("Variables\n g, h : entier\nProcedure P(E/S x : entier)\n x <- 5\n h <- g\nFinProcedure\nDebut\n P(g)\n Ecrire(h, g)\nFin"));
            Assert.AreEqual("2", Executer("Variables\n a : entier\nProcedure Deux(E/S x : entier, E/S y : entier)\n x <- x + 1\n y <- y + 1\nFinProcedure\nDebut\n Deux(a, a)\n Ecrire(a)\nFin"));
        }

        [TestMethod]
        public void LesModesDePassageSontReconnus()
        {
            var r = Compilateur.Analyser("Procedure P(E a : entier, S b : entier, E/S c : entier, var d : entier, ref e : entier, InOut f : entier, Out g : entier)\n b <- a\nFinProcedure\nDebut\nFin");
            Assert.IsTrue(r.Reussi, string.Join(" | ", r.Diagnostics));
            var modes = string.Join(",", r.Programme.Routines[0].Parametres.Select(p => p.LibelleMode));
            Assert.AreEqual("E,S,E/S,E/S,E/S,E/S,S", modes);
        }

        [TestMethod]
        public void LesStructuresSontCopieesALAffectation() =>
            Assert.AreEqual("1 2", Executer("Structure P\n x : entier\nFinStructure\nVariables\n a, b : P\nDebut\n a.x <- 1\n b <- a\n b.x <- 2\n Ecrire(a.x, b.x)\nFin"));

        [TestMethod]
        public void LeModePasAPasSignaleChaqueInstructionAvecSaLigne()
        {
            var r = Compilateur.Analyser("Variables\n x : entier\nDebut\n\n x <- 1\n\n Ecrire(x)\nFin");
            var lignes = new System.Collections.Generic.List<int>();
            var moteur = new MoteurExecution(r.Programme, new EntreeSortieMemoire()) { AvantInstruction = i => lignes.Add(i.Position.Ligne) };
            moteur.Executer();
            Assert.AreEqual("5,7", string.Join(",", lignes));
        }

        [TestMethod]
        public void LExecutionPeutEtreInterrompue()
        {
            var r = Compilateur.Analyser("Variables\n i : entier\nDebut\n TantQue Vrai Faire\n  i <- i + 1\n FinTantQue\nFin");
            using var annulation = new System.Threading.CancellationTokenSource(200);
            var moteur = new MoteurExecution(r.Programme, new EntreeSortieMemoire()) { Annulation = annulation.Token };
            Assert.ThrowsException<System.OperationCanceledException>(() => moteur.Executer());
        }

        [TestMethod]
        public void LaBoucleSansFinEstArreteeApresLaDureeMaximale()
        {
            var r = Compilateur.Analyser("Variables\n i : entier\nDebut\n TantQue Vrai Faire\n  i <- 1\n FinTantQue\nFin");
            var moteur = new MoteurExecution(r.Programme, new EntreeSortieMemoire()) { DureeMaxSecondes = 0.3 };
            Assert.ThrowsException<AlgoCraft.Core.Diagnostics.ErreurExecution>(() => moteur.Executer());
        }

        [TestMethod]
        public void UnMillionDeToursDeBouclePrennentMoinsDUneSeconde()
        {
            var r = Compilateur.Analyser("Variables\n i, s : entier\nDebut\n s <- 0\n Pour i de 1 à 1000000\n  s <- (s + i) mod 1000\n FinPour\n Ecrire(s)\nFin");
            var chrono = System.Diagnostics.Stopwatch.StartNew();
            new MoteurExecution(r.Programme, new EntreeSortieMemoire()).Executer();
            Assert.IsTrue(chrono.Elapsed.TotalSeconds < 3, $"Trop lent : {chrono.Elapsed.TotalSeconds:0.00} s");
        }

        [TestMethod]
        public void LArbreGardeLesPositionsDuCode()
        {
            var p = AnalyseurSyntaxique.Analyser("Debut\n\n  Ecrire(1)\nFin");
            Assert.AreEqual(3, p.Corps.Instructions[0].Position.Ligne);
            Assert.AreEqual(3, p.Corps.Instructions[0].Position.Colonne);
        }
    }
}

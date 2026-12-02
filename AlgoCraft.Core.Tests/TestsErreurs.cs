using System.Linq;
using AlgoCraft.Core.Diagnostics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AlgoCraft.Core.Tests
{
    /// <summary>Les erreurs indiquent la bonne ligne, la bonne colonne et une explication en français.</summary>
    [TestClass]
    public class TestsErreurs
    {
        private static Diagnostic PremiereErreur(string code)
        {
            var r = Compilateur.Analyser(code);
            Assert.IsFalse(r.Reussi, "Une erreur était attendue.");
            return r.Erreurs.First();
        }

        private static void Verifier(string code, int ligne, int colonne, string extrait)
        {
            var d = PremiereErreur(code);
            Assert.AreEqual(ligne, d.Ligne, $"Ligne de « {d} »");
            Assert.AreEqual(colonne, d.Colonne, $"Colonne de « {d} »");
            StringAssert.Contains(d.ToString(), extrait);
        }

        // ── Nouvelles boucles et fonctions (version 4.1) ──

        [TestMethod]
        public void SortirHorsDUneBoucle() =>
            Verifier("Debut\n  Ecrire(1)\n  Sortir\nFin", 3, 3, "« Sortir » doit se trouver à l'intérieur d'une boucle");

        [TestMethod]
        public void ContinuerHorsDUneBoucle() =>
            Verifier("Variables\n x : entier\nDebut\n Si x = 0 Alors\n  Continuer\n FinSi\nFin", 5, 3, "« Continuer » doit se trouver");

        [TestMethod]
        public void SortirDansUneRoutineMaisHorsBoucle() =>
            Verifier("Procedure P()\n  Sortir\nFinProcedure\nDebut\n  Pour i de 1 à 3\n    P()\n  FinPour\nFin", 2, 3, "à l'intérieur d'une boucle");

        [TestMethod]
        public void PourChaqueSurUnEntier() =>
            Verifier("Variables\n n, x : entier\nDebut\n Pour Chaque x Dans n Faire\n  Ecrire(x)\n FinPour\nFin", 4, 21, "parcourt un tableau ou un texte");

        [TestMethod]
        public void PourChaqueSurUnTableau2D() =>
            Verifier("Variables\n m : tableau[2, 2] de entier\n x : entier\nDebut\n Pour Chaque x Dans m\n  Ecrire(x)\n FinPour\nFin", 5, 21, "une seule dimension");

        [TestMethod]
        public void PourChaqueSurUnParametreTableau() =>
            Verifier("Procedure P(t : tableau de entier)\nVariables\n x : entier\nDebut\n Pour Chaque x Dans t\n  Ecrire(x)\n FinPour\nFinProcedure\nDebut\nFin", 5, 21, "reçu en paramètre");

        [TestMethod]
        public void LongueurDUnParametreTableau() =>
            Verifier("Fonction F(t : tableau de entier) : entier\nDebut\n Retourne Longueur(t)\nFinFonction\nDebut\nFin", 3, 20, "reçu en paramètre");

        [TestMethod]
        public void PourChaqueTypeDeLElementIncompatible() =>
            Verifier("Variables\n t : tableau[3] de chaine\n x : entier\nDebut\n Pour Chaque x Dans t\n  Ecrire(x)\n FinPour\nFin", 5, 14, "Types incompatibles");

        [TestMethod]
        public void RepeterFoisAvecUnReel() =>
            Verifier("Debut\n  Repeter 2.5 Fois\n    Ecrire(1)\n  FinRepeter\nFin", 2, 11, "doit être un entier");

        [TestMethod]
        public void RepeterSansFois() =>
            Verifier("Debut\n  Repeter 3\n    Ecrire(1)\n  FinRepeter\nFin", 2, 12, "« Fois » attendu");

        [TestMethod]
        public void FinRepeterManquant() =>
            Verifier("Debut\n  Repeter 3 Fois\n    Ecrire(1)\nFin", 4, 1, "attend « FinRepeter »");

        [TestMethod]
        public void RemplacerUnTexteVide()
        {
            var e = Assert.ThrowsException<ErreurExecution>(() =>
                Compilateur.ExecuterTexte("Debut\n  Ecrire(Remplacer(\"abc\", \"\", \"x\"))\nFin"));
            StringAssert.Contains(e.Message, "texte à remplacer est vide");
        }

        [TestMethod]
        public void PourChaqueNonDeclareEstUnAvertissement()
        {
            var r = Compilateur.Analyser("Variables\n t : tableau[2] de reel\nDebut\n Pour Chaque v Dans t\n  Ecrire(v)\n FinPour\nFin");
            Assert.IsTrue(r.Reussi, string.Join(" | ", r.Erreurs));
            StringAssert.Contains(string.Join(" | ", r.Avertissements), "« v » n'est pas déclarée : elle est considérée comme un réel");
            Assert.AreEqual(1, r.Avertissements.Count(), "Les compteurs cachés ne doivent pas produire d'avertissement : " + string.Join(" | ", r.Avertissements));
        }

        [TestMethod]
        public void AlorsManquant() =>
            Verifier("Variables\n  x : entier\nDebut\n  Si x > 3\n    Ecrire(x)\n  FinSi\nFin", 4, 11, "« Alors » attendu");

        [TestMethod]
        public void VariableMalOrthographieeAvecSuggestion() =>
            Verifier("Variables\n  compteur : entier\nDebut\n  compteurr <- 5\nFin", 4, 3, "Vouliez-vous dire « compteur » ?");

        [TestMethod]
        public void TypesIncompatibles() =>
            Verifier("Variables\n  x : entier\nDebut\n\n  x <- \"abc\"\nFin", 5, 8, "Types incompatibles");

        [TestMethod]
        public void FinSiManquant() =>
            Verifier("Debut\n  Si 1 = 1 Alors\n    Ecrire(\"a\")\nFin", 4, 1, "attend « FinSi »");

        [TestMethod]
        public void FonctionInconnueAvecSuggestion() =>
            Verifier("Variables\n  x : reel\nDebut\n  x <- Maximun(2, 3)\nFin", 4, 8, "Vouliez-vous dire « Maximum » ?");

        [TestMethod]
        public void InstructionInconnueAvecSuggestion() =>
            Verifier("Variables\n  x : entier\nDebut\n  Ecrir(x)\nFin", 4, 3, "Vouliez-vous dire « Ecrire » ?");

        [TestMethod]
        public void EgalAuLieuDeFleche() =>
            Verifier("Variables\n x : entier\nDebut\n x = 3\nFin", 4, 4, "utilisez la flèche « <- »");

        [TestMethod]
        public void TexteNonFerme() =>
            Verifier("Debut\n  Ecrire(\"Bonjour)\nFin", 2, 10, "guillemet");

        [TestMethod]
        public void NombreDArgumentsIncorrect() =>
            Verifier("Fonction Carre(x : entier) : entier\n  Retourne x * x\nFinFonction\nDebut\n  Ecrire(Carre(1, 2))\nFin", 5, 10, "attend 1 argument");

        [TestMethod]
        public void FonctionSansRetourne() =>
            Verifier("Fonction F() : entier\n  Ecrire(\"x\")\nFinFonction\nDebut\n  Ecrire(F())\nFin", 1, 10, "ne renvoie jamais");

        [TestMethod]
        public void ConditionNonBooleenne() =>
            Verifier("Variables\n  x : entier\nDebut\n  Si x + 1 Alors\n    Ecrire(x)\n  FinSi\nFin", 4, 8, "doit être vraie ou fausse");

        [TestMethod]
        public void MauvaisNombreDIndices() =>
            Verifier("Variables\n  m : tableau[3, 3] de entier\nDebut\n  m[1] <- 2\nFin", 4, 3, "il faut 2 indice(s)");

        [TestMethod]
        public void ProcedureParReferenceAttendUneVariable() =>
            Verifier("Procedure Inc(E/S x : entier)\n  x <- x + 1\nFinProcedure\nDebut\n  Inc(3)\nFin", 5, 7, "il faut lui passer une variable");

        [TestMethod]
        public void PlusieursErreursSontToutesSignalees()
        {
            var r = Compilateur.Analyser("Variables\n  x : entier\nDebut\n  y <- 1\n  z <- 2\n  x <- \"a\"\nFin");
            Assert.AreEqual(3, r.Erreurs.Count(), string.Join(" | ", r.Erreurs));
            CollectionAssertLignes(r, 4, 5, 6);
        }

        private static void CollectionAssertLignes(ResultatAnalyse r, params int[] lignes)
        {
            var obtenues = r.Erreurs.Select(e => e.Ligne).ToArray();
            Assert.AreEqual(string.Join(",", lignes), string.Join(",", obtenues));
        }

        // ── Erreurs d'exécution ──────────────────────────────────────────────

        private static ErreurExecution ErreurExecution(string code, params string[] entrees)
        {
            try { Compilateur.ExecuterTexte(code, entrees); }
            catch (ErreurExecution e) { return e; }
            Assert.Fail("Une erreur d'exécution était attendue.");
            return null;
        }

        [TestMethod]
        public void DivisionParZero()
        {
            var e = ErreurExecution("Variables\n  x, y : entier\nDebut\n  y <- 0\n  x <- 10 div y\nFin");
            Assert.AreEqual(5, e.Position.Ligne);
            StringAssert.Contains(e.Message, "par zéro");
        }

        [TestMethod]
        public void IndiceHorsLimitesAvecLaBonneLigneMalgreLesLignesVides()
        {
            // L'ancien interpréteur décalait les numéros de ligne à cause des lignes vides
            var e = ErreurExecution("Variables\n  t : tableau[3] de entier\n  i : entier\nDebut\n\n\n  Pour i de 0 à 3\n    t[i] <- i\n  FinPour\nFin");
            Assert.AreEqual(8, e.Position.Ligne);
            StringAssert.Contains(e.Message, "les indices vont de 0 à 2");
        }

        [TestMethod]
        public void RecursiviteSansFin()
        {
            var e = ErreurExecution("Fonction F(n : entier) : entier\n  Retourne F(n + 1)\nFinFonction\nDebut\n  Ecrire(F(1))\nFin");
            StringAssert.Contains(e.Message, "récursivité");
        }

        [TestMethod]
        public void DepassementDeCapacite()
        {
            var e = ErreurExecution("Variables\n  x : entier\nDebut\n  x <- 2147483647\n  x <- x + 1\nFin");
            StringAssert.Contains(e.Message, "Dépassement de capacité");
        }

        [TestMethod]
        public void TableauDeTailleNulle()
        {
            var e = ErreurExecution("Variables\n  n : entier\n  t : tableau[n] de entier\nDebut\n  t[0] <- 1\nFin");
            StringAssert.Contains(e.Message, "taille de 0");
        }
    }
}

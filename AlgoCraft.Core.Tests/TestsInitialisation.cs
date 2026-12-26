using AlgoCraft.Core.Diagnostics;
using AlgoCraft.Core.Generation;
using AlgoCraft.Core.Outils;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AlgoCraft.Core.Tests
{
    /// <summary>Initialiser un tableau sans boucle : « t &lt;- {1, 2, 3} », dans la déclaration ou plus loin.</summary>
    [TestClass]
    public class TestsInitialisation
    {
        private static string Erreurs(string code) => string.Join(" | ", Compilateur.Analyser(code).Erreurs);
        private static string Traduire(string code, string langage) => Traducteur.Traduire(code, langage).Code;

        [TestMethod] public void InitialiserTableaux() => Reference.Verifier("33_initialiser_tableaux");

        [TestMethod]
        public void LesValeursPassentDansLaDeclaration()
        {
            const string code = "Variables\n t : tableau[3] de entier <- {1, 2, 3}\nDebut\n Ecrire(t[0])\nFin";
            StringAssert.Contains(Traduire(code, "Python"), "t = [1, 2, 3]");
            StringAssert.Contains(Traduire(code, "JavaScript"), "let t = [1, 2, 3];");
            StringAssert.Contains(Traduire(code, "C"), "int t[3] = {1, 2, 3};");
            StringAssert.Contains(Traduire(code, "C++"), "vector<int> t = {1, 2, 3};");
            StringAssert.Contains(Traduire(code, "Java"), "static int[] t = {1, 2, 3};");
            StringAssert.Contains(Traduire(code, "C#"), "static int[] t = {1, 2, 3};");
        }

        [TestMethod]
        public void UneListePeutRecevoirSesValeurs() =>
            Assert.AreEqual("3 6\n0", Reference.Normaliser(Compilateur.ExecuterTexte(
                "Variables\n l : liste de entier <- {4, 5, 6}\nDebut\n Ecrire(Longueur(l), l[2])\n l <- {}\n Ecrire(Longueur(l))\nFin")));

        [TestMethod]
        public void NombreDeValeursVerifie()
        {
            StringAssert.Contains(Erreurs("Variables\n t : tableau[3] de entier\nDebut\n t <- {1, 2}\nFin"), "« t » a 3 case(s), mais 2 valeur(s) sont données");
            StringAssert.Contains(Erreurs("Variables\n m : tableau[2, 2] de entier <- {{1, 2}, {3}}\nDebut\nFin"), "2 dimensions");
            StringAssert.Contains(Erreurs("Variables\n t : tableau[2] de entier <- {1, \"a\"}\nDebut\nFin"), "Types incompatibles");
            StringAssert.Contains(Erreurs("Variables\n x : entier\nDebut\n x <- {1, 2}\nFin"), "ne peut être donnée qu'à un tableau");
            StringAssert.Contains(Erreurs("Variables\n t : tableau[2] de entier\nDebut\n t <- {t[1], t[0]}\nFin"), "lui-même");
            StringAssert.Contains(Erreurs("Variables\n t : tableau de entier\nDebut\nFin"), "Taille du tableau manquante");
        }

        [TestMethod]
        public void MessagesTraduitsEnAnglais() =>
            Assert.AreEqual("\"t\" has 3 cell(s), but 2 value(s) are given.",
                TraductionMessages.VersAnglais("« t » a 3 case(s), mais 2 valeur(s) sont données."));

        [TestMethod]
        public void LeFormateurGardeLesAccolades() =>
            StringAssert.Contains(Formateur.Formater("Variables\nm:tableau[2,2] de entier<-{{1,2},{3,-4}}\nDebut\nFin"), "<- {{1, 2}, {3, -4}}");
    }
}

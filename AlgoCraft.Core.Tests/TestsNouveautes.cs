using System.Linq;
using AlgoCraft.Core.Lexique;
using AlgoCraft.Core.Outils;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AlgoCraft.Core.Tests
{
    /// <summary>
    /// Version 4.1 : « Pour Chaque », « Répéter n Fois », « Sortir », « Continuer » et les nouvelles fonctions intégrées.
    /// L'exécution et les six traductions sont vérifiées par les algorithmes de référence 21 à 26 ;
    /// ici : mots-clés anglais, mise en forme, synonymes et cas limites.
    /// </summary>
    [TestClass]
    public class TestsNouveautes
    {
        private static string Executer(string code, params string[] entrees) => Reference.Normaliser(Compilateur.ExecuterTexte(code, entrees));

        [TestMethod]
        public void MotsClesAnglais_PourChaqueEtRepeterFois()
        {
            const string code =
@"Variables
    t : array[3] of integer
    x, total : integer
Begin
    t[0] <- 1
    t[1] <- 2
    t[2] <- 3
    total <- 0
    For Each x In t Do
        If x = 2 Then
            Continue
        EndIf
        total <- total + x
    EndFor
    Repeat 2 Times
        total <- total * 10
        Break
    EndRepeat
    Print(total, "" "", IsEven(total), "" "", Reverse(""abc""), "" "", Ord(""A""), "" "", Chr(66))
End";
            Assert.AreEqual("40 Vrai cba 65 B", Executer(code));
        }

        [TestMethod]
        public void TraductionDesMotsCles_DansLesDeuxSens()
        {
            const string fr = "Debut\n    Pour Chaque c Dans \"abc\" Faire\n        Si c = \"b\" Alors\n            Sortir\n        FinSi\n    FinPour\n    Répéter 2 Fois\n        Continuer\n    FinRépéter\nFin";
            string en = TraducteurMotsCles.VersAnglais(fr);
            StringAssert.Contains(en, "For Each c In \"abc\" Do");
            StringAssert.Contains(en, "Break");
            StringAssert.Contains(en, "Repeat 2 Times");
            StringAssert.Contains(en, "Continue");
            StringAssert.Contains(en, "EndRepeat");
            string retour = TraducteurMotsCles.VersFrancais(en);
            StringAssert.Contains(retour, "Pour Chaque c Dans \"abc\" Faire");
            StringAssert.Contains(retour, "Repeter 2 Fois");
            StringAssert.Contains(retour, "FinRepeter");
            StringAssert.Contains(retour, "Sortir");
            Assert.IsTrue(Compilateur.Analyser(retour).Reussi);
        }

        [TestMethod]
        public void NouvellesFonctions_TraduitesEnAnglais()
        {
            string en = TraducteurMotsCles.VersAnglais("Debut\n    Ecrire(Contient(\"abc\", \"b\"), Position(\"abc\", \"c\"), Plafond(1.2), SansEspaces(\" a \"), Remplacer(\"aa\", \"a\", \"b\"))\nFin");
            StringAssert.Contains(en, "Contains(");
            StringAssert.Contains(en, "IndexOf(");
            StringAssert.Contains(en, "Ceil(");
            StringAssert.Contains(en, "Trim(");
            StringAssert.Contains(en, "Replace(");
            Assert.AreEqual("Vrai 2 2 a bb", Executer(en));
        }

        [TestMethod]
        public void Formateur_IndenteLesNouvellesBoucles()
        {
            const string code = "Debut\nRepeter 3 Fois\nPour Chaque c Dans \"ab\"\nSi c = \"a\" Alors\ncontinuer\nFinSi\nFinPour\nFinRepeter\nFin";
            string f = Formateur.Formater(code).Replace("\r\n", "\n");
            StringAssert.Contains(f, "\n    Repeter 3 Fois\n        Pour Chaque c Dans \"ab\"\n            Si c = \"a\" Alors\n                Continuer\n            FinSi\n        FinPour\n    FinRepeter\n");
        }

        [TestMethod]
        public void SortirDeLaBoucle_EstAccepte()
        {
            Assert.AreEqual("3", Executer("Variables\n i : entier\nDebut\n Pour i de 1 à 10\n  Si i = 3 Alors\n   Sortir de la boucle\n  FinSi\n FinPour\n Ecrire(i)\nFin"));
        }

        [TestMethod]
        public void UneVariableNommeeSortirOuFois_ResteUneVariable()
        {
            Assert.AreEqual("2 5", Executer("Variables\n sortir, fois : entier\nDebut\n sortir <- 2\n fois <- 5\n Ecrire(sortir, fois)\nFin"));
        }

        [TestMethod]
        public void RepeterFois_LeNombreDeToursEstCalculeUneSeuleFois()
        {
            // Modifier n pendant la boucle ne change pas le nombre de tours (comme les bornes d'un Pour)
            Assert.AreEqual("3", Executer("Variables\n n, k : entier\nDebut\n n <- 3\n k <- 0\n Repeter n Fois\n  n <- n + 1\n  k <- k + 1\n FinRepeter\n Ecrire(k)\nFin"));
        }

        [TestMethod]
        public void LongueurDUnTableau2D_DonneLaPremiereDimension()
        {
            Assert.AreEqual("3", Executer("Variables\n m : tableau[3, 5] de entier\nDebut\n Ecrire(Longueur(m))\nFin"));
        }

        [TestMethod]
        public void LesNouvellesFonctionsSontDocumentees()
        {
            foreach (var nom in new[] { "Plafond", "EstPair", "EstImpair", "Pi", "Position", "Contient", "Remplacer", "Inverser", "SansEspaces", "CodeCar", "Car" })
            {
                var f = Semantique.FonctionsIntegrees.Trouver(nom);
                Assert.IsNotNull(f, nom);
                Assert.IsFalse(string.IsNullOrWhiteSpace(f.Description), nom);
            }
        }
    }
}

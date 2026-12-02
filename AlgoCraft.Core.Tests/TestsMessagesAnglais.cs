using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using AlgoCraft.Core.Diagnostics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AlgoCraft.Core.Tests
{
    /// <summary>
    /// Interface en anglais : les messages d'erreur, les conseils et les titres des corrections doivent être traduits.
    /// Chaque programme ci-dessous provoque une erreur différente ; le texte anglais ne doit plus contenir de mots français.
    /// </summary>
    [TestClass]
    public class TestsMessagesAnglais
    {
        private static readonly string[] Programmes =
        {
            "Variables\n  x : entier\nDebut\n  Si x > 3\n    Ecrire(x)\n  FinSi\nFin",
            "Variables\n  compteur : entier\nDebut\n  compteurr <- 5\nFin",
            "Variables\n  x : entier\nDebut\n  x <- \"abc\"\nFin",
            "Debut\n  Si 1 = 1 Alors\n    Ecrire(\"a\")\nFin",
            "Variables\n  x : reel\nDebut\n  x <- Maximun(2, 3)\nFin",
            "Variables\n  x : entier\nDebut\n  Ecrir(x)\nFin",
            "Variables\n x : entier\nDebut\n x = 3\nFin",
            "Debut\n  Ecrire(\"Bonjour)\nFin",
            "Fonction Carre(x : entier) : entier\n  Retourne x * x\nFinFonction\nDebut\n  Ecrire(Carre(1, 2))\nFin",
            "Debut\n  Ecrire(1)\n  Sortir\nFin",
            "Variables\n n, x : entier\nDebut\n Pour Chaque x Dans n Faire\n  Ecrire(x)\n FinPour\nFin",
            "Variables\n m : tableau[2, 2] de entier\n x : entier\nDebut\n Pour Chaque x Dans m\n  Ecrire(x)\n FinPour\nFin",
            "Procedure P(t : tableau de entier)\nVariables\n x : entier\nDebut\n Pour Chaque x Dans t\n  Ecrire(x)\n FinPour\nFinProcedure\nDebut\nFin",
            "Debut\n  Repeter 2.5 Fois\n    Ecrire(1)\n  FinRepeter\nFin",
            "Debut\n  Repeter 3\n    Ecrire(1)\n  FinRepeter\nFin",
            "Fonction F(x : entier) : entier\n  Ecrire(x)\nFinFonction\nDebut\nFin",
            "Variables\n t : tableau[3] de entier\nDebut\n t[1, 2] <- 4\nFin",
            "Variables\n x : entier\nDebut\n x <- 1 + Vrai\nFin",
            "Variables\n x : entier\nDebut\n Si x Alors\n  Ecrire(1)\n FinSi\nFin",
            "Debut\n Pour i de 1 à 3\n  Ecrire(i)\nFin",
            "Debut\n FinSi\nFin",
            "Variables\n x : chaine\nDebut\n Ecrire(Racine(x))\nFin",
            "Constantes\n N = 3\nDebut\n N <- 4\nFin",
            "Variables\n x : entier\nDebut\n x <-\nFin",
            "Variables\n x, y : entier\nDebut\n Si x < y < 3 Alors\n  Ecrire(1)\n FinSi\nFin",
            "Variables\n x : entier\nDebut\n Pour x de n à 1\n  Ecrire(x)\n FinPour\nFin",
            "Structure P\n x : entier\nFinStructure\nVariables\n p : P\nDebut\n Ecrire(p.z)\nFin",
            "Debut\n Retourne 3\nFin",
        };

        private static readonly Regex MotsFrancais = new Regex(
            @"\b(attendu|attendue|manquant|manquante|mais|déclarée?|inconnue?|doit|n'est|une|les|des|dans|après|avant|ligne|colonne|boucle|tableau|valeur|entier|réel|chaine|Avertissement|Exemple|Ajoutez|Vouliez)\b",
            RegexOptions.IgnoreCase);

        [TestMethod]
        public void LesMessagesDErreurSontTraduits()
        {
            var restes = new List<string>();
            Diagnostic.Anglais = true;
            try
            {
                foreach (var p in Programmes)
                {
                    var r = Compilateur.Analyser(p);
                    Assert.IsTrue(r.Diagnostics.Count > 0, "Un message était attendu pour : " + p);
                    foreach (var d in r.Diagnostics)
                    {
                        string t = d.ToString();
                        if (MotsFrancais.IsMatch(t)) restes.Add(t + "   ⟵ " + d.MessageFrancais + " " + d.ConseilFrancais);
                        foreach (var c in d.Correctifs)
                            if (MotsFrancais.IsMatch(c.Titre)) restes.Add("Correctif : " + c.Titre);
                    }
                }
            }
            finally { Diagnostic.Anglais = false; }
            Assert.AreEqual(0, restes.Count, "Messages encore en français :\n" + string.Join("\n", restes));
        }

        [TestMethod]
        public void LesErreursDExecutionSontTraduites()
        {
            var codes = new[]
            {
                ("Variables\n x : entier\nDebut\n x <- 0\n Ecrire(5 div x)\nFin", "Integer division by zero."),
                ("Variables\n t : tableau[3] de entier\nDebut\n Ecrire(t[3])\nFin", "Index 3 out of bounds for \"t\": indices go from 0 to 2."),
                ("Debut\n Ecrire(Racine(-4))\nFin", "Square root of a negative number (-4)."),
                ("Debut\n Ecrire(Remplacer(\"a\", \"\", \"b\"))\nFin", "Replace: the text to replace is empty."),
            };
            Diagnostic.Anglais = true;
            try
            {
                foreach (var (code, attendu) in codes)
                {
                    var e = Assert.ThrowsException<ErreurExecution>(() => Compilateur.ExecuterTexte(code));
                    StringAssert.Contains(e.Diagnostic.ToString(), attendu);
                }
            }
            finally { Diagnostic.Anglais = false; }
        }

        [TestMethod]
        public void EnFrancaisRienNeChange()
        {
            var r = Compilateur.Analyser("Variables\n  compteur : entier\nDebut\n  compteurr <- 5\nFin");
            StringAssert.Contains(r.Erreurs.First().ToString(), "Vouliez-vous dire « compteur » ?");
        }
    }
}

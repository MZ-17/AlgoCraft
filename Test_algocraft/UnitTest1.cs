using System;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using AlgoCraft_version_2._0;   // espace de noms de l'Interpreteur de l'application

namespace Test_algocraft
{
    // ===============================
    // Objets de test : console et zone d'erreurs
    // (l'Interpreteur accepte ces objets à la place des RichTextBox de l'interface)
    // ===============================

    public class MockConsole
    {
        private readonly StringBuilder _sb = new StringBuilder();
        public void Write(string text) => _sb.Append(text);
        public void WriteLine(string text) => _sb.AppendLine(text);
        public string Output => _sb.ToString();
    }

    public class MockErrors
    {
        private readonly StringBuilder _sb = new StringBuilder();
        public void Add(string text) => _sb.AppendLine(text);
        public bool HasErrors => _sb.Length > 0;
        public string Output => _sb.ToString();
    }

    /// <summary>Lance l'Interpreteur de l'application sans interface, avec des saisies fournies à l'avance.</summary>
    public class InterpreterWrapper
    {
        private readonly Interpreteur _interp;
        private readonly MockConsole _console = new MockConsole();
        private readonly MockErrors _errors = new MockErrors();
        public int LigneErreur { get; private set; } = -1;

        public InterpreterWrapper(params string[] saisies)
        {
            _interp = new Interpreteur(_console, _errors);
            int k = 0;
            _interp.LecteurEntree = _ => k < saisies.Length ? saisies[k++] : null;
            _interp.LigneEnErreur += (ligne, message) => LigneErreur = ligne;
        }

        public string Run(string code)
        {
            _interp.Executer(code);
            return _console.Output;
        }

        public string Errors => _errors.Output;
        public Interpreteur Interpreteur => _interp;
    }

    // ===============================
    // Tests de l'Interpreteur tel que l'interface l'utilise
    // (les tests détaillés du langage sont dans AlgoCraft.Core.Tests)
    // ===============================

    [TestClass]
    public class InterpreterCriticalTests
    {
        [TestMethod]
        public void Fonction_Scoping_Test()
        {
            // Une fonction voit ses paramètres et les variables globales
            var wrapper = new InterpreterWrapper();
            string code = @"
Variables
    x, y : entier
Fonction f(a : entier) : entier
    Retourne a + x
FinFonction
Debut
    x <- 1
    y <- f(2)
    Ecrire(y)
Fin
";
            string result = wrapper.Run(code);
            Assert.AreEqual("3", result.Trim());
            Assert.AreEqual("", wrapper.Errors.Trim());
        }

        [TestMethod]
        public void Recursivite_Factorielle_Test()
        {
            var wrapper = new InterpreterWrapper();
            string code = @"
Fonction fact(n : entier) : entier
    Si n <= 1 Alors
        Retour <- 1
    Sinon
        Retour <- n * fact(n - 1)
    FinSi
FinFonction

Variables
    y : entier
Debut
    y <- fact(5)
    Ecrire(y)
Fin
";
            Assert.AreEqual("120", wrapper.Run(code).Trim());
        }

        [TestMethod]
        public void Expression_Evaluation_Test()
        {
            var wrapper = new InterpreterWrapper();
            string code = @"
Variables
a,b : entier
Debut
a <- 2
b <- 3
Ecrire(a * b + 4)
Fin
";
            Assert.AreEqual("10", wrapper.Run(code).Trim());
        }

        [TestMethod]
        public void Tableaux_Bornes_Test()
        {
            var wrapper = new InterpreterWrapper();
            string code = @"
Variables
t : tableau[3] de entier
Debut
t[0] <- 5
t[2] <- 9
Ecrire(t[0])
Ecrire(t[2])
t[3] <- 1
Fin
";
            string result = wrapper.Run(code);
            StringAssert.Contains(result, "5");
            StringAssert.Contains(result, "9");
            // t[3] est hors limites : erreur signalée à la bonne ligne de l'éditeur (comptée à partir de 0)
            StringAssert.Contains(wrapper.Errors, "hors limites");
            Assert.AreEqual(8, wrapper.LigneErreur);
        }

        [TestMethod]
        public void Structures_Test()
        {
            var wrapper = new InterpreterWrapper();
            string code = @"
Structure Point
    x : entier
    y : entier
FinStructure

Variables
p : Point
Debut
p.x <- 7
p.y <- 4
Ecrire(p.x)
Ecrire(p.y)
Fin
";
            string result = wrapper.Run(code);
            StringAssert.Contains(result, "7");
            StringAssert.Contains(result, "4");
        }

        [TestMethod]
        public void Fonction_Sans_Retour_Doit_Echouer_Test()
        {
            var wrapper = new InterpreterWrapper();
            string code = @"
Fonction f() : entier
    # pas de Retour
    Ecrire(""rien"")
FinFonction

Variables
x : entier
Debut
x <- f()
Ecrire(x)
Fin
";
            string result = wrapper.Run(code);
            Assert.AreEqual("", result.Trim(), "Rien ne doit s'exécuter si l'algorithme contient une erreur.");
            StringAssert.Contains(wrapper.Errors, "ne renvoie jamais de résultat");
            Assert.AreEqual(1, wrapper.LigneErreur);
        }

        [TestMethod]
        public void Lecture_Au_Clavier_Test()
        {
            var wrapper = new InterpreterWrapper("21");
            string result = wrapper.Run("Variables\n n : entier\nDebut\n Lire(n)\n Ecrire(n * 2)\nFin");
            // La valeur saisie est recopiée dans la console, puis le résultat
            Assert.AreEqual("21\n42", result.Replace("\r\n", "\n").Trim());
        }

        [TestMethod]
        public void Mots_Cles_Anglais_Test()
        {
            var wrapper = new InterpreterWrapper();
            string result = wrapper.Run("Variables\n i : integer\nBegin\n For i from 1 to 3 Do\n  Print(i)\n EndFor\nEnd");
            Assert.AreEqual("1\n2\n3", result.Replace("\r\n", "\n").Trim());
        }
    }
}

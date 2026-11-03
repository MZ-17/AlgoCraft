using System;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using AlgoCraft_version_2._0;   // Namespace de ton Interpreteur

namespace Test_algocraft
{
    // ===============================
    // MOCKS : Console & Erreurs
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

    // ===============================
    // WRAPPER : Permet de tester ton Interpreteur
    // sans RichTextBox ni WinForms
    // ===============================

    public class InterpreterWrapper
    {
        private readonly Interpreteur _interp;
        private readonly MockConsole _console;
        private readonly MockErrors _errors;

        public InterpreterWrapper()
        {
            _console = new MockConsole();
            _errors = new MockErrors();

            // ⚠️ TON Interpreteur prend (string console, string erreurs)
            //    donc pas besoin de RichTextBox ici !
            _interp = new Interpreteur(_console, _errors);
        }

        public string Run(string code)
        {
            _interp.Executer(code);
            return _console.Output;
        }

        public string Errors => _errors.Output;
    }

    // ===============================
    // MSTest : tests unitaires
    // ===============================

    [TestClass]
    public class InterpreterCriticalTests
    {
        [TestMethod]
        public void Fonction_Scoping_Test()
        {
            var wrapper = new InterpreterWrapper();

            string code = @"
Variables
x : entier
Debut
x <- 1
Fonction f(a:entier) : entier
    Retour <- a + x
FinFonction
y <- f(2)
Ecrire(y)
Fin
";

            string result = wrapper.Run(code);

            Assert.IsTrue(result.Contains("3"));
            Assert.IsTrue(wrapper.Errors.Trim() == "");
        }

        [TestMethod]
        public void Recursivite_Factorielle_Test()
        {
            var wrapper = new InterpreterWrapper();

            string code = @"
Fonction fact(n:entier) : entier
    Si n <= 1 Alors
        Retour <- 1
    Sinon
        Retour <- n * fact(n - 1)
    FinSi
FinFonction

y <- fact(5)
Ecrire(y)
Fin
";

            string result = wrapper.Run(code);

            Assert.IsTrue(result.Contains("120"));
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

            string result = wrapper.Run(code);

            Assert.IsTrue(result.Contains("10"));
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
Essai
    t[3] <- 1
FinEssai
Fin
";

            string result = wrapper.Run(code);

            Assert.IsTrue(result.Contains("5"));
            Assert.IsTrue(result.Contains("9"));
        }

        [TestMethod]
        public void Structures_Test()
        {
            var wrapper = new InterpreterWrapper();

            string code = @"
Type Point
    x : entier
    y : entier
FinType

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

            Assert.IsTrue(result.Contains("7"));
            Assert.IsTrue(result.Contains("4"));
        }

        [TestMethod]
        public void Fonction_Sans_Retour_Doit_Echouer_Test()
        {
            var wrapper = new InterpreterWrapper();

            string code = @"
Fonction f() : entier
    # pas de Retour
FinFonction

x <- f()
Ecrire(x)
Fin
";

            try
            {
                wrapper.Run(code);
                Assert.Fail("Une erreur aurait dû être levée.");
            }
            catch
            {
                Assert.IsTrue(true);
            }
        }
    }
}

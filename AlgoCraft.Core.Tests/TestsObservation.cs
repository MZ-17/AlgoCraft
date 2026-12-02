using System;
using System.Collections.Generic;
using System.Linq;
using AlgoCraft.Core.Execution;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AlgoCraft.Core.Tests
{
    /// <summary>Version 5 : pile d'appels, arbre des appels, accès aux tableaux et retour en arrière par rejeu.</summary>
    [TestClass]
    public class TestsObservation
    {
        private static MoteurExecution Moteur(string code, IEntreeSortie es)
        {
            var r = Compilateur.Analyser(code);
            Assert.IsTrue(r.Reussi, string.Join(" | ", r.Erreurs));
            return new MoteurExecution(r.Programme, es);
        }

        private const string Echange =
            "Procedure Echanger(E/S a : entier, E/S b : entier, n : entier)\nVariables\n t : entier\nDebut\n t <- a\n a <- b\n b <- t\n n <- 0\nFin\n" +
            "Variables\n x, y, k : entier\nDebut\n x <- 1\n y <- 2\n k <- 7\n Echanger(x, y, k)\n Ecrire(x, y, k)\nFin";

        [TestMethod]
        public void LaPileMontreLesModesDePassage()
        {
            IReadOnlyList<CadreObserve> vue = null;
            var m = Moteur(Echange, new EntreeSortieMemoire());
            m.AvantInstruction = i => { if (i.Position.Ligne == 8) vue = m.PileAppels(); };   // « n <- 0 »
            m.Executer();
            Assert.IsNotNull(vue);
            Assert.AreEqual(2, vue.Count);
            Assert.IsNull(vue[0].Routine);
            Assert.AreEqual("Echanger", vue[1].Routine);
            Assert.AreEqual(16, vue[1].LigneAppel);
            var a = vue[1].Variables.First(v => v.Nom == "a");
            Assert.AreEqual(ModeVariable.ParReference, a.Mode);
            Assert.AreEqual("x", a.Cible);
            Assert.AreEqual("2", a.Valeur);   // a <- b déjà fait : x vaut 2 à travers l'alias
            var n = vue[1].Variables.First(v => v.Nom == "n");
            Assert.AreEqual(ModeVariable.ParValeur, n.Mode);
            Assert.IsNull(n.Cible);
            Assert.AreEqual(ModeVariable.Locale, vue[1].Variables.First(v => v.Nom == "t").Mode);
            Assert.AreEqual("2", vue[0].Variables.First(v => v.Nom == "x").Valeur);
        }

        [TestMethod]
        public void LArbreDesAppelsMontreLaRecursivite()
        {
            var m = Moteur("Fonction Fact(n : entier) : entier\nDebut\n Si n <= 1 Alors\n  Retourne 1\n FinSi\n Retourne n * Fact(n - 1)\nFinFonction\n" +
                           "Debut\n Ecrire(Fact(3))\nFin", new EntreeSortieMemoire());
            m.ObserverAppels = true;
            m.Executer();
            Assert.AreEqual("Fact(n = 3) → 6\n  Fact(n = 2) → 2\n    Fact(n = 1) → 1", m.ArbreAppels.EnTexte());
            Assert.AreEqual(3, m.ArbreAppels.Enfants[0].Enfants[0].Enfants[0].Profondeur);
        }

        [TestMethod]
        public void LesAccesAuxTableauxSontSignales()
        {
            var acces = new List<string>();
            var m = Moteur("Variables\n t : tableau[3] de entier\n i : entier\nDebut\n t[1] <- 5\n i <- t[1] + 1\nFin", new EntreeSortieMemoire());
            m.SurAccesTableau = a => acces.Add($"{(a.Ecriture ? "E" : "L")} {a.Tableau.Nom}[{a.Rang}]={a.Valeur}");
            m.Executer();
            CollectionAssert.AreEqual(new[] { "E t[1]=5", "L t[1]=5" }, acces);
        }

        [TestMethod]
        public void LeRejeuRetrouveLeMemeEtatUneInstructionPlusTot()
        {
            const string code = "Variables\n a, b : entier\nDebut\n Lire(a)\n b <- a * 2\n a <- Alea(1000)\n Ecrire(a, b)\nFin";
            int graine = 42;
            // Première exécution : on note les saisies et l'état à chaque instruction
            var es1 = new EntreeSortieRejeu(new EntreeSortieMemoire("21"));
            var m1 = Moteur(code, es1);
            m1.Hasard = new Random(graine);
            var etats = new List<string>();
            m1.AvantInstruction = _ => etats.Add(string.Join(";", m1.EtatVariables().Values));
            m1.Executer();
            CollectionAssert.AreEqual(new List<string> { "21" }, es1.Saisies);

            // Rejeu sans saisie réelle (entrée vide) : mêmes états jusqu'à l'instruction 3
            var sortie = new EntreeSortieMemoire();
            var es2 = new EntreeSortieRejeu(sortie, es1.Saisies.ToList());
            var m2 = Moteur(code, es2);
            m2.Hasard = new Random(graine);
            string etat3 = null;
            m2.AvantInstruction = _ => { if (m2.CompteurInstructions == 4) etat3 = string.Join(";", m2.EtatVariables().Values); };
            m2.Executer();
            Assert.AreEqual(etats[3], etat3);
            Assert.AreEqual(4, m2.CompteurInstructions);
        }

        [TestMethod]
        public void LeRejeuEstRefuseSiLAlgorithmeEcritDansUnFichier()
        {
            var r = Compilateur.Analyser("Debut\n AjouterFichier(\"a.txt\", \"x\")\nFin");
            Assert.IsNotNull(Rejeu.Impossible(r.Programme));
            Assert.IsNull(Rejeu.Impossible(Compilateur.Analyser("Debut\n Ecrire(1)\nFin").Programme));
        }
    }
}

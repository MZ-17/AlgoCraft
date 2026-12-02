using System.Linq;
using AlgoCraft.Core.Diagnostics;
using AlgoCraft.Core.Execution;
using AlgoCraft.Core.Generation;
using AlgoCraft.Core.Lexique;
using AlgoCraft.Core.Outils;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AlgoCraft.Core.Tests
{
    /// <summary>
    /// Version 4.12 : fonctions d'AlgoBox (statistiques, probabilités, arithmétique, dessin, pause),
    /// commentaires conservés dans les traductions, corrections automatiques, modèles de projet.
    /// L'exécution et les six traductions des nouvelles fonctions sont vérifiées par l'algorithme de référence 27.
    /// </summary>
    [TestClass]
    public class TestsVersion42
    {
        private static string Executer(string code, params string[] entrees) => Reference.Normaliser(Compilateur.ExecuterTexte(code, entrees));
        private static ResultatAnalyse Analyser(string code) => Compilateur.Analyser(code);

        // ── Commentaires ─────────────────────────────────────────────────

        [TestMethod]
        public void LesCommentairesSontRepris_DansLesSixLangages()
        {
            const string code =
@"// Mon programme
Variables
    s : entier   // la somme
Debut
    // initialisation
    s <- 0
    Pour i allant de 1 à 3 Faire
        // ajoute i
        s <- s + i
    FinPour
    Ecrire(s)
Fin";
            foreach (var langage in new[] { "Python", "C", "C++", "C#", "Java", "JavaScript" })
            {
                var r = Traducteur.Traduire(code, langage);
                Assert.IsTrue(r.Reussi, langage);
                string marque = langage == "Python" ? "#" : "//";
                foreach (var c in new[] { "Mon programme", "la somme", "initialisation", "ajoute i" })
                    StringAssert.Contains(r.Code, $"{marque} {c}", $"{langage} : « {c} » manquant\n{r.Code}");
                // Le commentaire de la boucle reste dans le corps de la boucle (plus indenté que « s = 0 »)
                var lignes = r.Code.Replace("\r\n", "\n").Split('\n');
                int indAjoute = lignes.First(l => l.Contains("ajoute i")).TakeWhile(char.IsWhiteSpace).Count();
                int indInit = lignes.First(l => l.Contains("initialisation")).TakeWhile(char.IsWhiteSpace).Count();
                Assert.IsTrue(indAjoute > indInit, langage);
            }
        }

        [TestMethod]
        public void UnBlocVideAvecCommentaire_ResteValideEnPython()
        {
            var r = Traducteur.Traduire("Variables\n x : entier\nDebut\n x <- 1\n Si x > 0 Alors\n  // rien à faire\n FinSi\nFin", "Python");
            Assert.IsTrue(r.Reussi);
            StringAssert.Contains(r.Code, "# rien à faire");
            StringAssert.Contains(r.Code, "pass");
        }

        [TestMethod]
        public void LesCommentairesConnusSontTraduits_LorsDuChangementDeLangue()
        {
            const string fr = "// Affichage du résultat\nDebut\n    Ecrire(1)   // Fin du programme\n    // un commentaire libre reste tel quel\nFin";
            string en = TraducteurMotsCles.VersAnglais(fr);
            StringAssert.Contains(en, "// Display the result");
            StringAssert.Contains(en, "// End of the program");
            StringAssert.Contains(en, "// un commentaire libre reste tel quel");
            StringAssert.Contains(en, "Print(1)");
            string retour = TraducteurMotsCles.VersFrancais(en);
            StringAssert.Contains(retour, "// Affichage du résultat");
        }

        // ── Fonctions d'AlgoBox ──────────────────────────────────────────

        [TestMethod]
        public void LesNomsAlgoBoxSontAcceptes()
        {
            const string code =
@"Variables
    t : tableau[4] de entier
Debut
    t[0] <- 4
    t[1] <- 1
    t[2] <- 3
    t[3] <- 2
    Ecrire(ALGOBOX_SOMME(t, 0, 3), "" "", ALGOBOX_MEDIANE(t, 0, 3), "" "", ALGOBOX_POS_MAXIMUM(t, 0, 3))
    Ecrire(ALGOBOX_FACTORIELLE(4), "" "", ALGOBOX_COEFF_BINOMIAL(4, 2), "" "", ALGOBOX_ARRONDIR(3.14159, 2))
Fin";
            Assert.AreEqual("10 2.5 0\n24 6 3.14", Executer(code));
        }

        [TestMethod]
        public void Statistiques_ErreursExpliquees()
        {
            var r = Analyser("Variables\n t : tableau[3] de entier\nDebut\n Ecrire(Somme(t, 1))\nFin");
            StringAssert.Contains(r.Erreurs.First().Message, "indices de début et de fin");
            r = Analyser("Variables\n s : chaine\nDebut\n Ecrire(Moyenne(s))\nFin");
            StringAssert.Contains(r.Erreurs.First().Message, "tableau de nombres");
            r = Analyser("Variables\n t : tableau[3] de entier\nDebut\n Ecrire(Somme(t, 0, 1.5))\nFin");
            StringAssert.Contains(r.Erreurs.First().Message, "indice");
            // Indices hors du tableau : erreur à l'exécution, avec les cases valides
            var ex = Assert.ThrowsException<ErreurExecution>(() => Compilateur.ExecuterTexte("Variables\n t : tableau[3] de entier\nDebut\n Ecrire(Somme(t, 0, 5))\nFin"));
            StringAssert.Contains(ex.Diagnostic.Message, "cases 0 à 2");
        }

        [TestMethod]
        public void UnTableauParametre_DemandeLesIndices()
        {
            const string code =
@"Debut
    Ecrire(1)
Fin
Fonction Total(t : tableau de entier, n : entier) : entier
    Retourne Somme(t)
FinFonction";
            var r = Analyser(code);
            StringAssert.Contains(r.Erreurs.First().Message, "ne peut pas connaître la taille");
            Assert.IsTrue(Analyser(code.Replace("Somme(t)", "Somme(t, 0, n - 1)")).Reussi);
        }

        [TestMethod]
        public void ProbabilitesEtArithmetique_ValeursDeReference()
        {
            Assert.AreEqual("6\n36\nFaux\nVrai", Executer("Debut\n Ecrire(Pgcd(-12, 18))\n Ecrire(Ppcm(12, 18))\n Ecrire(EstPremier(1))\n Ecrire(EstPremier(97))\nFin"));
            Assert.AreEqual("0.5\n0.1587\n-1.6449\n0.2461", Executer(
                "Debut\n Ecrire(LoiNormaleCR(0))\n Ecrire(Arrondi(LoiNormale(10, 2, 8), 4))\n Ecrire(Arrondi(InverseLoiNormaleCR(0.05), 4))\n Ecrire(Arrondi(LoiBinomiale(10, 0.5, 5), 4))\nFin"));
            var ex = Assert.ThrowsException<ErreurExecution>(() => Compilateur.ExecuterTexte("Debut\n Ecrire(InverseLoiNormaleCR(1))\nFin"));
            StringAssert.Contains(ex.Diagnostic.Message, "strictement compris entre 0 et 1");
        }

        [TestMethod]
        public void PauseEtDessin_SontDesInstructions()
        {
            var r = Analyser("Variables\n x : reel\nDebut\n x <- Pause()\nFin");
            StringAssert.Contains(r.Erreurs.First().Message, "est une instruction");
            r = Analyser("Debut\n Racine(4)\nFin");
            var d = r.Erreurs.First();
            StringAssert.Contains(d.Message, "calcule une valeur");
            Assert.IsTrue(d.Correctifs.Any(c => c.Titre.Contains("Ecrire")), "correction « Afficher le résultat » proposée");

            var prog = Analyser("Debut\n TracerSegment(0, 0, 1, 2, \"rouge\")\n TracerPoint(3, 4)\n Pause()\n Ecrire(\"fin\")\nFin");
            Assert.IsTrue(prog.Reussi);
            var es = new EntreeSortieMemoire();
            new MoteurExecution(prog.Programme, es).Executer();
            Assert.AreEqual(2, es.Traces.Count);
            Assert.AreEqual(Trace.Forme.Segment, es.Traces[0].Genre);
            Assert.AreEqual("rouge", es.Traces[0].Couleur);
            Assert.AreEqual(4.0, es.Traces[1].Y1);
            Assert.AreEqual("fin\n", es.Sortie.ToString());
        }

        [TestMethod]
        public void LesNouveauxMessagesSontTraduitsEnAnglais()
        {
            try
            {
                Diagnostic.Anglais = true;
                var r = Analyser("Variables\n t : tableau[3] de entier\nDebut\n Ecrire(Somme(t, 1))\n Pause(1)\nFin");
                var m = r.Erreurs.First();
                StringAssert.Contains(m.Message, "expects an array");
                StringAssert.Contains(m.Message, "Sum");
            }
            finally { Diagnostic.Anglais = false; }
        }

        // ── Corrections automatiques ─────────────────────────────────────

        private static string Corriger(string code, Correctif c)
        {
            Assert.IsTrue(c.Calculer(code, out int debut, out int longueur, out string texte));
            return code.Substring(0, debut) + texte + code.Substring(debut + longueur);
        }

        [TestMethod]
        public void Correctifs_ConversionDUnTexte()
        {
            const string code = "Variables\n n : entier\n s : chaine\nDebut\n s <- \"12\"\n n <- s   // conversion\nFin";
            var d = Analyser(code).Erreurs.First();
            var c = d.Correctifs.First(x => x.Titre.Contains("EnEntier"));
            string corrige = Corriger(code, c);
            StringAssert.Contains(corrige, "n <- EnEntier(s)   // conversion");   // le commentaire est conservé
            Assert.IsTrue(Analyser(corrige).Reussi);
        }

        [TestMethod]
        public void Correctifs_FonctionSansRetourne_EtSortirHorsBoucle()
        {
            const string code = "Debut\n Ecrire(F(2))\nFin\nFonction F(x : entier) : entier\n Ecrire(x)\nFinFonction";
            var d = Analyser(code).Erreurs.First();
            string corrige = Corriger(code, d.Correctifs.First());
            Assert.IsTrue(Analyser(corrige).Reussi, corrige);

            const string code2 = "Debut\n Ecrire(1)\n Sortir\nFin";
            var d2 = Analyser(code2).Erreurs.First();
            Assert.IsTrue(Analyser(Corriger(code2, d2.Correctifs.First())).Reussi);
        }

        // ── Modèles de projet ────────────────────────────────────────────

        [TestMethod]
        public void LesModelesDeProjet_SontCorrects_EnFrancaisEtEnAnglais()
        {
            foreach (var m in ModelesProjet.Tous)
                foreach (bool en in new[] { false, true })
                {
                    var p = new ModelesProjet.Parametres { Nom = "Mon projet é", Auteur = "Élève", Description = "Une description\nsur deux lignes", Anglais = en, NbExercices = 2 };
                    var fichiers = m.Fichiers(p);
                    Assert.IsTrue(fichiers.Count >= 1, m.Cle);
                    foreach (var (nom, code) in fichiers)
                    {
                        var r = Analyser(code);
                        Assert.IsTrue(r.Reussi, $"{m.Cle} ({(en ? "en" : "fr")}) {nom} :\n{string.Join("\n", r.Erreurs)}\n{code}");
                        Assert.IsFalse(code.Contains("{{") || code.Contains("||"), $"{m.Cle} : marque de traduction restée");
                        if (en) Assert.IsFalse(code.Contains("Debut") || code.Contains("Ecrire("), $"{m.Cle} : mot-clé français en anglais");
                        Assert.IsTrue(nom.EndsWith(".agc"), nom);
                    }
                }
            Assert.AreEqual(2, ModelesProjet.Trouver("exercices").Fichiers(new ModelesProjet.Parametres { NbExercices = 2 }).Count);
            Assert.AreEqual("MonProjetE", ModelesProjet.Identifiant("mon projet é"));
        }

        [TestMethod]
        public void LeModeleGraphique_Dessine()
        {
            var code = ModelesProjet.Trouver("graphique").Fichiers(new ModelesProjet.Parametres()).First().code;
            var r = Analyser(code);
            var es = new EntreeSortieMemoire();
            new MoteurExecution(r.Programme, es).Executer();
            Assert.AreEqual(64, es.Traces.Count);   // 2 axes + 60 segments + 2 points
        }
    }
}

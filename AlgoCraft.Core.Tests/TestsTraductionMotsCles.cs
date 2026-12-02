using System.Linq;
using AlgoCraft.Core.Lexique;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AlgoCraft.Core.Tests
{
    /// <summary>
    /// Traduction des mots-clés français ↔ anglais (menu Langue) : pour chaque algorithme de référence,
    /// la version anglaise puis la version revenue en français doivent s'analyser sans erreur
    /// et produire exactement la même sortie que l'original.
    /// </summary>
    [TestClass]
    public class TestsTraductionMotsCles
    {
        private static void AllerRetour(string nom, string code, string[] entrees, string attendu)
        {
            string dossier = Reference.DossierTemporaire(nom), chemin = System.IO.Path.Combine(dossier, "algorithme.agc");
            string anglais = TraducteurMotsCles.VersAnglais(code);
            var a = Compilateur.Analyser(anglais, chemin);
            Assert.IsTrue(a.Reussi, $"{nom} (anglais) : {string.Join(" | ", a.Erreurs)}\n---\n{anglais}");
            Assert.AreEqual(attendu, Reference.Normaliser(Compilateur.ExecuterDansDossier(anglais, dossier, entrees)), $"{nom} : sortie anglaise différente\n---\n{anglais}");

            string francais = TraducteurMotsCles.VersFrancais(anglais);
            var f = Compilateur.Analyser(francais, chemin);
            Assert.IsTrue(f.Reussi, $"{nom} (retour en français) : {string.Join(" | ", f.Erreurs)}\n---\n{francais}");
            Assert.AreEqual(attendu, Reference.Normaliser(Compilateur.ExecuterDansDossier(francais, dossier, entrees)), $"{nom} : sortie après aller-retour différente\n---\n{francais}");
        }

        [TestMethod]
        public void AlgorithmesDeReference_AllerRetour()
        {
            foreach (var nom in Reference.Noms())
                AllerRetour(nom, Reference.Code(nom), Reference.Entrees(nom), Reference.Attendu(nom));
        }

        [TestMethod]
        public void FonctionsEtProcedures_SontTraduites()
        {
            const string code =
@"Algorithme Routines
Variables
    a, res : entier
Debut
    a <- 2
    res <- Somme(a, 3)
    Incrementer(a)
    Ecrire(""Somme = "", res, "" ; a = "", a)
Fin

Fonction Somme(x : entier, y : entier) : entier
DebutFonction
    c : entier
    c <- x + y
    Retour <- c
FinFonction

Procedure Incrementer(E/S var1 : entier)
DebutProcedure
    var1 <- var1 + 1
FinProcedure";
            string en = TraducteurMotsCles.VersAnglais(code);
            StringAssert.Contains(en, "Function Somme(x : integer, y : integer) : integer");
            StringAssert.Contains(en, "Return c");
            StringAssert.Contains(en, "EndFunction");
            StringAssert.Contains(en, "Procedure Incrementer(E/S var1 : integer)");
            StringAssert.Contains(en, "EndProcedure");
            StringAssert.Contains(en, "Print(\"Somme = \"");
            Assert.IsFalse(en.Contains("Fonction") || en.Contains("Retour") || en.Contains("Debut"), en);
            AllerRetour("routines", code, new string[0], "Somme = 5 ; a = 3");
        }

        [TestMethod]
        public void MotsContextuels_EtNomsDeLUtilisateur()
        {
            const string code =
@"Algorithme Contexte
Variables
    debut, fin, a, i, s : entier
    t : tableau[5] de entier
Debut
    debut <- 1
    fin <- 4
    a <- 2
    s <- 0
    Pour i allant de debut à fin pas a Faire
        t[i] <- i
        s <- s + t[i]
    FinPour
    Tant que s > 0 et non (s = 100) Faire
        s <- s - 1
    Fin Tant Que
    Si s = 0 Alors
        Ecrire(""fin = "", fin, "" Racine : "", Racine(16), "" Vrai"")
    Sinon Si s = 1 Alors
        Ecrire(""un"")
    FinSi
    Repeter
        a <- a - 1
    Jusqu'à ce que a <= 0
    Ecrire(Maximum(debut, fin))
Fin";
            string en = TraducteurMotsCles.VersAnglais(code);
            StringAssert.Contains(en, "For i from debut to fin step a Do");
            StringAssert.Contains(en, "array[5] of integer");
            StringAssert.Contains(en, "While s > 0 and not (s = 100) Do");
            StringAssert.Contains(en, "EndWhile");
            StringAssert.Contains(en, "ElseIf s = 1 Then");
            StringAssert.Contains(en, "Until a <= 0");
            StringAssert.Contains(en, "\" Racine : \", Sqrt(16), \" Vrai\"");   // texte entre guillemets conservé
            StringAssert.Contains(en, "debut <- 1");                              // variable homonyme d'un mot-clé conservée
            StringAssert.Contains(en, "Max(debut, fin)");
            AllerRetour("contexte", code, new string[0], "fin = 4 Racine : 4 Vrai\n4");
        }
    }
}

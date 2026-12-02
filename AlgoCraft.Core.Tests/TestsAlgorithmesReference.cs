using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AlgoCraft.Core.Tests
{
    /// <summary>
    /// Chaque algorithme de référence est exécuté par l'interpréteur avec ses saisies (.entrees)
    /// et sa sortie est comparée à la sortie attendue (.attendu), vérifiée à la main.
    /// </summary>
    [TestClass]
    public class TestsAlgorithmesReference
    {
        [TestMethod] public void Somme() => Reference.Verifier("01_somme");
        [TestMethod] public void Factorielle() => Reference.Verifier("02_factorielle");
        [TestMethod] public void FactorielleRecursive() => Reference.Verifier("03_factorielle_recursive");
        [TestMethod] public void Pgcd() => Reference.Verifier("04_pgcd");
        [TestMethod] public void TriBulles() => Reference.Verifier("05_tri_bulles");
        [TestMethod] public void TriSelection() => Reference.Verifier("06_tri_selection");
        [TestMethod] public void RechercheLineaire() => Reference.Verifier("07_recherche_lineaire");
        [TestMethod] public void RechercheDichotomique() => Reference.Verifier("08_dichotomie");
        [TestMethod] public void Matrice() => Reference.Verifier("09_matrice");
        [TestMethod] public void Structures() => Reference.Verifier("10_structures");
        [TestMethod] public void Chaines() => Reference.Verifier("11_chaines");
        [TestMethod] public void Fibonacci() => Reference.Verifier("12_fibonacci");
        [TestMethod] public void NombresPremiers() => Reference.Verifier("13_premiers");
        [TestMethod] public void MoyenneEtTableauDeTailleVariable() => Reference.Verifier("14_moyenne");
        [TestMethod] public void GlobalesConstantesEtOperateurs() => Reference.Verifier("15_globales");
        [TestMethod] public void Tableau3D() => Reference.Verifier("16_tableau3d");
        [TestMethod] public void SaisieControleeRepeter() => Reference.Verifier("17_saisie_controlee");
        [TestMethod] public void MotsClesAnglais() => Reference.Verifier("18_mots_cles_anglais");
        [TestMethod] public void CasDifficiles() => Reference.Verifier("19_cas_difficiles");
        [TestMethod] public void ParametresParReference() => Reference.Verifier("20_parametres_reference");
        [TestMethod] public void PourChaque() => Reference.Verifier("21_pour_chaque");
        [TestMethod] public void RepeterFois() => Reference.Verifier("22_repeter_fois");
        [TestMethod] public void SortirEtContinuer() => Reference.Verifier("23_sortir_continuer");
        [TestMethod] public void FonctionsTexte() => Reference.Verifier("24_fonctions_texte");
        [TestMethod] public void FonctionsNombres() => Reference.Verifier("25_fonctions_nombres");
        [TestMethod] public void BouclesAvancees() => Reference.Verifier("26_boucles_avancees");
        [TestMethod] public void FonctionsAlgoBox() => Reference.Verifier("27_fonctions_algobox");

        [TestMethod]
        public void TousLesFichiersOntUneSortieAttendue()
        {
            foreach (var nom in Reference.Noms())
                Assert.IsTrue(System.IO.File.Exists(System.IO.Path.Combine(Reference.Dossier, nom + ".attendu")), $"{nom}.attendu manquant");
        }
    }
}

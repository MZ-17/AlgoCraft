using System;
using System.IO;
using System.Linq;
using AlgoCraft.Core.Outils;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AlgoCraft.Core.Tests
{
    /// <summary>Version 5 : les modèles de projet livrés s'analysent sans erreur et sans avertissement « passé par valeur »
    /// (une procédure qui modifierait une copie par erreur).</summary>
    [TestClass]
    public class TestsExemplesLivres
    {
        [TestMethod]
        public void LesModelesDeProjetSontCorrects()
        {
            foreach (var m in ModelesProjet.Tous)
                foreach (bool en in new[] { false, true })
                    foreach (var (nom, code) in m.Fichiers(new ModelesProjet.Parametres { Nom = "Test", Anglais = en, NbExercices = 3 }))
                    {
                        if (!nom.EndsWith(".agc", StringComparison.OrdinalIgnoreCase)) continue;
                        var r = Compilateur.Analyser(code);
                        Assert.IsTrue(r.Reussi, $"{m.Cle}/{nom} : {string.Join(" | ", r.Erreurs)}");
                        Assert.IsFalse(r.Diagnostics.Any(d => d.MessageFrancais.Contains("passé par valeur")), $"{m.Cle}/{nom} : {string.Join(" | ", r.Diagnostics)}");
                    }
        }

        [TestMethod]
        public void LesExemplesExtraitsSontCorrects()
        {
            string dossier = Environment.GetEnvironmentVariable("ALGOCRAFT_EXEMPLES");
            if (string.IsNullOrEmpty(dossier) || !Directory.Exists(dossier)) return;
            foreach (var f in Directory.GetFiles(dossier, "*.agc"))
            {
                var r = Compilateur.Analyser(File.ReadAllText(f));
                Assert.IsTrue(r.Reussi, $"{Path.GetFileName(f)} : {string.Join(" | ", r.Erreurs)}");
                Assert.IsFalse(r.Diagnostics.Any(d => d.MessageFrancais.Contains("passé par valeur")), $"{Path.GetFileName(f)} : {string.Join(" | ", r.Diagnostics)}");
            }
        }
    }
}

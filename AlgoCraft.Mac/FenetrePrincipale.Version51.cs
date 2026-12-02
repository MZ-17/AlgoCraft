using System;
using System.Diagnostics;
using AlgoCraft.Core;
using Avalonia.Controls;

namespace AlgoCraft.Mac
{
    /// <summary>
    /// Version 5.1 — mêmes fonctions pédagogiques que sous Windows : exécution pas à pas (mémoire, tableaux, appels,
    /// retour en arrière), algorigramme, exercices corrigés, et le manuel d'utilisation dans le menu Aide.
    /// </summary>
    public sealed partial class FenetrePrincipale
    {
        private const string SiteWeb = "https://algocraft-wheat.vercel.app/";
        private FenetreExercicesMac _fenetreExercices;

        /// <summary>Analyse le code ; en cas d'erreur, montre l'onglet Problèmes et renvoie null.</summary>
        private ResultatAnalyse AnalyseValide()
        {
            Analyser();
            if (_analyse != null && _analyse.Reussi && _analyse.Programme != null) return _analyse;
            _ongletsBas.SelectedIndex = 1;
            _etat.Text = T("L'algorithme contient des erreurs : voir Problèmes.", "The algorithm has errors: see Problems.");
            return null;
        }

        /// <summary>F10 : fenêtre d'exécution pas à pas.</summary>
        private void PasAPas()
        {
            if (_execution) return;
            var r = AnalyseValide();
            if (r == null) return;
            new FenetrePasAPasMac(r.Programme, _editeur.Text ?? "", _chemin, _anglais, _p).Show(this);
        }

        /// <summary>⇧⌘L : algorigramme du programme et de chaque routine.</summary>
        private void AfficherAlgorigramme()
        {
            var r = AnalyseValide();
            if (r == null) return;
            new FenetreAlgorigramme(r.Programme, _anglais, _p, ligne => { AllerA(ligne, 1); Activate(); }).Show(this);
        }

        /// <summary>⇧⌘E : exercices corrigés (une seule fenêtre à la fois).</summary>
        private void OuvrirExercices()
        {
            if (_fenetreExercices == null || !_fenetreExercices.IsVisible)
            {
                _fenetreExercices = new FenetreExercicesMac(_anglais, _p,
                    () => (_editeur.Text ?? "", _chemin),
                    (titre, modele) => _ = ChargerAvecConfirmation(modele));
                _fenetreExercices.Closed += (s, e) => _fenetreExercices = null;
                _fenetreExercices.Show(this);
            }
            else _fenetreExercices.Activate();
        }

        /// <summary>Manuel d'utilisation en ligne, dans la langue de l'interface.</summary>
        private void OuvrirManuel() => OuvrirLien(SiteWeb + (_anglais ? "manual" : "manuel"));

        private void OuvrirLien(string url)
        {
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
            catch (Exception ex) { _ = Dialogues.Demander(this, "AlgoCraft", T("Impossible d'ouvrir le lien : ", "Cannot open the link: ") + ex.Message, "OK"); }
        }
    }
}

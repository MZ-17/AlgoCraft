using System;
using AlgoCraft.Core.Execution;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Onglet « Graphique » du panneau du bas (version 4.12) : repère des procédures TracerPoint / TracerSegment,
    /// comme l'onglet « Dessiner dans un repère » d'AlgoBox. Il s'efface à chaque exécution et s'affiche
    /// à la fin de l'exécution quand l'algorithme a dessiné quelque chose.
    /// </summary>
    public partial class MainForm
    {
        private PanneauDessin _dessin;
        private BarreOnglets.Onglet _ongletDessin;

        private void InitialiserDessin()
        {
            _dessin = new PanneauDessin { TexteVide = TexteDessinVide };
            pnlBas.Controls.Add(_dessin);
            pnlBas.Controls.SetChildIndex(_dessin, 0);
            _ongletDessin = ongletsBas.Ajouter(Libelles.Tr("Graphique", "Graph"), Icones.Image_, _dessin);
            _interpreteur.DessinDemande = t =>
            {
                _dessin.Ajouter(t);
                int n = _dessin.Nombre;
                if (n == 1 || n % 50 == 0) SurThreadInterface(() => ongletsBas.DefinirBadge(_ongletDessin, _dessin.Nombre > 0 ? _dessin.Nombre.ToString() : null));
            };
        }

        private static string TexteDessinVide => Libelles.Tr(
            "Le repère est vide.\nTracez avec TracerPoint(x, y) ou TracerSegment(x1, y1, x2, y2) — couleur facultative : TracerPoint(x, y, \"rouge\").",
            "The graph is empty.\nDraw with DrawPoint(x, y) or DrawSegment(x1, y1, x2, y2) — optional colour: DrawPoint(x, y, \"red\").");

        private void ViderDessin()
        {
            if (_dessin == null) return;
            _dessin.Vider();
            ongletsBas.DefinirBadge(_ongletDessin, null);
        }

        /// <summary>Fin d'exécution : l'onglet Graphique s'affiche s'il contient un dessin.</summary>
        private void MontrerDessinSiBesoin()
        {
            if (_dessin == null || _dessin.Nombre == 0) return;
            ongletsBas.DefinirBadge(_ongletDessin, _dessin.Nombre.ToString());
            ongletsBas.Selectionner(_ongletDessin);
        }

        private void AppliquerLangueDessin()
        {
            if (_dessin == null) return;
            _dessin.TexteVide = TexteDessinVide;
            _dessin.Invalidate();
            ongletsBas.DefinirTexte(_ongletDessin, Libelles.Tr("Graphique", "Graph"));
        }
    }
}

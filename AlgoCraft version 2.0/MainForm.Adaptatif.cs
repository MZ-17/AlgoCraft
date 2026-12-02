using System;
using System.Drawing;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Fenêtre principale adaptative (version 4.12).
    ///  • Elle tient toujours dans l'écran : la taille minimale du concepteur (1000 × 640, soit 1500 × 960 avec le zoom
    ///    Windows à 150 %) dépassait l'écran d'un portable 1366 × 768, sans moyen de réduire la fenêtre.
    ///  • Quand elle devient étroite, le panneau de traduction puis le panneau latéral se replient tout seuls ;
    ///    ils se rouvrent quand on l'agrandit (s'ils avaient été repliés automatiquement, pas par l'utilisateur).
    ///  • Les séparateurs restent dans des limites valides, l'éditeur garde toujours une place raisonnable.
    /// </summary>
    public partial class MainForm
    {
        private bool _traductionReplieeAuto, _lateralReplieAuto;
        private int _derniereLargeurAdaptee = -1;

        private int D(int v) => LogicalToDeviceUnits(v);

        /// <summary>Au chargement (avant de donner sa taille à la fenêtre).</summary>
        private void PreparerAdaptatif()
        {
            // Tailles minimales raisonnables, à l'échelle du zoom, et jamais plus grandes que l'écran
            var ecran = Screen.FromControl(this).WorkingArea;
            MinimumSize = new Size(Math.Min(D(760), ecran.Width), Math.Min(D(480), ecran.Height));
            try
            {
                splitPrincipal.Panel1MinSize = D(150);
                splitPrincipal.Panel2MinSize = D(360);
                splitEditeur.Panel1MinSize = D(260);
                splitEditeur.Panel2MinSize = D(200);
                splitVertical.Panel1MinSize = D(120);
                splitVertical.Panel2MinSize = D(70);
            }
            catch (Exception ex) { Journal.Avertir("Tailles minimales des panneaux", ex); }
            SizeChanged += (s, e) => AdapterDisposition();
            DpiChanged += (s, e) => BeginInvoke(new Action(() => { _derniereLargeurAdaptee = -1; AdapterDisposition(); }));
        }

        /// <summary>Replie / rouvre les panneaux selon la largeur, et garde les séparateurs dans des limites valides.</summary>
        private void AdapterDisposition()
        {
            if (WindowState == FormWindowState.Minimized || !IsHandleCreated || EnPresentation) return;
            int largeur = ClientSize.Width, hauteur = ClientSize.Height;
            if (largeur <= 0 || hauteur <= 0) return;

            // Seuils avec une petite marge (hystérésis) pour ne pas clignoter autour de la limite
            int seuilTraduction = D(1080), seuilLateral = D(860), marge = D(40);
            bool premier = _derniereLargeurAdaptee < 0;
            int avant = premier ? int.MaxValue : _derniereLargeurAdaptee;
            _derniereLargeurAdaptee = largeur;

            // Rétrécissement : on replie (une seule fois au passage du seuil : l'utilisateur peut rouvrir)
            if (largeur < seuilTraduction && avant >= seuilTraduction && !splitEditeur.Panel2Collapsed)
            { splitEditeur.Panel2Collapsed = true; _traductionReplieeAuto = true; }
            if (largeur < seuilLateral && avant >= seuilLateral && !splitPrincipal.Panel1Collapsed)
            { splitPrincipal.Panel1Collapsed = true; _lateralReplieAuto = true; }

            // Agrandissement : on rouvre ce qui avait été replié automatiquement
            if (_lateralReplieAuto && largeur >= seuilLateral + marge)
            { _lateralReplieAuto = false; if (splitPrincipal.Panel1Collapsed) splitPrincipal.Panel1Collapsed = false; }
            if (_traductionReplieeAuto && largeur >= seuilTraduction + marge)
            {
                _traductionReplieeAuto = false;
                if (splitEditeur.Panel2Collapsed) AfficherPanneauTraduction(true);
            }

            BornerSeparateurs();
            MettreAJourCochesPanneaux();
        }

        /// <summary>Séparateurs dans des limites valides (sinon WinForms lève une exception et la disposition se fige).</summary>
        private void BornerSeparateurs()
        {
            try
            {
                // Version 5.1 : la barre latérale ne dépasse jamais 28 % de la fenêtre (ni 320 px), même si elle
                // n'est pas le panneau fixe : sur un petit écran, l'éditeur garde la place principale.
                if (!splitPrincipal.Panel1Collapsed)
                {
                    int plafondLateral = Math.Max(splitPrincipal.Panel1MinSize, Math.Min(D(320), (int)(splitPrincipal.Width * 0.28)));
                    if (splitPrincipal.SplitterDistance > plafondLateral) splitPrincipal.SplitterDistance = plafondLateral;
                }
                Borner(splitPrincipal, D(320), 0.30);
                Borner(splitEditeur, -1, 0.60);
                Borner(splitVertical, -1, 0.72);
            }
            catch (Exception ex) { Journal.Avertir("Disposition des panneaux", ex); }
        }

        /// <summary>Distance du séparateur entre les tailles minimales ; <paramref name="maxPanneau1"/> : largeur maximale du panneau 1 (-1 : aucune).</summary>
        private static void Borner(SplitContainer s, int maxPanneau1, double proportionMax)
        {
            if (s.Panel1Collapsed || s.Panel2Collapsed) return;
            int total = s.Orientation == Orientation.Vertical ? s.Width : s.Height;
            int min = s.Panel1MinSize, max = total - s.SplitterWidth - s.Panel2MinSize;
            if (max < min) return;   // trop petit : WinForms gère (pas de valeur valide)
            int d = s.SplitterDistance;
            int plafond = (int)(total * proportionMax);
            if (maxPanneau1 > 0) plafond = Math.Min(plafond, maxPanneau1);
            if (s.FixedPanel == FixedPanel.Panel1 && d > plafond) d = Math.Max(min, plafond);
            d = Math.Max(min, Math.Min(max, d));
            if (d != s.SplitterDistance) s.SplitterDistance = d;
        }

        /// <summary>Le panneau est-il voulu visible (même s'il est replié automatiquement à cause de la largeur) ?</summary>
        private bool LateralVoulu => !splitPrincipal.Panel1Collapsed || _lateralReplieAuto;
        private bool TraductionVoulue => !splitEditeur.Panel2Collapsed || _traductionReplieeAuto;
    }
}

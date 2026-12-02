using System;
using System.Drawing;
using System.Windows.Forms;
using ScintillaNET;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Version 5 — minimap (comme VS Code) : vue d'ensemble du code en tout petit, à droite de l'éditeur.
    /// C'est une seconde vue Scintilla sur le MÊME document (aucune copie du texte) : elle suit la frappe
    /// et la coloration en direct. La zone visible dans l'éditeur est surlignée ; un clic ou un glisser
    /// fait défiler l'éditeur jusqu'à cet endroit. Affichage › Minimap pour la masquer.
    /// </summary>
    public sealed class Minimap : Scintilla, IControleTheme
    {
        private readonly EditeurCode _editeur;
        private bool _glisser;
        // Numéro distinct de ceux de l'éditeur (8 à 12) : les valeurs d'indicateur sont partagées avec lui par le document.
        // L'ancien numéro 9 était celui des avertissements : toute la zone visible apparaissait soulignée dans l'éditeur.
        private const int IndicateurZoneVisible = EditeurCode.IndicateurMinimap;

        public Minimap(EditeurCode editeur)
        {
            _editeur = editeur;
            Dock = DockStyle.Right;
            Width = LogicalToDeviceUnits(110);
            Document = editeur.Document;   // même document : texte et styles partagés
            // Pas de ReadOnly : dans Scintilla, la lecture seule appartient au DOCUMENT et bloquerait aussi l'éditeur.
            // La minimap ne prend simplement jamais le focus (voir OnGotFocus).
            Zoom = -10;                    // le plus petit zoom de Scintilla
            HScrollBar = false;
            VScrollBar = false;
            WrapMode = WrapMode.None;
            Cursor = Cursors.Hand;
            CaretWidth = 0;
            CaretLineVisible = false;
            for (int i = 0; i < 5; i++) { Margins[i].Width = 0; }
            BorderStyle = ScintillaNET.BorderStyle.None;
            TabStop = false;
            UsePopup(false);
            ExtraAscent = 0;
            ExtraDescent = 0;

            // Les parties du document que seule la minimap affiche sont colorées par l'éditeur (lexer conteneur)
            StyleNeeded += (s, e) =>
            {
                try { _editeur.Colorize(GetEndStyled(), e.Position); } catch (Exception) { }
            };
            _editeur.UpdateUI += (s, e) => { if (Visible) Synchroniser(); };
            Indicators[IndicateurZoneVisible].Style = IndicatorStyle.FullBox;
            Indicators[IndicateurZoneVisible].Alpha = 60;
            Indicators[IndicateurZoneVisible].OutlineAlpha = 120;
            Indicators[IndicateurZoneVisible].Under = true;
            // Indicateurs de l'éditeur, visibles ici aussi puisque le document est partagé :
            // erreurs et avertissements en trait fin, recherche / occurrences / champs de modèle masqués.
            Indicators[EditeurCode.IndicateurErreur].Style = IndicatorStyle.Plain;
            Indicators[EditeurCode.IndicateurAvertissement].Style = IndicatorStyle.Plain;
            foreach (int i in new[] { EditeurCode.IndicateurRecherche, EditeurCode.IndicateurOccurrence, EditeurCode.IndicateurChamp })
                Indicators[i].Style = IndicatorStyle.Hidden;
            AppliquerTheme(ThemeManager.Courant);
        }

        private int GetEndStyled() => (int)DirectMessage(2028 /* SCI_GETENDSTYLED */, IntPtr.Zero, IntPtr.Zero);

        /// <summary>Surligne la zone affichée par l'éditeur et garde-la visible dans la minimap.</summary>
        private void Synchroniser()
        {
            int premiere = _editeur.FirstVisibleLine, nb = Math.Max(1, _editeur.LinesOnScreen);
            int derniere = Math.Min(Lines.Count - 1, premiere + nb);
            IndicatorCurrent = IndicateurZoneVisible;
            IndicatorClearRange(0, TextLength);
            if (Lines.Count == 0) return;
            int debut = Lines[Math.Max(0, premiere)].Position, fin = Lines[Math.Max(0, derniere)].EndPosition;
            IndicatorFillRange(debut, Math.Max(0, fin - debut));
            // Défilement proportionnel : la zone surlignée reste dans la minimap
            int visibles = Math.Max(1, LinesOnScreen);
            if (Lines.Count > visibles)
            {
                double ratio = (double)premiere / Math.Max(1, Lines.Count - nb);
                FirstVisibleLine = (int)Math.Round(ratio * (Lines.Count - visibles));
            }
            else FirstVisibleLine = 0;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { _glisser = true; Aller(e.Y); }
            // Pas d'appel à base : la minimap ne prend ni le focus ni la sélection
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_glisser && e.Button == MouseButtons.Left) Aller(e.Y);
        }

        protected override void OnMouseUp(MouseEventArgs e) { _glisser = false; }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); BeginInvoke((Action)(() => _editeur.Focus())); }
        protected override void OnKeyDown(KeyEventArgs e) { e.Handled = true; e.SuppressKeyPress = true; }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            _editeur.LineScroll(-Math.Sign(e.Delta) * 3, 0);
        }

        /// <summary>Centre l'éditeur sur la ligne cliquée.</summary>
        private void Aller(int y)
        {
            int ligne = FirstVisibleLine + Math.Max(0, y) / Math.Max(1, Lines.Count > 0 ? Lines[0].Height : 2);
            ligne = Math.Max(0, Math.Min(Lines.Count - 1, ligne));
            _editeur.FirstVisibleLine = Math.Max(0, ligne - _editeur.LinesOnScreen / 2);
            Synchroniser();
        }

        /// <summary>Mêmes couleurs que l'éditeur (styles copiés), fond légèrement distinct.</summary>
        public void AppliquerTheme(Theme t)
        {
            if (t == null) return;
            Styles[Style.Default].BackColor = t.EditeurFond;
            Styles[Style.Default].ForeColor = t.EditeurTexte;
            StyleClearAll();
            for (int i = 0; i < 40; i++)
            {
                Styles[i].ForeColor = _editeur.Styles[i].ForeColor;
                Styles[i].BackColor = t.EditeurFond;
                Styles[i].Bold = false;
                Styles[i].Italic = false;
            }
            Indicators[IndicateurZoneVisible].ForeColor = t.Accent;
            Indicators[EditeurCode.IndicateurErreur].ForeColor = t.Erreur;
            Indicators[EditeurCode.IndicateurAvertissement].ForeColor = t.Avertissement;
            SetSelectionBackColor(true, t.EditeurFond);
            Synchroniser();
        }
    }
}

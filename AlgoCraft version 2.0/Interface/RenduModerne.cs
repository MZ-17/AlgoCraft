using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Dessin des menus, barres d'outils et barre d'état aux couleurs du thème :
    /// surfaces plates, survol arrondi, séparateurs fins, pas de dégradé « Office 2003 ».
    /// </summary>
    public sealed class RenduModerne : ToolStripProfessionalRenderer
    {
        private readonly Theme _t;

        public RenduModerne(Theme t) : base(new TableCouleurs(t))
        {
            _t = t;
            RoundedEdges = false;
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            Color fond = e.ToolStrip is ToolStripDropDown ? _t.FondBarre : e.ToolStrip.BackColor;
            using (var b = new SolidBrush(fond)) e.Graphics.FillRectangle(b, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using var p = new Pen(_t.Bordure);
            if (e.ToolStrip is ToolStripDropDown)
            {
                var r = e.AffectedBounds; r.Width--; r.Height--;
                e.Graphics.DrawRectangle(p, r);
            }
            else if (e.ToolStrip is StatusStrip)
                e.Graphics.DrawLine(p, 0, 0, e.ToolStrip.Width, 0);
            else if (!(e.ToolStrip is MenuStrip))
                e.Graphics.DrawLine(p, 0, e.ToolStrip.Height - 1, e.ToolStrip.Width, e.ToolStrip.Height - 1);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected && !(e.Item is ToolStripMenuItem mi && mi.DropDown.Visible)) return;
            if (!e.Item.Enabled) return;
            var r = new Rectangle(Point.Empty, e.Item.Size);
            r.Inflate(e.Item.IsOnDropDown ? -4 : -1, e.Item.IsOnDropDown ? -1 : -2);
            RemplirArrondi(e.Graphics, r, _t.FondSurvol, 4);
        }

        protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e)
        {
            var r = new Rectangle(Point.Empty, e.Item.Size);
            r.Inflate(-1, -2);
            if (EstAccent(e.Item))
            {
                Color c = !e.Item.Enabled ? _t.FondSurvol : e.Item.Pressed ? _t.Accent : e.Item.Selected ? _t.AccentSurvol : _t.Accent;
                RemplirArrondi(e.Graphics, r, c, 5);
            }
            else if (e.Item is ToolStripButton tb && tb.Checked)
                RemplirArrondi(e.Graphics, r, _t.FondSelection, 4);
            else if (e.Item.Pressed)
                RemplirArrondi(e.Graphics, r, _t.FondSelection, 4);
            else if (e.Item.Selected && e.Item.Enabled)
                RemplirArrondi(e.Graphics, r, _t.FondSurvol, 4);
        }

        /// <summary>
        /// Version 5 : bouton de débordement (»), bien visible quand des boutons ne tiennent plus dans la barre
        /// (écran étroit ou zoom Windows élevé) — avant, ils semblaient simplement disparaître.
        /// </summary>
        protected override void OnRenderOverflowButtonBackground(ToolStripItemRenderEventArgs e)
        {
            var g = e.Graphics;
            var r = new Rectangle(Point.Empty, e.Item.Size);
            r.Inflate(-2, -3);
            RemplirArrondi(g, r, e.Item.Pressed ? _t.FondSelection : e.Item.Selected ? _t.FondSurvol : Melanger(_t.FondBarre, _t.Accent, _t.EstSombre ? 0.20f : 0.10f), 4);
            int taille = Math.Min(r.Width, r.Height) - 4;
            if (taille > 6)
                Icones.Dessiner(g, "\uEAB6", _t.Accent, new RectangleF(r.X + (r.Width - taille) / 2f, r.Y + (r.Height - taille) / 2f, taille, taille));
        }

        private static Color Melanger(Color a, Color b, float t) =>
            Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));

        protected override void OnRenderDropDownButtonBackground(ToolStripItemRenderEventArgs e) => OnRenderButtonBackground(e);
        protected override void OnRenderSplitButtonBackground(ToolStripItemRenderEventArgs e) => OnRenderButtonBackground(e);

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            using var p = new Pen(_t.Bordure);
            var s = e.Item.Size;
            if (e.Vertical) e.Graphics.DrawLine(p, s.Width / 2, 4, s.Width / 2, s.Height - 4);
            else e.Graphics.DrawLine(p, 8, s.Height / 2, s.Width - 8, s.Height / 2);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            if (EstAccent(e.Item))
                e.TextColor = e.Item.Enabled ? _t.TexteSurAccent : _t.TexteSecondaire;
            else if (e.Item.ForeColor == SystemColors.ControlText || e.Item.ForeColor == Color.Empty)
                e.TextColor = e.Item.Enabled ? _t.Texte : _t.TexteSecondaire;
            else if (!e.Item.Enabled)
                e.TextColor = _t.TexteSecondaire;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = e.Item.Enabled ? _t.TexteSecondaire : _t.Bordure;
            base.OnRenderArrow(e);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            var r = e.ImageRectangle; r.Inflate(2, 2);
            RemplirArrondi(e.Graphics, r, _t.FondSelection, 3);
            using var p = new Pen(_t.Accent, 2f);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            int x = r.X + r.Width / 4, y = r.Y + r.Height / 2;
            e.Graphics.DrawLines(p, new[] { new Point(x, y), new Point(x + r.Width / 5, y + r.Height / 5), new Point(r.Right - r.Width / 4, r.Y + r.Height / 4) });
        }

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
        {
            using var b = new SolidBrush(_t.FondBarre);
            e.Graphics.FillRectangle(b, e.AffectedBounds);
        }

        /// <summary>Bouton principal de la barre d'outils (Tag = "accent") : fond de couleur d'accent.</summary>
        private static bool EstAccent(ToolStripItem item) => item.Tag is string t && t == "accent";

        internal static void RemplirArrondi(Graphics g, Rectangle r, Color c, int rayon)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            var ancien = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var chemin = CheminArrondi(r, rayon))
            using (var b = new SolidBrush(c))
                g.FillPath(b, chemin);
            g.SmoothingMode = ancien;
        }

        internal static GraphicsPath CheminArrondi(Rectangle r, int rayon)
        {
            int d = rayon * 2;
            var p = new GraphicsPath();
            if (d <= 0) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        /// <summary>Couleurs utilisées par le rendu professionnel de base (marges, bordures des menus déroulants).</summary>
        private sealed class TableCouleurs : ProfessionalColorTable
        {
            private readonly Theme _t;
            public TableCouleurs(Theme t) { _t = t; UseSystemColors = false; }

            public override Color MenuBorder => _t.Bordure;
            public override Color MenuItemBorder => Color.Transparent;
            public override Color MenuItemSelected => _t.FondSurvol;
            public override Color MenuStripGradientBegin => _t.FondBarre;
            public override Color MenuStripGradientEnd => _t.FondBarre;
            public override Color ToolStripDropDownBackground => _t.FondBarre;
            public override Color ImageMarginGradientBegin => _t.FondBarre;
            public override Color ImageMarginGradientMiddle => _t.FondBarre;
            public override Color ImageMarginGradientEnd => _t.FondBarre;
            public override Color SeparatorDark => _t.Bordure;
            public override Color SeparatorLight => _t.Bordure;
            public override Color ToolStripBorder => _t.Bordure;
            public override Color ToolStripGradientBegin => _t.FondBarre;
            public override Color ToolStripGradientMiddle => _t.FondBarre;
            public override Color ToolStripGradientEnd => _t.FondBarre;
            public override Color StatusStripGradientBegin => _t.FondBarre;
            public override Color StatusStripGradientEnd => _t.FondBarre;
            public override Color ButtonSelectedBorder => Color.Transparent;
            public override Color ButtonSelectedHighlight => _t.FondSurvol;
            public override Color ButtonPressedHighlight => _t.FondSelection;
            public override Color ButtonCheckedHighlight => _t.FondSelection;
            public override Color MenuItemPressedGradientBegin => _t.FondSurvol;
            public override Color MenuItemPressedGradientEnd => _t.FondSurvol;
            public override Color MenuItemSelectedGradientBegin => _t.FondSurvol;
            public override Color MenuItemSelectedGradientEnd => _t.FondSurvol;
            public override Color CheckBackground => _t.FondSelection;
            public override Color CheckSelectedBackground => _t.FondSelection;
            public override Color CheckPressedBackground => _t.FondSelection;
            public override Color GripDark => _t.Bordure;
            public override Color GripLight => _t.FondBarre;
        }
    }
}

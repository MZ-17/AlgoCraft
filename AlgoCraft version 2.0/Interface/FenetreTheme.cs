using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Version 5.1 — choix du thème : une carte par thème, avec un aperçu (barre, panneau, code coloré).
    /// Un clic applique le thème tout de suite (aperçu en direct) ; « Annuler » ou Échap rétablit l'ancien.
    /// Ouverte par le bouton Thème de la barre d'outils, Affichage › Thème › Choisir le thème… et les Paramètres.
    /// </summary>
    public sealed class FenetreTheme : Form
    {
        private readonly Theme _initial = ThemeManager.Courant;
        private readonly FlowLayoutPanel _cartes = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(18, 6, 18, 6) };

        public FenetreTheme()
        {
            Text = Libelles.Tr("Choisir le thème", "Choose the theme");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 9.5f);
            ClientSize = new Size(640, 450);
            KeyPreview = true;
            Adaptatif.Activer(this);

            var titre = new Label
            {
                Text = Libelles.Tr("Choisissez l'apparence d'AlgoCraft. Le thème s'applique tout de suite ; « Annuler » rétablit le précédent.",
                                   "Choose AlgoCraft's look. The theme applies immediately; “Cancel” restores the previous one."),
                Dock = DockStyle.Top, Height = 52, Padding = new Padding(22, 16, 22, 0), Tag = "secondaire"
            };
            var bas = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 56, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(16, 10, 16, 10) };
            var ok = new BoutonModerne { Text = Libelles.Tr("Valider", "OK"), Accent = true, Size = new Size(110, 34) };
            var annuler = new BoutonModerne { Text = Libelles.Tr("Annuler", "Cancel"), Size = new Size(110, 34) };
            ok.Click += (s, e) => { DialogResult = DialogResult.OK; Close(); };
            annuler.Click += (s, e) => Close();
            bas.Controls.Add(ok);
            bas.Controls.Add(annuler);
            AcceptButton = ok;

            foreach (var t in Theme.Tous) _cartes.Controls.Add(new CarteTheme(t, () => Choisir(t)));
            Controls.Add(_cartes);
            Controls.Add(bas);
            Controls.Add(titre);
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            FormClosed += (s, e) => { if (DialogResult != DialogResult.OK && ThemeManager.Courant != _initial) ThemeManager.AppliquerTheme(_initial); };
            ThemeManager.Appliquer(this);
        }

        private void Choisir(Theme t)
        {
            ThemeManager.AppliquerTheme(t);
            ThemeManager.Appliquer(this);
            foreach (Control c in _cartes.Controls) c.Invalidate();
        }

        /// <summary>Carte d'aperçu d'un thème.</summary>
        private sealed class CarteTheme : Control
        {
            private readonly Theme _t;
            private bool _survol;

            public CarteTheme(Theme t, Action choisir)
            {
                _t = t;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
                Size = new Size(184, 160);
                Margin = new Padding(6);
                Cursor = Cursors.Hand;
                TabStop = true;
                Click += (s, e) => choisir();
                KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) choisir(); };
            }

            protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _survol = true; Invalidate(); }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _survol = false; Invalidate(); }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                var courant = ThemeManager.Courant;
                bool choisi = courant == _t;
                g.Clear(courant.Fond);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int r = LogicalToDeviceUnits(8);
                var zone = new Rectangle(1, 1, Width - 3, Height - 3);
                var apercu = new Rectangle(zone.X + 6, zone.Y + 6, zone.Width - 12, zone.Height - LogicalToDeviceUnits(40));
                using (var chemin = RenduModerne.CheminArrondi(apercu, r))
                {
                    g.SetClip(chemin);
                    using (var b = new SolidBrush(_t.EditeurFond)) g.FillRectangle(b, apercu);
                    int hb = LogicalToDeviceUnits(14), lp = apercu.Width / 4;
                    using (var b = new SolidBrush(_t.FondBarre)) g.FillRectangle(b, apercu.X, apercu.Y, apercu.Width, hb);
                    using (var b = new SolidBrush(_t.FondPanneau)) g.FillRectangle(b, apercu.X, apercu.Y + hb, lp, apercu.Height - hb);
                    using (var b = new SolidBrush(_t.Accent)) g.FillRectangle(b, apercu.X + 6, apercu.Y + 4, LogicalToDeviceUnits(22), hb - 8);
                    // Lignes de code colorées
                    var couleurs = new[] { _t.SyntaxeStructure, _t.SyntaxeControle, _t.SyntaxeFonction, _t.SyntaxeChaine, _t.SyntaxeCommentaire, _t.SyntaxeType };
                    int y = apercu.Y + hb + LogicalToDeviceUnits(8), x0 = apercu.X + lp + LogicalToDeviceUnits(10);
                    for (int i = 0; i < couleurs.Length && y < apercu.Bottom - 6; i++)
                    {
                        int retrait = i is 2 or 3 ? LogicalToDeviceUnits(12) : 0;
                        int l = (int)((apercu.Right - x0 - retrait - 8) * (0.45 + 0.09 * ((i * 7) % 5)));
                        using (var b = new SolidBrush(couleurs[i])) g.FillRectangle(b, x0 + retrait, y, Math.Max(10, l), LogicalToDeviceUnits(4));
                        y += LogicalToDeviceUnits(10);
                    }
                    g.ResetClip();
                }
                using (var p = new Pen(choisi ? courant.Accent : _survol ? courant.TexteSecondaire : courant.Bordure, choisi ? 2.5f : 1f))
                using (var chemin = RenduModerne.CheminArrondi(apercu, r)) g.DrawPath(p, chemin);
                string nom = NomAffiche(_t);
                var zt = new Rectangle(zone.X + 6, apercu.Bottom + 4, zone.Width - 12, zone.Bottom - apercu.Bottom - 6);
                if (choisi)
                {
                    int ti = LogicalToDeviceUnits(16);
                    g.DrawImage(Icones.Image(Icones.Reussi, courant.Accent, ti), zt.X, zt.Y + (zt.Height - ti) / 2, ti, ti);
                    zt = new Rectangle(zt.X + ti + 6, zt.Y, zt.Width - ti - 6, zt.Height);
                }
                TextRenderer.DrawText(g, nom, Font, zt, courant.Texte, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }

        /// <summary>Nom du thème dans la langue de l'interface.</summary>
        public static string NomAffiche(Theme t)
        {
            if (!Libelles.Anglais) return t.Nom;
            if (t == Theme.AlgoCraftClair) return "AlgoCraft light";
            if (t == Theme.AlgoCraftSombre) return "AlgoCraft dark";
            if (t == Theme.Clair) return "Light";
            if (t == Theme.Sombre) return "Dark";
            if (t == Theme.NuitBleue) return "Blue night";
            return t.Nom;
        }
    }
}

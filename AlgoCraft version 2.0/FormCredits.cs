using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Windows.Forms;
using static AlgoCraft_version_2._0.FenetreOutils;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Fenêtre « À propos » (version 3).
    /// L'ancienne fenêtre avait des couleurs fixes (fond sombre, titres dorés) qui ignoraient le thème.
    /// Elle est redessinée aux couleurs du thème : bandeau avec logo et version, présentation du logiciel,
    /// enseignant et équipes sous forme de cartes, liens vers le site (« En savoir plus »), le manuel et
    /// le téléchargement. Toutes les informations d'origine (enseignant, promotions, noms, texte de
    /// présentation) sont conservées à l'identique.
    /// </summary>
    public sealed class FormCredits : Form
    {
        private const string Description =
            "Ce logiciel a été conçu et développé pendant 3 ans par les étudiants " +
            "de TIPAM, TIPDA et CDWFS dans le cadre du cours de Programmation Multicouches " +
            "sous .NET, dispensé par leur enseignant.";

        private const string DescriptionEn =
            "This software was designed and developed over 3 years by the students " +
            "of TIPAM, TIPDA and CDWFS as part of the Multi-tier Programming with .NET course, " +
            "taught by their teacher.";

        private static readonly string Enseignant = "M. NDJE MAN";

        private static readonly (string titre, string[] noms)[] Equipes =
        {
            ("TIPAM 2 · PROMOTION 2024 – 2026 & CDWFS . PROMOTION 2026 – 2027", new[]
            {
                "BANGFOFACK BRYAND RAYOL|TIPAM · ING1 (Efrei Paris)",
                "EKO YANNICK LOUIS PHILIPPE",
                "NGAMKAM KAMGANG LINDSAY",
                "TAYOUO TALA YAN COLING",
                "ZUTEU HENRY WILLIAM",
            }),
            ("TIPDA-2   ·   PROMOTION 2025 – 2027", new[]
            {
                "ESSOME NGWETHE ESPOIR",
                "MEKUEKO WILFRIED",
                "MOUOFO KAMLA GEORGES MIGUEL",
                "NGOUNGA MOUNPOU FARIDA",
                "OBIOYO BOULOU ROSALIE",
            }),
        };

        public static string VersionAffichee
        {
            get
            {
                var v = Assembly.GetEntryAssembly()?.GetName().Version;
                return v == null || v.Major == 0 && v.Minor == 0 ? "2.19" : $"{v.Major}.{v.Minor}{(v.Build > 0 ? "." + v.Build : "")}";
            }
        }

        private readonly ToolTip _bulles = new ToolTip();

        public FormCredits()
        {
            Text = L("À propos d'AlgoCraft", "About AlgoCraft");
            Font = new Font("Segoe UI", 9.5f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(640, 690);
            Adaptatif.Activer(this);
            KeyPreview = true;
            try { IconManager.SetFormIcon(this); } catch { }

            var bandeau = new Bandeau { Dock = DockStyle.Top, Height = 150 };

            var contenu = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(28, 18, 28, 10) };
            var pile = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Location = new Point(28, 16) };
            int largeur = ClientSize.Width - 56 - SystemInformation.VerticalScrollBarWidth;

            pile.Controls.Add(new Label { Text = Libelles.Tr(Description, DescriptionEn), AutoSize = true, MaximumSize = new Size(largeur, 0), Font = new Font("Segoe UI", 10f), Margin = new Padding(0, 0, 0, 10) });

            pile.Controls.Add(Titre(L("ENSEIGNANT RESPONSABLE", "SUPERVISING TEACHER")));
            pile.Controls.Add(new CarteNom(Enseignant, true) { Width = largeur, Margin = new Padding(0, 4, 0, 14) });

            foreach (var (titre, noms) in Equipes)
            {
                pile.Controls.Add(Titre(titre));
                // Cartes de largeur fixe sur deux colonnes. (Avant : TableLayoutPanel en AutoSize avec des cartes
                // Dock = Fill, dont la largeur retombait à zéro : les noms n'apparaissaient pas.)
                var grille = new FlowLayoutPanel { Width = largeur, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, MaximumSize = new Size(largeur, 0), WrapContents = true, Margin = new Padding(0, 4, 0, 14), Padding = Padding.Empty };
                int lc = (largeur - 10) / 2;
                for (int i = 0; i < noms.Length; i++)
                    grille.Controls.Add(new CarteNom(noms[i], false) { Width = lc, Margin = new Padding(0, 0, i % 2 == 0 ? 10 : 0, 8) });
                pile.Controls.Add(grille);
            }

            pile.Controls.Add(new Label
            {
                Text = $"Version {VersionAffichee}  ·  .NET 8  ·  © {DateTime.Now.Year} AlgoCraft",
                Width = largeur, AutoSize = false, Height = 24, TextAlign = ContentAlignment.MiddleCenter, Tag = "secondaire", Font = new Font("Segoe UI", 8.5f)
            });
            contenu.Controls.Add(pile);

            var pied = new BarreOutils(DockStyle.Bottom) { Height = 54 };
            pied.Gauche.Padding = new Padding(16, 11, 0, 0);
            pied.Droite.Padding = new Padding(0, 11, 16, 0);
            var enSavoirPlus = Bouton(L("En savoir plus", "Learn more"), Icones.Globe, (s, e) => Liens.OuvrirSite(this), _bulles, Liens.SiteWeb, accent: true);
            enSavoirPlus.Name = "btnEnSavoirPlus";
            pied.Gauche.Controls.Add(enSavoirPlus);
            pied.Gauche.Controls.Add(Bouton(L("Manuel", "Manual"), Icones.Manuel, (s, e) => Liens.OuvrirManuel(this), _bulles, L("Manuel d'utilisation complet (F1)", "Complete user manual (F1)")));
            pied.Gauche.Controls.Add(Bouton(L("Télécharger", "Download"), Icones.Bas, (s, e) => Liens.OuvrirSite(this, "#telecharger"), _bulles, L("Dernière version sur le site", "Latest version on the website")));
            var fermer = Bouton(L("Fermer", "Close"), null, (s, e) => Close());
            fermer.Width = 96;
            pied.Droite.Controls.Add(fermer);

            Controls.Add(contenu);
            Controls.Add(pied);
            Controls.Add(bandeau);
            CancelButton = fermer;

            SuivreTheme(this, () => bandeau.Invalidate());
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape) { Close(); return true; }
            if (keyData == Keys.F1) { Liens.OuvrirManuel(this); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private static Label Titre(string texte) => new Label
        {
            Text = texte, AutoSize = true, UseMnemonic = false, Font = new Font("Segoe UI Semibold", 8.5f), Tag = "secondaire", Margin = new Padding(0, 4, 0, 2)
        };

        /// <summary>Bandeau supérieur : dégradé d'accent, logo, nom, slogan et version.</summary>
        private sealed class Bandeau : Control
        {
            public Bandeau()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
                Tag = "theme:ignorer";
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var t = ThemeManager.Courant;
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                var fonce = Color.FromArgb(Math.Max(0, t.Accent.R - 60), Math.Max(0, t.Accent.G - 60), Math.Max(0, t.Accent.B - 40));
                using (var b = new LinearGradientBrush(ClientRectangle, t.Accent, fonce, 25f)) g.FillRectangle(b, ClientRectangle);
                // motifs discrets
                using (var p = new Pen(Color.FromArgb(28, 255, 255, 255), 1.4f))
                    for (int i = 0; i < 6; i++) g.DrawEllipse(p, Width - 170 + i * 14, -60 + i * 10, 220 - i * 20, 220 - i * 20);

                // logo : carré arrondi blanc avec « A » et chevrons de code
                var r = new Rectangle(30, 34, 82, 82);
                using (var chemin = Arrondi(r, 18))
                {
                    using (var ombre = new SolidBrush(Color.FromArgb(50, 0, 0, 0))) { g.TranslateTransform(0, 3); g.FillPath(ombre, chemin); g.ResetTransform(); }
                    using var b = new SolidBrush(Color.White);
                    g.FillPath(b, chemin);
                }
                using (var f = new Font("Segoe UI", 34f, FontStyle.Bold, GraphicsUnit.Pixel))
                    TextRenderer.DrawText(g, "</>", f, r, t.Accent, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

                using (var f = new Font("Segoe UI", 26f, FontStyle.Bold))
                    TextRenderer.DrawText(g, "AlgoCraft", f, new Point(128, 36), Color.White);
                using (var f = new Font("Segoe UI", 10.5f))
                    TextRenderer.DrawText(g, L("Éditeur pédagogique de pseudocode algorithmique", "Educational pseudo-code editor"), f, new Point(132, 84), Color.FromArgb(235, 255, 255, 255));
                // pastille de version
                string v = "v" + VersionAffichee;
                using (var f = new Font("Segoe UI Semibold", 8.5f))
                {
                    var tv = TextRenderer.MeasureText(v, f);
                    var rv = new Rectangle(134, 110, tv.Width + 14, 22);
                    using (var chemin = Arrondi(rv, 11)) using (var b = new SolidBrush(Color.FromArgb(55, 255, 255, 255))) g.FillPath(b, chemin);
                    TextRenderer.DrawText(g, v, f, rv, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
            }
        }

        /// <summary>Carte d'une personne : initiales dans une pastille et nom.</summary>
        private sealed class CarteNom : Control
        {
            private readonly bool _principal;
            private readonly string _detail;
            /// <param name="nom">Nom, éventuellement suivi de « |filière » (affichée en petit sous le nom).</param>
            public CarteNom(string nom, bool principal)
            {
                var parties = nom.Split('|');
                Text = parties[0]; _detail = parties.Length > 1 ? parties[1] : null;
                _principal = principal; Height = principal ? 52 : _detail != null ? 52 : 44; Tag = "theme:ignorer";
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var t = ThemeManager.Courant;
                var g = e.Graphics;
                g.Clear(t.Fond);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var r = new Rectangle(0, 0, Width - 1, Height - 1);
                using (var chemin = Arrondi(r, 8))
                {
                    using (var b = new SolidBrush(t.FondPanneau)) g.FillPath(b, chemin);
                    using (var p = new Pen(_principal ? t.Accent : t.Bordure, _principal ? 1.5f : 1f)) g.DrawPath(p, chemin);
                }
                int d = Height - 16;
                var rc = new Rectangle(10, 8, d, d);
                Color c = Couleur(Text, t);
                using (var b = new SolidBrush(c)) g.FillEllipse(b, rc);
                using (var f = new Font("Segoe UI Semibold", _principal ? 11f : 9f))
                    TextRenderer.DrawText(g, Initiales(Text), f, rc, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                var zone = new Rectangle(rc.Right + 10, 0, Width - rc.Right - 14, Height);
                if (_detail != null)
                {
                    int m = Height / 2;
                    using (var f = new Font("Segoe UI Semibold", 9f))
                        TextRenderer.DrawText(g, Text, f, new Rectangle(zone.X, 0, zone.Width, m + 2), t.Texte, TextFormatFlags.Bottom | TextFormatFlags.EndEllipsis);
                    using (var f = new Font("Segoe UI", 8f))
                        TextRenderer.DrawText(g, _detail, f, new Rectangle(zone.X, m + 1, zone.Width, Height - m - 1), t.TexteSecondaire, TextFormatFlags.Top | TextFormatFlags.EndEllipsis);
                    return;
                }
                using (var f = new Font("Segoe UI Semibold", _principal ? 10.5f : 9f))
                    TextRenderer.DrawText(g, Text, f, zone, t.Texte, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }

            private static string Initiales(string nom)
            {
                var mots = nom.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                return mots.Length == 0 ? "?" : mots.Length == 1 ? mots[0].Substring(0, Math.Min(2, mots[0].Length)) : $"{mots[0][0]}{mots[mots.Length - 1][0]}";
            }

            private static Color Couleur(string nom, Theme t)
            {
                var palette = new[] { t.Accent, t.SyntaxeControle, t.SyntaxeFonction, t.SyntaxeStructure, t.Succes, t.SyntaxeType, t.Info };
                int h = 0;
                foreach (char ch in nom) h = (h * 31 + ch) & 0x7fffffff;
                return palette[h % palette.Length];
            }
        }

        private static GraphicsPath Arrondi(Rectangle r, int rayon)
        {
            var p = new GraphicsPath();
            int d = rayon * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Page d'accueil affichée à la place de l'éditeur au démarrage (Fichier › Page d'accueil) :
    /// démarrer (nouveau fichier, projet, ouvrir), fichiers récents, exemples, mémo et manuel.
    /// Elle ne fait rien elle-même : chaque clic est transmis à la fenêtre principale par <see cref="Demande"/>.
    /// </summary>
    public sealed class PageAccueil : UserControl, IControleTheme
    {
        /// <summary>Action demandée : « nouveau », « projet », « ouvrir », « memo », « manuel », « fermer »,
        /// « recent:chemin » ou « exemple:titre ».</summary>
        public event EventHandler<string> Demande;
        /// <summary>La case « Afficher au démarrage » a changé.</summary>
        public event EventHandler<bool> AfficherAuDemarrageChange;

        private Theme _theme = Theme.Clair;
        private readonly Panel _contenu = new Panel();
        private readonly CheckBox _auDemarrage = new CheckBox { AutoSize = true };
        private readonly BoutonIcone _fermer = new BoutonIcone { Glyphe = Icones.Fermer };
        private readonly ToolTip _bulles = new ToolTip();
        private List<string> _recents = new List<string>();
        private List<string> _exemples = new List<string>();

        private static string L(string fr, string en) => Libelles.Anglais ? en : fr;

        public PageAccueil()
        {
            DoubleBuffered = true;
            AutoScroll = true;
            _contenu.BackColor = Color.Transparent;
            Controls.Add(_contenu);
            Controls.Add(_fermer);
            _fermer.Click += (s, e) => Demande?.Invoke(this, "fermer");
            _auDemarrage.CheckedChanged += (s, e) => AfficherAuDemarrageChange?.Invoke(this, _auDemarrage.Checked);
            Resize += (s, e) => Disposer();
        }

        /// <summary>Remplit la page (à rappeler quand la liste des récents ou la langue change).</summary>
        public void Remplir(IEnumerable<string> recents, IEnumerable<string> exemples, bool auDemarrage)
        {
            _recents = (recents ?? Enumerable.Empty<string>()).Where(File.Exists).Take(8).ToList();
            _exemples = (exemples ?? Enumerable.Empty<string>()).Take(6).ToList();
            _auDemarrage.Checked = auDemarrage;
            Construire();
        }

        private int U(int valeur) => LogicalToDeviceUnits(valeur);

        private void Construire()
        {
            SuspendLayout();
            _contenu.Controls.Clear();
            _bulles.RemoveAll();
            _bulles.SetToolTip(_fermer, L("Fermer la page d'accueil", "Close the start page"));

            int y = 0;
            var titre = new Label { Text = "AlgoCraft", AutoSize = true, Font = new Font("Segoe UI Semibold", 26f), Location = new Point(0, y), Tag = "titre" };
            _contenu.Controls.Add(titre);
            y += titre.PreferredHeight;
            var sousTitre = new Label
            {
                AutoSize = true, Location = new Point(U(2), y), Tag = "secondaire", Font = new Font("Segoe UI", 10.5f),
                Text = L($"Éditeur pédagogique de pseudo-code  ·  version {MiseAJour.Afficher(MiseAJour.VersionActuelle)}",
                         $"Educational pseudo-code editor  ·  version {MiseAJour.Afficher(MiseAJour.VersionActuelle)}")
            };
            _contenu.Controls.Add(sousTitre);
            y += sousTitre.PreferredHeight + U(36);

            // Colonne gauche : démarrer, apprendre
            int largeurColonne = U(330);
            int yg = y;
            yg = Section(L("DÉMARRER", "START"), 0, yg);
            yg = Action(Icones.Insertion, L("Nouveau fichier", "New file"), "Ctrl+N", "nouveau", 0, yg, largeurColonne);
            yg = Action(Icones.Dossier, L("Nouveau projet…", "New project…"), "Ctrl+Maj+N", "projet", 0, yg, largeurColonne);
            yg = Action(Icones.Ouvrir, L("Ouvrir un fichier…", "Open a file…"), "Ctrl+O", "ouvrir", 0, yg, largeurColonne);
            yg += U(24);
            yg = Section(L("APPRENDRE", "LEARN"), 0, yg);
            yg = Action(Icones.Code, L("Mémo du langage", "Language cheat sheet"), L("exécutable", "runnable"), "memo", 0, yg, largeurColonne);
            yg = Action(Icones.Manuel, L("Manuel d'utilisation", "User manual"), "F1", "manuel", 0, yg, largeurColonne);
            foreach (var ex in _exemples)
                yg = Action(Icones.Exemple, ex, "", "exemple:" + ex, 0, yg, largeurColonne, secondaire: true);

            // Colonne droite : récents
            int xd = largeurColonne + U(56);
            int largeurDroite = U(380);
            int yd = y;
            yd = Section(L("RÉCENTS", "RECENT"), xd, yd);
            if (_recents.Count == 0)
            {
                var vide = new Label
                {
                    AutoSize = false, Location = new Point(xd, yd), Size = new Size(largeurDroite, U(48)), Tag = "secondaire",
                    Text = L("Aucun fichier récent. Les fichiers que vous ouvrez ou enregistrez apparaîtront ici.",
                             "No recent files yet. Files you open or save will appear here.")
                };
                _contenu.Controls.Add(vide);
                yd += vide.Height;
            }
            foreach (var chemin in _recents)
            {
                var r = new ElementRecent(chemin) { Location = new Point(xd, yd), Size = new Size(largeurDroite, U(46)) };
                string c = chemin;
                r.Click += (s, e) => Demande?.Invoke(this, "recent:" + c);
                _bulles.SetToolTip(r, chemin);
                _contenu.Controls.Add(r);
                yd += r.Height + U(2);
            }

            int bas = Math.Max(yg, yd) + U(32);
            _auDemarrage.Text = L("Afficher cette page au démarrage", "Show this page at startup");
            _auDemarrage.Location = new Point(0, bas);
            _auDemarrage.Tag = "secondaire";
            _contenu.Controls.Add(_auDemarrage);
            _contenu.Size = new Size(xd + largeurDroite, bas + _auDemarrage.PreferredSize.Height + U(8));
            AppliquerTheme(_theme);
            ResumeLayout();
            Disposer();
        }

        private int Section(string texte, int x, int y)
        {
            var l = new Label { Text = texte, AutoSize = true, Location = new Point(x + U(2), y), Font = new Font("Segoe UI Semibold", 8.5f), Tag = "section" };
            _contenu.Controls.Add(l);
            return y + l.PreferredHeight + U(8);
        }

        private int Action(string glyphe, string texte, string raccourci, string action, int x, int y, int largeur, bool secondaire = false)
        {
            var b = new BoutonModerne
            {
                Glyphe = glyphe, Text = texte, AlignerAGauche = true, FondVisible = false, Rayon = 6,
                Location = new Point(x, y), Size = new Size(largeur, U(34)), Padding = new Padding(U(8), 0, U(8), 0),
                Font = new Font("Segoe UI", secondaire ? 9.5f : 10.5f), Tag = secondaire ? "secondaire" : null
            };
            b.Click += (s, e) => Demande?.Invoke(this, action);
            if (!string.IsNullOrEmpty(raccourci)) _bulles.SetToolTip(b, raccourci);
            _contenu.Controls.Add(b);
            if (!string.IsNullOrEmpty(raccourci))
            {
                var r = new Label { Text = raccourci, AutoSize = true, Tag = "secondaire", Font = new Font("Segoe UI", 8.5f), BackColor = Color.Transparent };
                r.Location = new Point(x + largeur - r.PreferredWidth - U(10), y + (U(34) - r.PreferredHeight) / 2);
                r.Click += (s, e) => Demande?.Invoke(this, action);
                _contenu.Controls.Add(r);
                r.BringToFront();
            }
            return y + U(36);
        }

        /// <summary>Contenu placé un peu à gauche du centre (et plus haut) : plus naturel qu'un centrage parfait.</summary>
        private void Disposer()
        {
            int marge = U(32);
            int x = Math.Max(marge, (ClientSize.Width - _contenu.Width) * 2 / 5);
            int y = Math.Max(marge, (ClientSize.Height - _contenu.Height) / 3);
            AutoScrollMinSize = new Size(_contenu.Width + 2 * marge, _contenu.Height + 2 * marge);
            _contenu.Location = new Point(x + AutoScrollPosition.X, y + AutoScrollPosition.Y);
            _fermer.Location = new Point(ClientSize.Width - _fermer.Width - U(12), U(10));
            _fermer.BringToFront();
        }

        public void AppliquerTheme(Theme t)
        {
            _theme = t ?? Theme.Clair;
            BackColor = t.EditeurFond;
            ForeColor = t.Texte;
            _fermer.AppliquerTheme(t);
            foreach (Control c in _contenu.Controls)
            {
                if (c is IControleTheme ct) ct.AppliquerTheme(t);
                c.BackColor = t.EditeurFond;
                switch (c.Tag as string)
                {
                    case "titre": c.ForeColor = t.Texte; break;
                    case "section": c.ForeColor = t.Accent; break;
                    case "secondaire": c.ForeColor = t.TexteSecondaire; break;
                    default: if (!(c is BoutonModerne)) c.ForeColor = t.Texte; break;
                }
            }
            Invalidate(true);
        }

        /// <summary>Fichier récent : nom en gras, dossier en dessous, fond au survol.</summary>
        private sealed class ElementRecent : Control
        {
            private readonly string _chemin;
            private bool _survol;

            public ElementRecent(string chemin)
            {
                _chemin = chemin;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
                Cursor = Cursors.Hand;
                TabStop = true;
            }

            protected override void OnMouseEnter(EventArgs e) { _survol = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { _survol = false; Invalidate(); base.OnMouseLeave(e); }
            protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Enter) OnClick(EventArgs.Empty); base.OnKeyDown(e); }
            protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
            protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

            protected override void OnPaint(PaintEventArgs e)
            {
                var t = ThemeManager.Courant;
                var g = e.Graphics;
                g.Clear(t.EditeurFond);
                var r = new Rectangle(0, 0, Width - 1, Height - 1);
                if (_survol || Focused) RenduModerne.RemplirArrondi(g, r, t.FondSurvol, 6);
                int u = LogicalToDeviceUnits(1);
                g.DrawImage(Icones.Image(Icones.Fichier, t.Accent, 16 * u), 10 * u, (Height - 16 * u) / 2);
                using var nom = new Font("Segoe UI Semibold", 10f);
                using var dossier = new Font("Segoe UI", 8.5f);
                int x = 36 * u;
                TextRenderer.DrawText(g, Path.GetFileName(_chemin), nom, new Rectangle(x, 4 * u, Width - x - 8 * u, Height / 2), t.Texte,
                    TextFormatFlags.EndEllipsis | TextFormatFlags.Bottom | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, Path.GetDirectoryName(_chemin), dossier, new Rectangle(x, Height / 2, Width - x - 8 * u, Height / 2 - 2 * u), t.TexteSecondaire,
                    TextFormatFlags.PathEllipsis | TextFormatFlags.Top | TextFormatFlags.NoPrefix);
            }
        }
    }
}

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Version 5 — widget Rechercher / Remplacer comme celui de VS Code (Ctrl+F, Ctrl+H) :
    /// il flotte en haut à droite de l'éditeur, par-dessus le code, sans le décaler.
    ///
    ///   [›] [ Rechercher…        Aa ab .* ] 3 sur 12  ↑ ↓ ×
    ///       [ Remplacer par…               ] ⇄ ⇉
    ///
    /// • Aa = respecter la casse (Alt+C), ab = mot entier (Alt+W), .* = expression régulière (Alt+R) ;
    /// • Entrée / F3 = suivante, Maj+Entrée / Maj+F3 = précédente, Échap = fermer ;
    /// • la recherche se fait pendant la frappe et sélectionne l'occurrence suivant le curseur ;
    /// • « › » ouvre la ligne Remplacer (Ctrl+H) ; Ctrl+Alt+Entrée = tout remplacer.
    /// Toutes les occurrences sont surlignées dans l'éditeur.
    /// </summary>
    public class BarreRecherche : UserControl, IControleTheme
    {
        /// <summary>Petit bouton à bascule dessiné comme ceux de VS Code (bordure colorée quand il est actif).</summary>
        private sealed class Bascule : Control
        {
            public string Glyphe;
            public bool Actif;
            public bool EstBascule = true;
            private bool _survol;
            public Theme Theme = Theme.Clair;
            public event EventHandler Change;

            public Bascule()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
                Cursor = Cursors.Hand;
                Size = new Size(22, 22);
            }

            protected override void OnMouseEnter(EventArgs e) { _survol = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { _survol = false; Invalidate(); base.OnMouseLeave(e); }
            protected override void OnClick(EventArgs e)
            {
                if (EstBascule) Actif = !Actif;
                Invalidate();
                Change?.Invoke(this, EventArgs.Empty);
                base.OnClick(e);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var r = new Rectangle(0, 0, Width - 1, Height - 1);
                if (Actif || _survol)
                {
                    using var fond = new SolidBrush(Actif ? Color.FromArgb(60, Theme.Accent) : Theme.FondSurvol);
                    using var chemin = Arrondi(r, 3);
                    g.FillPath(fond, chemin);
                    if (Actif) { using var bord = new Pen(Theme.Accent); g.DrawPath(bord, chemin); }
                }
                Color c = Enabled ? Theme.Texte : Theme.TexteSecondaire;
                int t = Math.Min(Width, Height) - 6;
                Icones.Dessiner(g, Glyphe, c, new RectangleF((Width - t) / 2f, (Height - t) / 2f, t, t));
            }

            private static GraphicsPath Arrondi(Rectangle r, int rayon)
            {
                var p = new GraphicsPath();
                int d = rayon * 2;
                p.AddArc(r.X, r.Y, d, d, 180, 90);
                p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
                p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
                p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
                p.CloseFigure();
                return p;
            }
        }

        private readonly TextBox _recherche = new TextBox();
        private readonly TextBox _remplacement = new TextBox();
        private readonly Panel _cadreRecherche = new Panel(), _cadreRemplacement = new Panel();
        private readonly Bascule _deplier = new Bascule { Glyphe = Icones.ChevronDroite, EstBascule = false };
        private readonly Bascule _casse = new Bascule { Glyphe = Icones.Casse };
        private readonly Bascule _motEntier = new Bascule { Glyphe = Icones.MotEntier };
        private readonly Bascule _regex = new Bascule { Glyphe = Icones.ExpressionReguliere };
        private readonly Bascule _precedent = new Bascule { Glyphe = Icones.FlecheHaut, EstBascule = false };
        private readonly Bascule _suivant = new Bascule { Glyphe = Icones.FlecheBas, EstBascule = false };
        private readonly Bascule _fermer = new Bascule { Glyphe = Icones.Croix, EstBascule = false };
        private readonly Bascule _remplacer = new Bascule { Glyphe = Icones.Remplacer, EstBascule = false };
        private readonly Bascule _remplacerTout = new Bascule { Glyphe = Icones.RemplacerTout, EstBascule = false };
        private readonly Label _compteur = new Label();
        private readonly ToolTip _bulles = new ToolTip();
        private EditeurCode _editeur;
        private Theme _theme = Theme.Clair;
        private bool _modeRemplacer;
        private string _texteAucun = "Aucun résultat", _texteSur = "{0} sur {1}";

        public BarreRecherche()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Dock = DockStyle.None;
            Anchor = AnchorStyles.Top | AnchorStyles.Right;
            Padding = new Padding(0);

            foreach (var (tb, cadre) in new[] { (_recherche, _cadreRecherche), (_remplacement, _cadreRemplacement) })
            {
                tb.BorderStyle = BorderStyle.None;
                tb.Font = new Font("Segoe UI", 9.5f);
                cadre.Controls.Add(tb);
                cadre.Paint += (s, e) => DessinerCadre(e.Graphics, (Panel)s, ((Panel)s).ContainsFocus);
                tb.GotFocus += (s, e) => cadre.Invalidate();
                tb.LostFocus += (s, e) => cadre.Invalidate();
                Controls.Add(cadre);
            }
            _recherche.PlaceholderText = "Rechercher";
            _remplacement.PlaceholderText = "Remplacer";
            _cadreRecherche.Controls.AddRange(new Control[] { _casse, _motEntier, _regex });

            _compteur.AutoSize = false;
            _compteur.TextAlign = ContentAlignment.MiddleLeft;
            _compteur.Font = new Font("Segoe UI", 8.75f);
            Controls.AddRange(new Control[] { _deplier, _compteur, _precedent, _suivant, _fermer, _remplacer, _remplacerTout });

            foreach (var b in new[] { _casse, _motEntier, _regex }) b.Change += (s, e) => { if (_editeur != null) _editeur.RechercheRegex = _regex.Actif; MettreAJour(true); };
            _deplier.Change += (s, e) => { _modeRemplacer = !_modeRemplacer; Disposer(); if (_modeRemplacer) _remplacement.Focus(); };
            _recherche.TextChanged += (s, e) => MettreAJour(true);
            _recherche.KeyDown += SurTouche;
            _remplacement.KeyDown += SurTouche;
            _precedent.Change += (s, e) => Chercher(true);
            _suivant.Change += (s, e) => Chercher(false);
            _fermer.Change += (s, e) => Fermer();
            _remplacer.Change += (s, e) => RemplacerUn();
            _remplacerTout.Change += (s, e) => RemplacerTousLesResultats();

            Visible = false;
            DefinirInfoBulles();
            AppliquerTheme(ThemeManager.Courant);
        }

        public EditeurCode Editeur { get => _editeur; set => _editeur = value; }

        // ── Disposition (en pixels logiques convertis selon le DPI) ─────────────

        private int D(int v) => LogicalToDeviceUnits(v);

        private void Disposer()
        {
            int h = D(26), marge = D(4), largeurCadre = D(250), x0 = D(22);
            _deplier.Bounds = new Rectangle(D(2), marge, D(18), _modeRemplacer ? 2 * h + marge : h);
            _deplier.Glyphe = _modeRemplacer ? Icones.ChevronBas : Icones.ChevronDroite;

            _cadreRecherche.Bounds = new Rectangle(x0, marge, largeurCadre, h);
            int bx = largeurCadre - 3 * D(22) - D(3);
            foreach (var b in new[] { _casse, _motEntier, _regex }) { b.Bounds = new Rectangle(bx, D(2), D(22), h - D(4)); bx += D(22); }
            _recherche.Bounds = new Rectangle(D(6), (h - _recherche.PreferredHeight) / 2, largeurCadre - 3 * D(22) - D(12), _recherche.PreferredHeight);

            int x = x0 + largeurCadre + D(6);
            _compteur.Bounds = new Rectangle(x, marge, D(78), h); x += D(80);
            _precedent.Bounds = new Rectangle(x, marge + D(2), D(22), h - D(4)); x += D(24);
            _suivant.Bounds = new Rectangle(x, marge + D(2), D(22), h - D(4)); x += D(24);
            _fermer.Bounds = new Rectangle(x, marge + D(2), D(22), h - D(4)); x += D(24);

            _cadreRemplacement.Visible = _remplacer.Visible = _remplacerTout.Visible = _modeRemplacer;
            _cadreRemplacement.Bounds = new Rectangle(x0, marge + h + marge, largeurCadre, h);
            _remplacement.Bounds = new Rectangle(D(6), (h - _remplacement.PreferredHeight) / 2, largeurCadre - D(12), _remplacement.PreferredHeight);
            int rx = x0 + largeurCadre + D(6);
            _remplacer.Bounds = new Rectangle(rx, marge + h + marge + D(2), D(22), h - D(4));
            _remplacerTout.Bounds = new Rectangle(rx + D(24), marge + h + marge + D(2), D(22), h - D(4));

            Size = new Size(x + D(4), (_modeRemplacer ? 2 * h + 3 * marge : h + 2 * marge) + D(2));
            Placer();
            Invalidate();
        }

        /// <summary>En haut à droite de l'éditeur, à gauche de sa barre de défilement (comme VS Code).</summary>
        private void Placer()
        {
            if (Parent == null) return;
            int haut = _editeur != null && _editeur.Parent == Parent ? _editeur.Top : 0;
            int droite = _editeur != null && _editeur.Parent == Parent ? _editeur.Right : Parent.ClientSize.Width;
            int barre = SystemInformation.VerticalScrollBarWidth + D(14);
            Location = new Point(Math.Max(0, droite - Width - barre), haut);
            BringToFront();
        }

        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);
            if (Parent != null) Parent.Resize += (s, a) => { if (Visible) Placer(); };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            // Ombre légère et bordure, comme le widget de VS Code
            using var ombre = new Pen(Color.FromArgb(_theme.Fond.GetBrightness() < 0.5f ? 140 : 50, 0, 0, 0));
            e.Graphics.DrawLine(ombre, 0, Height - 1, Width, Height - 1);
            using var bord = new Pen(_theme.Bordure);
            e.Graphics.DrawRectangle(bord, 0, -1, Width - 1, Height - 1);
            using var accent = new SolidBrush(_theme.Accent);
            e.Graphics.FillRectangle(accent, 0, 0, D(2), Height);   // repère coloré à gauche
        }

        private void DessinerCadre(Graphics g, Panel cadre, bool focus)
        {
            using var bord = new Pen(focus ? _theme.Accent : _theme.Bordure);
            g.DrawRectangle(bord, 0, 0, cadre.Width - 1, cadre.Height - 1);
        }

        // ── Ouverture / fermeture ─────────────────────────────────────────────

        /// <summary>Affiche le widget (avec ou sans la ligne Remplacer) et y place le texte sélectionné.</summary>
        public void Ouvrir(bool remplacer)
        {
            _modeRemplacer = remplacer;
            Visible = true;
            Disposer();
            string sel = _editeur?.SelectedText ?? "";
            if (sel.Length > 0 && sel.Length < 100 && !sel.Contains("\n")) _recherche.Text = sel;
            if (remplacer && _recherche.Text.Length > 0) _remplacement.Focus(); else _recherche.Focus();
            _recherche.SelectAll();
            MettreAJour(false);
        }

        public void Fermer()
        {
            Visible = false;
            _editeur?.EffacerRecherche();
            _editeur?.Focus();
        }

        // ── Clavier ──────────────────────────────────────────────────────────

        private void SurTouche(object sender, KeyEventArgs e)
        {
            bool traite = true;
            switch (e.KeyData)
            {
                case Keys.Enter when sender == _remplacement: RemplacerUn(); break;
                case Keys.Control | Keys.Alt | Keys.Enter: RemplacerTousLesResultats(); break;
                case Keys.Enter: case Keys.F3: Chercher(false); break;
                case Keys.Shift | Keys.Enter: case Keys.Shift | Keys.F3: Chercher(true); break;
                case Keys.Escape: Fermer(); break;
                case Keys.Alt | Keys.C: _casse.Actif = !_casse.Actif; _casse.Invalidate(); MettreAJour(true); break;
                case Keys.Alt | Keys.W: _motEntier.Actif = !_motEntier.Actif; _motEntier.Invalidate(); MettreAJour(true); break;
                case Keys.Alt | Keys.R:
                    _regex.Actif = !_regex.Actif; _regex.Invalidate();
                    if (_editeur != null) _editeur.RechercheRegex = _regex.Actif;
                    MettreAJour(true); break;
                case Keys.Control | Keys.H: _modeRemplacer = !_modeRemplacer; Disposer(); break;
                case Keys.Control | Keys.F: _recherche.Focus(); _recherche.SelectAll(); break;
                default: traite = false; break;
            }
            if (traite) { e.Handled = true; e.SuppressKeyPress = true; }
        }

        // ── Recherche ────────────────────────────────────────────────────────

        private void Chercher(bool versLeHaut)
        {
            if (_editeur == null) return;
            if (!_editeur.Rechercher(_recherche.Text, _casse.Actif, _motEntier.Actif, versLeHaut) && _recherche.Text.Length > 0)
                System.Media.SystemSounds.Beep.Play();
            AfficherCompteur(_editeur.SurlignerRecherche(_recherche.Text, _casse.Actif, _motEntier.Actif));
        }

        private void RemplacerUn()
        {
            if (_editeur == null) return;
            _editeur.RemplacerSelection(_recherche.Text, _remplacement.Text, _casse.Actif, _motEntier.Actif);
            MettreAJour(false);
        }

        private void RemplacerTousLesResultats()
        {
            if (_editeur == null) return;
            int n = _editeur.RemplacerTout(_recherche.Text, _remplacement.Text, _casse.Actif, _motEntier.Actif);
            MettreAJour(false);
            _compteur.Text = Libelles.Tr(n + " remplacé" + (n > 1 ? "s" : ""), n + " replaced");
        }

        /// <param name="avancer">Pendant la frappe : sélectionner l'occurrence qui suit le curseur (comme VS Code).</param>
        private void MettreAJour(bool avancer)
        {
            if (_editeur == null || !Visible) return;
            int n;
            try
            {
                n = _editeur.SurlignerRecherche(_recherche.Text, _casse.Actif, _motEntier.Actif);
                if (avancer && n > 0)
                {
                    // Repartir du début de la sélection pour que « ab » puis « abc » reste sur la même occurrence
                    int debut = Math.Min(_editeur.SelectionStart, _editeur.SelectionEnd);
                    _editeur.SetEmptySelection(debut);
                    _editeur.Rechercher(_recherche.Text, _casse.Actif, _motEntier.Actif, false);
                    n = _editeur.SurlignerRecherche(_recherche.Text, _casse.Actif, _motEntier.Actif);
                }
            }
            catch (Exception) { n = 0; }   // expression régulière incomplète pendant la frappe : « Aucun résultat »
            AfficherCompteur(n);
            _recherche.Focus();
        }

        private void AfficherCompteur(int n)
        {
            if (_recherche.Text.Length == 0) { _compteur.Text = ""; return; }
            if (n == 0) { _compteur.Text = _texteAucun; _compteur.ForeColor = _theme.Erreur; return; }
            int rang = _editeur?.RangOccurrence(_recherche.Text, _casse.Actif, _motEntier.Actif) ?? 0;
            _compteur.Text = rang > 0 ? string.Format(_texteSur, rang, n) : string.Format(_texteSur, "?", n);
            _compteur.ForeColor = _theme.TexteSecondaire;
            _cadreRecherche.Invalidate();
        }

        // ── Langue et thème ──────────────────────────────────────────────────

        /// <summary>Textes du widget dans la langue de l'interface.</summary>
        public void DefinirTextes(string rechercher, string remplacerPar, string remplacer, string remplacerTout)
        {
            _recherche.PlaceholderText = rechercher;
            _remplacement.PlaceholderText = remplacerPar;
            _bulles.SetToolTip(_remplacer, remplacer + " (Entrée)");
            _bulles.SetToolTip(_remplacerTout, remplacerTout + " (Ctrl+Alt+Entrée)");
            _texteAucun = Libelles.Tr("Aucun résultat", "No results");
            _texteSur = Libelles.Tr("{0} sur {1}", "{0} of {1}");
            DefinirInfoBulles();
        }

        private void DefinirInfoBulles()
        {
            _bulles.SetToolTip(_casse, Libelles.Tr("Respecter la casse (Alt+C)", "Match case (Alt+C)"));
            _bulles.SetToolTip(_motEntier, Libelles.Tr("Mot entier (Alt+W)", "Match whole word (Alt+W)"));
            _bulles.SetToolTip(_regex, Libelles.Tr("Expression régulière (Alt+R)", "Use regular expression (Alt+R)"));
            _bulles.SetToolTip(_precedent, Libelles.Tr("Occurrence précédente (Maj+Entrée)", "Previous match (Shift+Enter)"));
            _bulles.SetToolTip(_suivant, Libelles.Tr("Occurrence suivante (Entrée)", "Next match (Enter)"));
            _bulles.SetToolTip(_fermer, Libelles.Tr("Fermer (Échap)", "Close (Escape)"));
            _bulles.SetToolTip(_deplier, Libelles.Tr("Afficher / masquer Remplacer (Ctrl+H)", "Toggle Replace (Ctrl+H)"));
        }

        public void AppliquerTheme(Theme t)
        {
            _theme = t;
            BackColor = t.FondBarre;
            foreach (var c in new[] { _cadreRecherche, _cadreRemplacement }) c.BackColor = t.FondSaisie;
            foreach (var tb in new[] { _recherche, _remplacement }) { tb.BackColor = t.FondSaisie; tb.ForeColor = t.Texte; }
            foreach (var b in new[] { _deplier, _casse, _motEntier, _regex, _precedent, _suivant, _fermer, _remplacer, _remplacerTout })
            {
                b.Theme = t;
                b.BackColor = b.Parent == _cadreRecherche ? t.FondSaisie : t.FondBarre;
                b.Invalidate();
            }
            _compteur.BackColor = t.FondBarre;
            _compteur.ForeColor = t.TexteSecondaire;
            Invalidate(true);
        }
    }
}

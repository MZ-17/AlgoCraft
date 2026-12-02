using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Bouton plat aux coins arrondis : survol et appui discrets, icône facultative, variante « accent ».
    /// Utilisé pour la palette d'insertion, les en-têtes de panneaux et les sélecteurs.
    /// Version 3.1 : pastille de couleur facultative (catégorie), bordure d'accent au survol,
    /// légère ombre portée, texte aligné à gauche possible.
    /// </summary>
    [DefaultEvent("Click")]
    public class BoutonModerne : Control, IControleTheme, IButtonControl
    {
        private bool _survol, _appui;
        private string _glyphe;
        private bool _accent, _coche;
        private Color _pastille = Color.Empty;
        protected Theme _theme = Theme.Clair;

        private static readonly Font PoliceParDefaut = new Font("Segoe UI", 9f);

        /// <summary>Taille d'icône en pixels pour l'écran du bouton (16 à 100 %).</summary>
        private int TailleIcone => Math.Max(16, LogicalToDeviceUnits(16));

        public BoutonModerne()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            Cursor = Cursors.Hand;
            // Police partagée : la version 4 créait une police par bouton, jamais libérée (fuite de ressources GDI)
            Font = PoliceParDefaut;
            Padding = new Padding(10, 4, 10, 4);
            Size = new Size(90, 28);
            TabStop = true;
            AppliquerTheme(ThemeManager.Courant);
        }

        /// <summary>Symbole (police Segoe Fluent / MDL2) affiché à gauche du texte.</summary>
        [DefaultValue(null)]
        public string Glyphe { get => _glyphe; set { _glyphe = value; Invalidate(); } }

        /// <summary>Bouton principal : fond de couleur d'accent.</summary>
        [DefaultValue(false)]
        public bool Accent { get => _accent; set { _accent = value; Invalidate(); } }

        /// <summary>État « sélectionné » (sélecteur de langage, onglet…).</summary>
        [DefaultValue(false)]
        public bool Coche { get => _coche; set { _coche = value; Invalidate(); } }

        [DefaultValue(6)]
        public int Rayon { get; set; } = 6;

        /// <summary>Fond au repos (sinon transparent).</summary>
        [DefaultValue(false)]
        public bool FondVisible { get; set; }

        /// <summary>Texte aligné à gauche (palette) plutôt que centré.</summary>
        [DefaultValue(false)]
        public bool AlignerAGauche { get; set; }

        /// <summary>Pastille de couleur à gauche du texte (catégorie d'un bouton de la palette).</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color Pastille { get => _pastille; set { _pastille = value; Invalidate(); } }

        public DialogResult DialogResult { get; set; }
        public void NotifyDefault(bool value) { }
        public void PerformClick() { if (Enabled) OnClick(EventArgs.Empty); }

        public override Size GetPreferredSize(Size proposedSize)
        {
            var t = TextRenderer.MeasureText(Text ?? "", Font);
            int largeurIcone = string.IsNullOrEmpty(_glyphe) ? 0 : TailleIcone + (string.IsNullOrEmpty(Text) ? 0 : LogicalToDeviceUnits(6));
            int largeurPastille = _pastille.IsEmpty ? 0 : LogicalToDeviceUnits(14);
            return new Size(Padding.Horizontal + largeurIcone + largeurPastille + (string.IsNullOrEmpty(Text) ? 0 : t.Width), Math.Max(24, t.Height + Padding.Vertical));
        }

        protected override void OnMouseEnter(EventArgs e) { _survol = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _survol = false; _appui = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _appui = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _appui = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { PerformClick(); e.Handled = true; }
            base.OnKeyDown(e);
        }

        private static Color Melanger(Color a, Color b, float t) =>
            Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new Rectangle(0, 0, Width - 1, Height - 2);
            if (_appui) r.Offset(0, 1);

            Color fond = Color.Transparent, texte = _theme.Texte, bord = Color.Transparent;
            bool ombre = false;
            if (_accent)
            {
                fond = !Enabled ? _theme.FondSurvol : _appui ? Melanger(_theme.Accent, Color.Black, 0.12f) : _survol ? _theme.AccentSurvol : _theme.Accent;
                texte = Enabled ? _theme.TexteSurAccent : _theme.TexteSecondaire;
                ombre = Enabled && !_appui;
            }
            else
            {
                if (_coche) { fond = Melanger(_theme.FondBarre, _theme.Accent, _theme.EstSombre ? 0.22f : 0.10f); bord = _theme.Accent; }
                else if (_appui) { fond = _theme.FondSelection; bord = _theme.Accent; }
                else if (_survol && Enabled)
                {
                    fond = FondVisible ? Melanger(_theme.FondBarre, _theme.Accent, _theme.EstSombre ? 0.14f : 0.06f) : _theme.FondSurvol;
                    bord = FondVisible ? Color.FromArgb(170, _theme.Accent) : Color.Transparent;
                    ombre = FondVisible;
                }
                else if (FondVisible) { fond = _theme.Fond; bord = _theme.Bordure; ombre = true; }
                texte = Enabled ? (_coche ? _theme.Accent : _theme.Texte) : _theme.TexteSecondaire;
            }

            if (ombre)
                using (var chemin = RenduModerne.CheminArrondi(new Rectangle(r.X, r.Y + 1, r.Width, r.Height), Rayon))
                using (var b = new SolidBrush(Color.FromArgb(_theme.EstSombre ? 60 : 22, 0, 0, 0)))
                    g.FillPath(b, chemin);
            if (fond.A > 0) using (var chemin = RenduModerne.CheminArrondi(r, Rayon)) using (var b = new SolidBrush(fond)) g.FillPath(b, chemin);
            if (bord.A > 0) using (var chemin = RenduModerne.CheminArrondi(r, Rayon)) using (var p = new Pen(bord)) g.DrawPath(p, chemin);
            if (Focused && ShowFocusCues)
                using (var chemin = RenduModerne.CheminArrondi(Rectangle.Inflate(r, -1, -1), Rayon)) using (var p = new Pen(_theme.Accent) { DashStyle = DashStyle.Dot }) g.DrawPath(p, chemin);

            int x = r.X + Padding.Left;
            bool texteVide = string.IsNullOrEmpty(Text);
            bool aGauche = AlignerAGauche || !string.IsNullOrEmpty(_glyphe) || !_pastille.IsEmpty;
            if (!_pastille.IsEmpty)
            {
                int tp = LogicalToDeviceUnits(8);
                using (var b = new SolidBrush(Enabled ? _pastille : _theme.Bordure))
                    g.FillEllipse(b, x, r.Y + (r.Height - tp) / 2, tp, tp);
                x += LogicalToDeviceUnits(14);
            }
            if (!string.IsNullOrEmpty(_glyphe))
            {
                int ti = TailleIcone;
                var img = Icones.Image(_glyphe, texte, ti);
                int xi = texteVide ? (Width - ti) / 2 : x;
                g.DrawImage(img, xi, r.Y + (r.Height - ti) / 2);
                x += ti + LogicalToDeviceUnits(6);
            }
            if (!texteVide)
            {
                var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix |
                            (aGauche ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter);
                var rt = aGauche ? new Rectangle(x, r.Y, r.Right - x - Padding.Right + 2, r.Height) : r;
                TextRenderer.DrawText(g, Text, Font, rt, texte, flags);
            }
        }

        public virtual void AppliquerTheme(Theme t)
        {
            _theme = t;
            BackColor = Color.Transparent;
            Invalidate();
        }
    }

    /// <summary>Bouton carré ne montrant qu'une icône (barres d'en-tête des panneaux).</summary>
    public class BoutonIcone : BoutonModerne
    {
        public BoutonIcone()
        {
            Size = new Size(26, 24);
            Padding = new Padding(0);
            Rayon = 4;
        }
        public override Size GetPreferredSize(Size proposedSize) => new Size(LogicalToDeviceUnits(26), LogicalToDeviceUnits(24));
    }

    /// <summary>
    /// Bandeau d'onglets plat (Console / Problèmes, fichiers…) : onglet actif souligné de la couleur d'accent,
    /// pastille de compteur facultative. Les contrôles ajoutés dans <see cref="ZoneActions"/> s'affichent à droite.
    /// Version 3.1 : si <see cref="Fermables"/>, chaque onglet a une croix (visible sur l'onglet actif et au survol ;
    /// un point ● la remplace quand le fichier est modifié), et le clic molette ferme l'onglet.
    /// </summary>
    public class BarreOnglets : Panel, IControleTheme
    {
        public sealed class Onglet
        {
            public string Texte;
            public string Glyphe;
            /// <summary>Image à la place du glyphe (icône de fichier .agc, par exemple).</summary>
            public Image ImageIcone;
            public string Badge;
            public Color? CouleurBadge;
            public Control Contenu;
            /// <summary>Contenu modifié non enregistré : un point remplace la croix.</summary>
            public bool Modifie;
            /// <summary>Info-bulle (chemin complet du fichier…).</summary>
            public string InfoBulle;
            internal Rectangle Zone, ZoneFermer;
        }

        private readonly List<Onglet> _onglets = new List<Onglet>();
        private int _actif = -1, _survol = -1;
        private bool _survolFermer;
        private Theme _theme = Theme.Clair;
        private readonly Font _police = new Font("Segoe UI", 9f);
        private readonly Font _policeBadge = new Font("Segoe UI", 7.5f, FontStyle.Bold);
        private readonly ToolTip _bulle = new ToolTip();
        private string _bulleCourante;

        public event EventHandler OngletChange;
        /// <summary>L'utilisateur demande la fermeture d'un onglet (croix ou clic molette).</summary>
        public event EventHandler<Onglet> FermetureDemandee;

        /// <summary>Afficher une croix de fermeture sur les onglets.</summary>
        [DefaultValue(false)]
        public bool Fermables { get; set; }

        /// <summary>Zone à droite du bandeau pour des boutons d'action (effacer, agrandir…).</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public FlowLayoutPanel ZoneActions { get; } = new FlowLayoutPanel
        {
            Dock = DockStyle.Right, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(0, 4, 6, 0)
        };

        public BarreOnglets()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Height = 34;
            Dock = DockStyle.Top;
            Controls.Add(ZoneActions);
            AppliquerTheme(ThemeManager.Courant);
        }

        [Browsable(false)] public IReadOnlyList<Onglet> Onglets => _onglets;
        [Browsable(false)] public int IndexActif => _actif;
        [Browsable(false)] public Onglet Actif => _actif >= 0 && _actif < _onglets.Count ? _onglets[_actif] : null;

        public Onglet Ajouter(string texte, string glyphe, Control contenu)
        {
            var o = new Onglet { Texte = texte, Glyphe = glyphe, Contenu = contenu };
            _onglets.Add(o);
            if (contenu != null) contenu.Visible = false;
            if (_actif < 0) Selectionner(0);
            Invalidate();
            return o;
        }

        /// <summary>Retire un onglet ; l'onglet voisin devient actif (sans déclencher OngletChange).</summary>
        public void Retirer(Onglet o)
        {
            int i = _onglets.IndexOf(o);
            if (i < 0) return;
            _onglets.RemoveAt(i);
            if (_actif >= _onglets.Count) _actif = _onglets.Count - 1;
            else if (i < _actif) _actif--;
            _survol = -1;
            Invalidate();
        }

        public void Selectionner(int index)
        {
            if (index < 0 || index >= _onglets.Count) return;
            if (index == _actif) return;
            _actif = index;
            for (int i = 0; i < _onglets.Count; i++)
                if (_onglets[i].Contenu != null) _onglets[i].Contenu.Visible = i == index;
            _onglets[index].Contenu?.BringToFront();
            Invalidate();
            OngletChange?.Invoke(this, EventArgs.Empty);
        }

        public void Selectionner(Onglet o) => Selectionner(_onglets.IndexOf(o));

        public void DefinirBadge(Onglet o, string badge, Color? couleur = null)
        {
            o.Badge = badge; o.CouleurBadge = couleur; Invalidate();
        }

        public void DefinirTexte(Onglet o, string texte) { o.Texte = texte; Invalidate(); }

        public void DefinirModifie(Onglet o, bool modifie) { if (o.Modifie != modifie) { o.Modifie = modifie; Invalidate(); } }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(_theme.FondBarre);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int x = 6;
            int limite = Width - ZoneActions.Width;
            for (int i = 0; i < _onglets.Count; i++)
            {
                var o = _onglets[i];
                bool actif = i == _actif, survol = i == _survol;
                var tailleTexte = TextRenderer.MeasureText(g, o.Texte, _police);
                int largeurBadge = string.IsNullOrEmpty(o.Badge) ? 0 : 8 + Math.Max(16, TextRenderer.MeasureText(o.Badge, _policeBadge).Width + 8);
                int largeur = 16 + tailleTexte.Width + (o.Glyphe != null || o.ImageIcone != null ? 22 : 0) + largeurBadge + (Fermables ? 22 : 0);
                o.Zone = new Rectangle(x, 0, largeur, Height);
                Color couleur = actif ? _theme.Texte : _theme.TexteSecondaire;

                if (actif && Fermables)
                    using (var b = new SolidBrush(_theme.Fond)) g.FillRectangle(b, new Rectangle(x, 3, largeur, Height - 3));
                else if (survol && !actif)
                    using (var b = new SolidBrush(_theme.FondSurvol)) g.FillRectangle(b, new Rectangle(x, 4, largeur, Height - 8));

                int cx = x + 8;
                if (o.ImageIcone != null) { g.DrawImage(o.ImageIcone, new Rectangle(cx, (Height - 16) / 2, 16, 16)); cx += 22; }
                else if (o.Glyphe != null) { g.DrawImage(Icones.Image(o.Glyphe, actif ? _theme.Accent : couleur, 16), cx, (Height - 16) / 2); cx += 22; }
                TextRenderer.DrawText(g, o.Texte, _police, new Point(cx, (Height - tailleTexte.Height) / 2), couleur);
                cx += tailleTexte.Width + 4;
                if (!string.IsNullOrEmpty(o.Badge))
                {
                    var tb = TextRenderer.MeasureText(o.Badge, _policeBadge);
                    var rb = new Rectangle(cx, (Height - 16) / 2, Math.Max(16, tb.Width + 8), 16);
                    RenduModerne.RemplirArrondi(g, rb, o.CouleurBadge ?? _theme.FondSelection, 8);
                    TextRenderer.DrawText(g, o.Badge, _policeBadge, rb, o.CouleurBadge.HasValue ? Color.White : _theme.Texte,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                    cx += rb.Width + 4;
                }
                if (Fermables)
                {
                    o.ZoneFermer = new Rectangle(x + largeur - 24, (Height - 18) / 2, 18, 18);
                    bool survolCroix = survol && _survolFermer;
                    if (survolCroix) RenduModerne.RemplirArrondi(g, o.ZoneFermer, _theme.FondSelection, 4);
                    if (o.Modifie && !survolCroix)
                        using (var b = new SolidBrush(actif ? _theme.Texte : _theme.TexteSecondaire))
                            g.FillEllipse(b, o.ZoneFermer.X + 5, o.ZoneFermer.Y + 5, 8, 8);
                    else if (actif || survol)
                        g.DrawImage(Icones.Image(Icones.Fermer, survolCroix ? _theme.Texte : _theme.TexteSecondaire, 12), o.ZoneFermer.X + 3, o.ZoneFermer.Y + 3);
                }
                else o.ZoneFermer = Rectangle.Empty;
                if (actif) using (var b = new SolidBrush(_theme.Accent)) g.FillRectangle(b, Fermables ? new Rectangle(x, 0, largeur, 2) : new Rectangle(x + 6, Height - 2, largeur - 12, 2));
                if (Fermables) using (var p = new Pen(_theme.Bordure)) g.DrawLine(p, x + largeur, 6, x + largeur, Height - 6);
                x += largeur + (Fermables ? 1 : 2);
                if (x > limite) break;
            }
            using var trait = new Pen(_theme.Bordure);
            g.DrawLine(trait, 0, Height - 1, Width, Height - 1);
        }

        // ── Version 5.1 : réordonner les onglets en les faisant glisser (comme VS Code) ──
        private int _glisse = -1;
        private Point _departGlisse;
        private bool _glisserEnCours, _vientDeGlisser;

        /// <summary>Autoriser le glisser-déposer des onglets pour les réordonner.</summary>
        [DefaultValue(false)]
        public bool Reordonnables { get; set; }

        /// <summary>Un onglet a été déplacé par glisser-déposer.</summary>
        public event EventHandler OngletsReordonnes;

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!Reordonnables || e.Button != MouseButtons.Left) return;
            _glisse = _onglets.FindIndex(o => o.Zone.Contains(e.Location) && !(Fermables && o.ZoneFermer.Contains(e.Location)));
            _departGlisse = e.Location;
            _glisserEnCours = false;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_glisserEnCours) { _glisserEnCours = false; _vientDeGlisser = true; Cursor = Cursors.Default; OngletsReordonnes?.Invoke(this, EventArgs.Empty); }
            _glisse = -1;
        }

        private bool GlisserOnglet(MouseEventArgs e)
        {
            if (_glisse < 0 || e.Button != MouseButtons.Left) return false;
            if (!_glisserEnCours && Math.Abs(e.X - _departGlisse.X) < SystemInformation.DragSize.Width) return false;
            _glisserEnCours = true;
            Cursor = Cursors.SizeWE;
            int cible = _onglets.FindIndex(o => o.Zone.Contains(new Point(e.X, Height / 2)));
            if (cible < 0 && e.X > 0 && _onglets.Count > 0 && e.X > _onglets[_onglets.Count - 1].Zone.Right) cible = _onglets.Count - 1;
            if (cible >= 0 && cible != _glisse)
            {
                var actif = Actif;
                var o = _onglets[_glisse];
                _onglets.RemoveAt(_glisse);
                _onglets.Insert(cible, o);
                _glisse = cible;
                _actif = actif != null ? _onglets.IndexOf(actif) : _actif;
                Invalidate();
            }
            return true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (GlisserOnglet(e)) { base.OnMouseMove(e); return; }
            int s = _onglets.FindIndex(o => o.Zone.Contains(e.Location));
            bool croix = s >= 0 && Fermables && _onglets[s].ZoneFermer.Contains(e.Location);
            if (s != _survol || croix != _survolFermer) { _survol = s; _survolFermer = croix; Invalidate(); Cursor = s >= 0 ? Cursors.Hand : Cursors.Default; }
            string bulle = croix ? Libelles.Tr("Fermer (Ctrl+W)", "Close (Ctrl+W)") : s >= 0 ? _onglets[s].InfoBulle : null;
            if (bulle != _bulleCourante) { _bulleCourante = bulle; _bulle.SetToolTip(this, bulle); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e) { _survol = -1; _survolFermer = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            int s = _onglets.FindIndex(o => o.Zone.Contains(e.Location));
            if (_vientDeGlisser) { _vientDeGlisser = false; base.OnMouseClick(e); return; }
            if (s >= 0)
            {
                var o = _onglets[s];
                if (Fermables && (e.Button == MouseButtons.Middle || (e.Button == MouseButtons.Left && o.ZoneFermer.Contains(e.Location))))
                    FermetureDemandee?.Invoke(this, o);
                else if (e.Button == MouseButtons.Left || e.Button == MouseButtons.Right)
                    Selectionner(s);
            }
            base.OnMouseClick(e);
        }

        public void AppliquerTheme(Theme t)
        {
            _theme = t;
            BackColor = t.FondBarre;
            ZoneActions.BackColor = t.FondBarre;
            foreach (Control c in ZoneActions.Controls) ThemeManager.Appliquer(c, t);
            Invalidate();
        }
    }

    /// <summary>En-tête de panneau : titre en petites capitales et boutons d'action à droite.</summary>
    public class EnTetePanneau : Panel, IControleTheme
    {
        private string _titre = "";
        private Theme _theme = Theme.Clair;
        private readonly Font _police = new Font("Segoe UI Semibold", 8.25f);

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public FlowLayoutPanel ZoneActions { get; } = new FlowLayoutPanel
        {
            Dock = DockStyle.Right, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false, Padding = new Padding(0, 3, 4, 0)
        };

        public EnTetePanneau()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Dock = DockStyle.Top;
            Height = 32;
            Controls.Add(ZoneActions);
        }

        [DefaultValue("")]
        public string Titre { get => _titre; set { _titre = value ?? ""; Invalidate(); } }

        /// <summary>Fond utilisé (celui du panneau parent par défaut).</summary>
        [DefaultValue(true)]
        public bool FondPanneau { get; set; } = true;

        // ── Version 5.1 : section repliable, comme les sections de l'explorateur de VS Code ──
        private bool _repliable, _replie, _survol;

        /// <summary>Un clic sur l'en-tête replie / déplie la section (chevron à gauche du titre).</summary>
        [DefaultValue(false)]
        public bool Repliable { get => _repliable; set { _repliable = value; Cursor = value ? Cursors.Hand : Cursors.Default; Invalidate(); } }

        /// <summary>Section repliée (seul l'en-tête reste visible).</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool Replie
        {
            get => _replie;
            set
            {
                if (_replie == value) return;
                _replie = value;
                Invalidate();
                ReplieChange?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>Trait fin au-dessus de l'en-tête (séparation avec la section précédente).</summary>
        [DefaultValue(false)]
        public bool TraitHaut { get; set; }

        /// <summary>Les boutons d'action ne s'affichent qu'au survol de la section (épuré, comme VS Code).</summary>
        [DefaultValue(false)]
        public bool ActionsAuSurvol { get => _actionsAuSurvol; set { _actionsAuSurvol = value; MajActions(); Invalidate(); } }
        private bool _actionsAuSurvol;

        public event EventHandler ReplieChange;

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (_repliable && e.Button == MouseButtons.Left) Replie = !Replie;
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _survol = true; MajActions(); Invalidate(); }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            // La souris peut passer sur un bouton d'action : on ne masque que si elle a vraiment quitté l'en-tête
            if (!ClientRectangle.Contains(PointToClient(Cursor.Position))) { _survol = false; MajActions(); Invalidate(); }
        }

        private void MajActions() { if (ActionsAuSurvol) ZoneActions.Visible = _survol && !_replie; }

        protected override void OnCreateControl()
        {
            base.OnCreateControl();
            foreach (Control c in ZoneActions.Controls) c.MouseLeave += (s, e) => OnMouseLeave(e);
            MajActions();
        }

        public BoutonIcone AjouterAction(string glyphe, string infoBulle, EventHandler action, ToolTip bulles)
        {
            var b = new BoutonIcone { Glyphe = glyphe };
            b.Click += action;
            bulles?.SetToolTip(b, infoBulle);
            ZoneActions.Controls.Add(b);
            return b;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);   // le survol éclaircit seulement le titre (les boutons d'action gardent le même fond)
            if (TraitHaut)
                using (var p = new Pen(_theme.Bordure)) e.Graphics.DrawLine(p, 0, 0, Width, 0);
            int x = LogicalToDeviceUnits(12);
            if (_repliable)
            {
                int tc = Math.Max(12, LogicalToDeviceUnits(12));
                e.Graphics.DrawImage(Icones.Image(_replie ? Icones.ChevronDroite : Icones.ChevronBas, _theme.TexteSecondaire, tc),
                    LogicalToDeviceUnits(6), (Height - tc) / 2);
                x = LogicalToDeviceUnits(6) + tc + LogicalToDeviceUnits(4);
            }
            int largeurActions = ZoneActions.Visible ? ZoneActions.Width : 0;
            TextRenderer.DrawText(e.Graphics, _titre.ToUpperInvariant(), _police, new Rectangle(x, 0, Width - largeurActions - x, Height),
                _repliable && _survol ? _theme.Texte : _theme.TexteSecondaire, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        public void AppliquerTheme(Theme t)
        {
            _theme = t;
            BackColor = FondPanneau ? t.FondPanneau : t.FondBarre;
            ZoneActions.BackColor = BackColor;
            foreach (Control c in ZoneActions.Controls) ThemeManager.Appliquer(c, t);
            Invalidate();
        }
    }

    /// <summary>Panneau peint d'une seule couleur avec une bordure fine optionnelle (séparation visuelle des zones).</summary>
    public class PanneauBordure : Panel
    {
        public PanneauBordure()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        [DefaultValue(typeof(AnchorStyles), "None")]
        public AnchorStyles Bordures { get; set; } = AnchorStyles.None;

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color CouleurBordure { get; set; } = Color.Gainsboro;

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using var p = new Pen(CouleurBordure);
            if ((Bordures & AnchorStyles.Top) != 0) e.Graphics.DrawLine(p, 0, 0, Width, 0);
            if ((Bordures & AnchorStyles.Bottom) != 0) e.Graphics.DrawLine(p, 0, Height - 1, Width, Height - 1);
            if ((Bordures & AnchorStyles.Left) != 0) e.Graphics.DrawLine(p, 0, 0, 0, Height);
            if ((Bordures & AnchorStyles.Right) != 0) e.Graphics.DrawLine(p, Width - 1, 0, Width - 1, Height);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Palette d'insertion rapide — version 5, refaite dans l'esprit de l'explorateur de VS Code.
    ///
    /// Toutes les instructions, boucles, routines et fonctions intégrées, rangées par catégorie repliable.
    /// La version 4 créait un bouton (et une police) par élément, recréés à chaque frappe dans la recherche ou
    /// à chaque changement de page : sur certains postes, les ressources graphiques s'épuisaient et les boutons
    /// cessaient de s'afficher. Ici tout est dessiné par un seul contrôle (<see cref="ListePalette"/>) :
    /// rien n'est créé ni détruit pendant l'utilisation, l'affichage reste net à toutes les échelles.
    ///
    /// • Clic (ou Entrée) sur un élément : son modèle (avec commentaire explicatif) est inséré au curseur.
    /// • Clic sur un titre (ou ← / →) : la catégorie se replie ou se déplie.
    /// • Zone de recherche : filtre instantané sans tenir compte des accents ; Entrée insère le premier résultat,
    ///   ↓ passe dans la liste.
    /// </summary>
    public sealed class PaletteInsertion : Panel, IControleTheme
    {
        /// <summary>Un élément de la palette.</summary>
        public sealed class Element
        {
            /// <summary>Nom affiché.</summary>
            public string Texte;
            /// <summary>Code inséré (syntaxe des modèles : ${1:nom} = champ à remplir, | = curseur). « @commenter » = action.</summary>
            public string Modele;
            /// <summary>Info-bulle : ce que fait l'élément, et un aperçu du code.</summary>
            public string Aide;
            /// <summary>Icône propre à l'élément (sinon celle de sa catégorie).</summary>
            public string Glyphe;
            /// <summary>Indication discrète affichée à droite (raccourci, forme courte…).</summary>
            public string Indication;
        }

        public sealed class Categorie
        {
            public string Cle;
            public string Titre;
            /// <summary>Couleur de la catégorie (même couleur que la coloration du code).</summary>
            public Func<Theme, Color> Couleur;
            /// <summary>Icône de la catégorie (sinon choisie d'après la clé).</summary>
            public string Glyphe;
            public List<Element> Elements = new List<Element>();
            /// <summary>Conservé pour compatibilité (la version 5 n'a plus de pages).</summary>
            internal int Page;
        }

        /// <summary>L'utilisateur choisit un élément : le modèle à insérer.</summary>
        public event Action<Element> InsertionDemandee;

        private readonly ZoneRecherche _zoneRecherche;
        private readonly ListePalette _liste;
        private List<Categorie> _categories = new List<Categorie>();
        private Theme _theme = ThemeManager.Courant;

        /// <summary>Conservé pour compatibilité (la version 5 affiche tout, sans pages).</summary>
        public int ElementsParPage { get; set; } = 8;

        public PaletteInsertion()
        {
            DoubleBuffered = true;
            Dock = DockStyle.Fill;
            _liste = new ListePalette(this) { Dock = DockStyle.Fill };
            _zoneRecherche = new ZoneRecherche { Dock = DockStyle.Top };
            _zoneRecherche.TexteChange += texte => _liste.Filtrer(texte);
            _zoneRecherche.Valider += () =>
            {
                var premier = _liste.PremierElement();
                if (premier != null) InsertionDemandee?.Invoke(premier);
            };
            _zoneRecherche.VersLaListe += () => { _liste.Focus(); _liste.SelectionnerPremier(); };
            Controls.Add(_liste);
            Controls.Add(_zoneRecherche);
            AppliquerTheme(ThemeManager.Courant);
        }

        /// <summary>Catégories affichées (palette de commandes : « Insérer › … »).</summary>
        public IReadOnlyList<Categorie> Categories => _categories;

        /// <summary>Texte grisé de la zone de recherche.</summary>
        public string TexteRecherche { get => _zoneRecherche.Indication; set => _zoneRecherche.Indication = value; }

        /// <summary>Remplace le contenu de la palette (changement de langue, première construction).</summary>
        public void DefinirCategories(IEnumerable<Categorie> categories)
        {
            _categories = categories.ToList();
            _liste.Reconstruire();
        }

        internal void Demander(Element e) { if (e != null) InsertionDemandee?.Invoke(e); }
        internal Theme ThemeCourant => _theme;
        internal List<Categorie> ListeCategories => _categories;

        public void AppliquerTheme(Theme theme)
        {
            _theme = theme ?? Theme.Clair;
            BackColor = _theme.FondPanneau;
            _zoneRecherche.AppliquerTheme(_theme);
            _liste.AppliquerTheme(_theme);
        }

        /// <summary>Recherche sans tenir compte des accents ni des majuscules.</summary>
        internal static string Simplifier(string s)
        {
            var d = (s ?? "").Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(d.Length);
            foreach (char c in d) if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(char.ToLowerInvariant(c));
            return sb.ToString();
        }

        /// <summary>Icône par défaut d'une catégorie (codes de la police Codicons).</summary>
        internal static string GlypheCategorie(Categorie c)
        {
            if (!string.IsNullOrEmpty(c.Glyphe)) return c.Glyphe;
            switch (c.Cle)
            {
                case "instructions": return "";      // symbol-method
                case "boucles": return "";           // sync
                case "routines": return "";          // symbol-namespace
                case "f:Nombres": return "";         // symbol-numeric
                case "f:Hasard": return "";          // symbol-event
                case "f:Textes": return "";          // symbol-string
                case "f:Conversions": return "";     // arrow-swap
                case "f:Statistiques": return "";    // graph
                case "f:Probabilités": return "";    // beaker
                case "f:Dessin": return "";          // graph-line
                case "__recherche": return "";       // search
                case "f:Listes": return "\uEB17";        // list-unordered (version 5)
                case "f:Fichiers": return "\uEA7B";      // file (version 5)
                default: return "";                  // symbol-misc
            }
        }

        // ═════════════════════════════════════════════════════════════════════
        // Zone de recherche : champ arrondi avec loupe, bordure d'accent au focus, croix pour effacer
        // ═════════════════════════════════════════════════════════════════════

        private sealed class ZoneRecherche : Panel
        {
            private readonly TextBox _texte = new TextBox { BorderStyle = BorderStyle.None };
            private Theme _theme = Theme.Clair;
            private bool _survolCroix;

            public event Action<string> TexteChange;
            public event Action Valider, VersLaListe;

            public string Indication { get => _texte.PlaceholderText; set => _texte.PlaceholderText = value; }

            public ZoneRecherche()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
                Controls.Add(_texte);
                _texte.TextChanged += (s, e) => { Invalidate(); TexteChange?.Invoke(_texte.Text.Trim()); };
                _texte.GotFocus += (s, e) => Invalidate();
                _texte.LostFocus += (s, e) => Invalidate();
                _texte.KeyDown += (s, e) =>
                {
                    if (e.KeyCode == Keys.Escape) { _texte.Clear(); e.SuppressKeyPress = true; }
                    else if (e.KeyCode == Keys.Enter) { Valider?.Invoke(); e.SuppressKeyPress = true; }
                    else if (e.KeyCode == Keys.Down) { VersLaListe?.Invoke(); e.SuppressKeyPress = true; }
                };
                Cursor = Cursors.IBeam;
                MouseDown += (s, e) => { if (ZoneCroix.Contains(e.Location) && _texte.TextLength > 0) _texte.Clear(); _texte.Focus(); };
                MouseMove += (s, e) =>
                {
                    bool sur = ZoneCroix.Contains(e.Location) && _texte.TextLength > 0;
                    if (sur != _survolCroix) { _survolCroix = sur; Cursor = sur ? Cursors.Hand : Cursors.IBeam; Invalidate(); }
                };
            }

            private float K => DeviceDpi / 96f;
            private int D(int v) => (int)Math.Round(v * K);
            private Rectangle Cadre => new Rectangle(D(10), D(8), Width - D(20), D(28));
            private Rectangle ZoneCroix { get { var c = Cadre; return new Rectangle(c.Right - D(24), c.Y + D(4), D(20), c.Height - D(8)); } }

            protected override void OnLayout(LayoutEventArgs e)
            {
                base.OnLayout(e);
                Height = D(44);
                var c = Cadre;
                int h = _texte.PreferredHeight;
                _texte.Bounds = new Rectangle(c.X + D(28), c.Y + (c.Height - h) / 2, Math.Max(10, c.Width - D(28) - D(26)), h);
            }

            protected override void OnDpiChangedAfterParent(EventArgs e) { base.OnDpiChangedAfterParent(e); PerformLayout(); Invalidate(); }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.Clear(_theme.FondPanneau);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var c = Cadre;
                bool focus = _texte.Focused;
                using (var chemin = RenduModerne.CheminArrondi(c, D(5)))
                {
                    using (var b = new SolidBrush(_theme.FondSaisie)) g.FillPath(b, chemin);
                    using (var p = new Pen(focus ? _theme.Accent : _theme.Bordure, focus ? 1.5f : 1f)) g.DrawPath(p, chemin);
                }
                int ti = D(16);
                Icones.Dessiner(g, Icones.Rechercher, focus ? _theme.Accent : _theme.TexteSecondaire, new RectangleF(c.X + D(8), c.Y + (c.Height - ti) / 2f, ti, ti));
                if (_texte.TextLength > 0)
                {
                    var z = ZoneCroix;
                    if (_survolCroix) using (var b = new SolidBrush(_theme.FondSurvol)) g.FillEllipse(b, z.X + (z.Width - z.Height) / 2, z.Y, z.Height, z.Height);
                    int tc = D(12);
                    Icones.Dessiner(g, Icones.Fermer, _theme.TexteSecondaire, new RectangleF(z.X + (z.Width - tc) / 2f, z.Y + (z.Height - tc) / 2f, tc, tc));
                }
            }

            public void AppliquerTheme(Theme t)
            {
                _theme = t;
                BackColor = t.FondPanneau;
                _texte.BackColor = t.FondSaisie;
                _texte.ForeColor = t.Texte;
                Invalidate();
            }
        }

        // ═════════════════════════════════════════════════════════════════════
        // Liste dessinée : titres de catégories et éléments, défilement fluide, navigation au clavier
        // ═════════════════════════════════════════════════════════════════════

        private sealed class ListePalette : Control
        {
            private sealed class Ligne
            {
                public Categorie Categorie;
                public Element Element;          // null : titre de catégorie
                public bool EstTitre => Element == null;
            }

            private readonly PaletteInsertion _palette;
            private readonly List<Ligne> _lignes = new List<Ligne>();
            private readonly HashSet<string> _repliees = new HashSet<string>();
            private readonly ToolTip _bulle = new ToolTip { AutoPopDelay = 20000, InitialDelay = 450, ReshowDelay = 120, ShowAlways = true };
            private Theme _theme = Theme.Clair;
            private string _filtre = "";
            private int _defilement;            // en pixels
            private int _survol = -1, _selection = -1;
            private bool _survolBarre, _glisseBarre;
            private int _glisseDepartY, _glisseDepartDefilement;
            private Font _policeTitre, _policeElement, _policeIndication;
            private int _dpiPolices;
            private string _bulleCourante;

            public ListePalette(PaletteInsertion palette)
            {
                _palette = palette;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                         ControlStyles.UserPaint | ControlStyles.Selectable, true);
                TabStop = true;
            }

            private float K => DeviceDpi / 96f;
            private int D(int v) => (int)Math.Round(v * K);
            private int HauteurTitre => D(28);
            private int HauteurElement => D(26);   // version 5.1 : lignes compactes, comme l'explorateur de VS Code
            private int LargeurBarre => D(_survolBarre || _glisseBarre ? 10 : 6);
            private int HauteurLigne(Ligne l) => l.EstTitre ? HauteurTitre : HauteurElement;
            private int HauteurTotale => _lignes.Sum(HauteurLigne) + D(10);
            private int DefilementMax => Math.Max(0, HauteurTotale - Height);

            private void Polices()
            {
                if (_policeTitre != null && _dpiPolices == DeviceDpi) return;
                _policeTitre?.Dispose(); _policeElement?.Dispose(); _policeIndication?.Dispose();
                // Tailles en pixels calculées pour l'écran : indépendantes de la mise à l'échelle des fenêtres
                _policeTitre = new Font("Segoe UI Semibold", 8.25f * K * 96f / 72f, GraphicsUnit.Pixel);
                _policeElement = new Font("Segoe UI", 9f * K * 96f / 72f, GraphicsUnit.Pixel);
                _policeIndication = new Font("Segoe UI", 8.25f * K * 96f / 72f, GraphicsUnit.Pixel);
                _dpiPolices = DeviceDpi;
            }

            // ── Contenu ──────────────────────────────────────────────────────

            public void Filtrer(string texte)
            {
                _filtre = texte ?? "";
                _defilement = 0;
                Reconstruire();
            }

            public void Reconstruire()
            {
                var ancienne = _selection >= 0 && _selection < _lignes.Count ? _lignes[_selection] : null;
                _lignes.Clear();
                if (_filtre.Length > 0)
                {
                    string f = Simplifier(_filtre);
                    var res = _palette.ListeCategories
                        .SelectMany(c => c.Elements.Select(e => (c, e)))
                        .Where(x => Simplifier(x.e.Texte).Contains(f) || Simplifier(x.e.Aide).Contains(f))
                        .OrderBy(x => Simplifier(x.e.Texte).StartsWith(f) ? 0 : Simplifier(x.e.Texte).Contains(f) ? 1 : 2)
                        .ToList();
                    var cat = new Categorie
                    {
                        Cle = "__recherche",
                        Titre = res.Count == 0 ? Libelles.Tr("Aucun résultat", "No result") : Libelles.Tr($"Résultats ({res.Count})", $"Results ({res.Count})"),
                        Couleur = t => t.Accent
                    };
                    _lignes.Add(new Ligne { Categorie = cat });
                    foreach (var (c, e) in res) _lignes.Add(new Ligne { Categorie = c, Element = e });
                }
                else
                {
                    foreach (var c in _palette.ListeCategories)
                    {
                        _lignes.Add(new Ligne { Categorie = c });
                        if (!_repliees.Contains(c.Cle)) foreach (var e in c.Elements) _lignes.Add(new Ligne { Categorie = c, Element = e });
                    }
                }
                _selection = ancienne == null ? -1 : _lignes.FindIndex(l => l.Element == ancienne.Element && l.Categorie == ancienne.Categorie);
                _survol = -1;
                _defilement = Math.Max(0, Math.Min(_defilement, DefilementMax));
                Invalidate();
            }

            public Element PremierElement() => _lignes.FirstOrDefault(l => !l.EstTitre)?.Element;

            public void SelectionnerPremier()
            {
                _selection = _lignes.FindIndex(l => !l.EstTitre);
                if (_selection < 0 && _lignes.Count > 0) _selection = 0;
                RendreVisible(_selection);
                Invalidate();
            }

            private int IndexA(int y)
            {
                int haut = -_defilement + D(4);
                for (int i = 0; i < _lignes.Count; i++)
                {
                    int h = HauteurLigne(_lignes[i]);
                    if (y >= haut && y < haut + h) return i;
                    haut += h;
                }
                return -1;
            }

            private Rectangle Zone(int index)
            {
                int haut = -_defilement + D(4);
                for (int i = 0; i < index; i++) haut += HauteurLigne(_lignes[i]);
                return new Rectangle(0, haut, Width, HauteurLigne(_lignes[index]));
            }

            private void RendreVisible(int index)
            {
                if (index < 0 || index >= _lignes.Count) return;
                var z = Zone(index);
                if (z.Top < 0) _defilement += z.Top - D(4);
                else if (z.Bottom > Height) _defilement += z.Bottom - Height + D(4);
                _defilement = Math.Max(0, Math.Min(_defilement, DefilementMax));
            }

            private void Activer(int index)
            {
                if (index < 0 || index >= _lignes.Count) return;
                var l = _lignes[index];
                if (l.EstTitre) Basculer(l.Categorie);
                else _palette.Demander(l.Element);
            }

            private void Basculer(Categorie c)
            {
                if (c.Cle == "__recherche") return;
                if (!_repliees.Remove(c.Cle)) _repliees.Add(c.Cle);
                Reconstruire();
                _selection = _lignes.FindIndex(l => l.EstTitre && l.Categorie == c);
                RendreVisible(_selection);
            }

            // ── Barre de défilement fine (style VS Code) ─────────────────────

            private Rectangle Pouce
            {
                get
                {
                    int total = HauteurTotale;
                    if (total <= Height || Height <= 0) return Rectangle.Empty;
                    int h = Math.Max(D(24), Height * Height / total);
                    int y = (int)((long)(Height - h) * _defilement / Math.Max(1, DefilementMax));
                    return new Rectangle(Width - LargeurBarre - D(2), y, LargeurBarre, h);
                }
            }

            // ── Souris ───────────────────────────────────────────────────────

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                if (_glisseBarre)
                {
                    int total = HauteurTotale, h = Pouce.Height;
                    if (Height > h)
                        _defilement = Math.Max(0, Math.Min(DefilementMax, _glisseDepartDefilement + (int)((long)(e.Y - _glisseDepartY) * DefilementMax / (Height - h))));
                    Invalidate();
                    return;
                }
                bool surBarre = e.X >= Width - D(14) && !Pouce.IsEmpty;
                if (surBarre != _survolBarre) { _survolBarre = surBarre; Invalidate(); }
                int i = surBarre ? -1 : IndexA(e.Y);
                if (i != _survol)
                {
                    _survol = i;
                    Cursor = i >= 0 ? Cursors.Hand : Cursors.Default;
                    Invalidate();
                    string texte = i >= 0 ? (_lignes[i].EstTitre
                        ? (_lignes[i].Categorie.Cle == "__recherche" ? null : _repliees.Contains(_lignes[i].Categorie.Cle) ? Libelles.Tr("Cliquez pour déplier", "Click to expand") : Libelles.Tr("Cliquez pour replier", "Click to collapse"))
                        : _lignes[i].Element.Aide) : null;
                    if (texte != _bulleCourante) { _bulleCourante = texte; _bulle.SetToolTip(this, texte); }
                }
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                _survol = -1; _survolBarre = false;
                _bulleCourante = null; _bulle.SetToolTip(this, null);
                Invalidate();
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                Focus();
                if (e.Button != MouseButtons.Left) return;
                var pouce = Pouce;
                if (!pouce.IsEmpty && e.X >= Width - D(14))
                {
                    if (pouce.Contains(new Point(pouce.X, e.Y))) { _glisseBarre = true; _glisseDepartY = e.Y; _glisseDepartDefilement = _defilement; Capture = true; }
                    else { _defilement = Math.Max(0, Math.Min(DefilementMax, _defilement + (e.Y < pouce.Top ? -Height : Height) * 9 / 10)); Invalidate(); }
                    return;
                }
                int i = IndexA(e.Y);
                if (i >= 0) { _selection = i; Invalidate(); Activer(i); }
            }

            protected override void OnMouseUp(MouseEventArgs e)
            {
                base.OnMouseUp(e);
                if (_glisseBarre) { _glisseBarre = false; Capture = false; Invalidate(); }
            }

            protected override void OnMouseWheel(MouseEventArgs e)
            {
                base.OnMouseWheel(e);
                int pas = HauteurElement * 3 * Math.Max(1, SystemInformation.MouseWheelScrollLines) / 3;
                _defilement = Math.Max(0, Math.Min(DefilementMax, _defilement - Math.Sign(e.Delta) * pas));
                _survol = IndexA(e.Y);
                Invalidate();
            }

            protected override void OnResize(EventArgs e)
            {
                base.OnResize(e);
                _defilement = Math.Max(0, Math.Min(_defilement, DefilementMax));
                Invalidate();
            }

            protected override void OnDpiChangedAfterParent(EventArgs e) { base.OnDpiChangedAfterParent(e); Invalidate(); }

            // ── Clavier ──────────────────────────────────────────────────────

            protected override bool IsInputKey(Keys k) =>
                k == Keys.Up || k == Keys.Down || k == Keys.Left || k == Keys.Right || k == Keys.Enter || k == Keys.Space ||
                k == Keys.Home || k == Keys.End || k == Keys.PageUp || k == Keys.PageDown || base.IsInputKey(k);

            protected override void OnKeyDown(KeyEventArgs e)
            {
                base.OnKeyDown(e);
                if (_lignes.Count == 0) return;
                int parPage = Math.Max(1, Height / HauteurElement - 1);
                switch (e.KeyCode)
                {
                    case Keys.Down: _selection = Math.Min(_lignes.Count - 1, _selection + 1); break;
                    case Keys.Up: _selection = Math.Max(0, _selection - 1); break;
                    case Keys.PageDown: _selection = Math.Min(_lignes.Count - 1, Math.Max(0, _selection) + parPage); break;
                    case Keys.PageUp: _selection = Math.Max(0, _selection - parPage); break;
                    case Keys.Home: _selection = 0; break;
                    case Keys.End: _selection = _lignes.Count - 1; break;
                    case Keys.Enter: case Keys.Space: Activer(_selection); e.Handled = true; return;
                    case Keys.Left:
                        if (_selection >= 0)
                        {
                            var c = _lignes[_selection].Categorie;
                            if (_lignes[_selection].EstTitre) { if (!_repliees.Contains(c.Cle)) Basculer(c); }
                            else _selection = _lignes.FindIndex(l => l.EstTitre && l.Categorie == c);
                        }
                        break;
                    case Keys.Right:
                        if (_selection >= 0 && _lignes[_selection].EstTitre && _repliees.Contains(_lignes[_selection].Categorie.Cle)) Basculer(_lignes[_selection].Categorie);
                        break;
                    default: return;
                }
                if (_selection < 0) _selection = 0;
                RendreVisible(_selection);
                Invalidate();
                e.Handled = true;
            }

            protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
            protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

            // ── Dessin ───────────────────────────────────────────────────────

            private static Color Melanger(Color a, Color b, float t) =>
                Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));

            protected override void OnPaint(PaintEventArgs e)
            {
                Polices();
                var g = e.Graphics;
                g.Clear(_theme.FondPanneau);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int haut = -_defilement + D(4);
                int droite = Width - D(12);
                for (int i = 0; i < _lignes.Count; i++)
                {
                    var l = _lignes[i];
                    int h = HauteurLigne(l);
                    if (haut + h >= 0 && haut <= Height)
                    {
                        var r = new Rectangle(0, haut, droite, h);
                        if (l.EstTitre) DessinerTitre(g, l, r, i);
                        else DessinerElement(g, l, r, i);
                    }
                    haut += h;
                }
                if (_lignes.Count == 1 && _filtre.Length > 0)
                    TextRenderer.DrawText(g, Libelles.Tr("Essayez un autre mot : racine, boucle, moyenne…", "Try another word: sqrt, loop, mean…"),
                        _policeIndication, new Rectangle(D(16), HauteurTitre + D(10), Width - D(28), D(40)), _theme.TexteSecondaire, TextFormatFlags.WordBreak);

                var pouce = Pouce;
                if (!pouce.IsEmpty)
                {
                    int alpha = _glisseBarre ? 150 : _survolBarre ? 110 : 60;
                    using var b = new SolidBrush(Color.FromArgb(alpha, _theme.TexteSecondaire));
                    using var p = RenduModerne.CheminArrondi(pouce, pouce.Width / 2);
                    g.FillPath(b, p);
                }
            }

            private void DessinerTitre(Graphics g, Ligne l, Rectangle r, int i)
            {
                bool survol = i == _survol, choisi = i == _selection && Focused;
                if (survol || choisi)
                    using (var b = new SolidBrush(choisi ? Melanger(_theme.FondPanneau, _theme.Accent, _theme.EstSombre ? 0.20f : 0.10f) : _theme.FondSurvol)) g.FillRectangle(b, r);
                bool repliee = _repliees.Contains(l.Categorie.Cle);
                int tc = D(16);
                // Chevron : replié › / déplié ⌄ (codicons chevron-right / chevron-down)
                if (l.Categorie.Cle != "__recherche")
                    Icones.Dessiner(g, repliee ? "" : "", _theme.TexteSecondaire, new RectangleF(r.X + D(6), r.Y + (r.Height - tc) / 2f, tc, tc));
                var couleur = l.Categorie.Couleur?.Invoke(_theme) ?? _theme.Accent;
                int ti = D(14);
                Icones.Dessiner(g, GlypheCategorie(l.Categorie), couleur, new RectangleF(r.X + D(24), r.Y + (r.Height - ti) / 2f, ti, ti));
                string titre = l.Categorie.Titre.ToUpper(CultureInfo.CurrentCulture);
                var zoneTexte = new Rectangle(r.X + D(44), r.Y, r.Width - D(44) - D(36), r.Height);
                TextRenderer.DrawText(g, titre, _policeTitre, zoneTexte, _theme.Texte,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                if (l.Categorie.Cle != "__recherche")
                {
                    // Compteur dans une pastille, à droite
                    string n = l.Categorie.Elements.Count.ToString(CultureInfo.InvariantCulture);
                    var t = TextRenderer.MeasureText(n, _policeIndication, Size.Empty, TextFormatFlags.NoPadding);
                    int lb = Math.Max(D(18), t.Width + D(10)), hb = D(16);
                    var badge = new Rectangle(r.Right - lb - D(4), r.Y + (r.Height - hb) / 2, lb, hb);
                    using (var b = new SolidBrush(Melanger(_theme.FondPanneau, couleur, _theme.EstSombre ? 0.28f : 0.14f)))
                    using (var p = RenduModerne.CheminArrondi(badge, hb / 2)) g.FillPath(b, p);
                    TextRenderer.DrawText(g, n, _policeIndication, badge, _theme.Texte, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }
            }

            private void DessinerElement(Graphics g, Ligne l, Rectangle r, int i)
            {
                bool survol = i == _survol, choisi = i == _selection;
                var zone = new Rectangle(r.X + D(6), r.Y + D(1), r.Width - D(8), r.Height - D(2));
                if (survol || choisi)
                {
                    Color fond = choisi && Focused ? Melanger(_theme.FondPanneau, _theme.Accent, _theme.EstSombre ? 0.24f : 0.12f)
                               : survol ? _theme.FondSurvol : Melanger(_theme.FondPanneau, _theme.FondSurvol, 0.6f);
                    using (var b = new SolidBrush(fond)) using (var p = RenduModerne.CheminArrondi(zone, D(4))) g.FillPath(b, p);
                    if (choisi && Focused)
                        using (var b = new SolidBrush(_theme.Accent)) g.FillRectangle(b, zone.X, zone.Y + D(5), D(2), zone.Height - D(10));
                }
                var couleur = l.Categorie.Couleur?.Invoke(_theme) ?? _theme.Accent;
                // Version 5.1 : icône seule, dans la couleur de la catégorie (plus de carré teinté : barre plus épurée)
                int tp = D(18);
                var pastille = new Rectangle(zone.X + D(24), zone.Y + (zone.Height - tp) / 2, tp, tp);
                int ti = D(15);
                Icones.Dessiner(g, l.Element.Glyphe ?? GlypheCategorie(l.Categorie), couleur, new RectangleF(pastille.X + (tp - ti) / 2f, pastille.Y + (tp - ti) / 2f, ti, ti));

                int xTexte = pastille.Right + D(8);
                int largeurIndication = 0;
                if (!string.IsNullOrEmpty(l.Element.Indication) && zone.Width > D(200))
                {
                    var t = TextRenderer.MeasureText(l.Element.Indication, _policeIndication);
                    largeurIndication = Math.Min(t.Width, zone.Width / 3);
                    TextRenderer.DrawText(g, l.Element.Indication, _policeIndication,
                        new Rectangle(zone.Right - largeurIndication - D(6), zone.Y, largeurIndication, zone.Height), _theme.TexteSecondaire,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.Right | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
                var zt = new Rectangle(xTexte, zone.Y, zone.Right - xTexte - largeurIndication - D(10), zone.Height);
                TextRenderer.DrawText(g, l.Element.Texte, _policeElement, zt, _theme.Texte,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            }

            public void AppliquerTheme(Theme t)
            {
                _theme = t;
                BackColor = t.FondPanneau;
                Invalidate();
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing) { _bulle.Dispose(); _policeTitre?.Dispose(); _policeElement?.Dispose(); _policeIndication?.Dispose(); }
                base.Dispose(disposing);
            }
        }
    }
}

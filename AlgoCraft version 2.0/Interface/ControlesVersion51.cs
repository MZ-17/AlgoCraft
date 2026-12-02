using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Version 5.1 — barre d'activité verticale à gauche, comme dans VS Code : une icône par vue de la barre
    /// latérale (Explorateur, Recherche, Insertion rapide), des raccourcis (Exercices) et, en bas, les Paramètres.
    /// Un clic sur l'icône de la vue déjà affichée replie la barre latérale (et un second clic la rouvre).
    /// </summary>
    public sealed class BarreActivite : Control, IControleTheme
    {
        public sealed class Element
        {
            public string Cle, Glyphe, InfoBulle;
            /// <summary>Placé en bas de la barre (Paramètres).</summary>
            public bool EnBas;
            /// <summary>Élément qui correspond à une vue de la barre latérale (peut être « actif »).</summary>
            public bool EstVue = true;
            internal Rectangle Zone;
        }

        private readonly List<Element> _elements = new List<Element>();
        private readonly ToolTip _bulle = new ToolTip();
        private Theme _theme = Theme.AlgoCraftClair;
        private string _actif;
        private int _survol = -1;

        public event Action<Element> ElementClique;

        public BarreActivite()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Dock = DockStyle.Left;
            Width = 48;
            TabStop = false;
        }

        public IReadOnlyList<Element> Elements => _elements;

        public Element Ajouter(string cle, string glyphe, bool enBas = false, bool estVue = true)
        {
            var e = new Element { Cle = cle, Glyphe = glyphe, EnBas = enBas, EstVue = estVue };
            _elements.Add(e);
            Invalidate();
            return e;
        }

        /// <summary>Vue mise en évidence (barre d'accent à gauche) ; null si la barre latérale est repliée.</summary>
        public string Actif { get => _actif; set { _actif = value; Invalidate(); } }

        private int Case => Width;

        private void Disposer()
        {
            int y = LogicalToDeviceUnits(4);
            foreach (var e in _elements.Where(x => !x.EnBas)) { e.Zone = new Rectangle(0, y, Width, Case); y += Case; }
            int yb = Height - LogicalToDeviceUnits(4);
            foreach (var e in _elements.Where(x => x.EnBas).Reverse()) { yb -= Case; e.Zone = new Rectangle(0, yb, Width, Case); }
        }

        protected override void OnPaint(PaintEventArgs pe)
        {
            var g = pe.Graphics;
            g.Clear(_theme.FondBarre);
            Disposer();
            int ti = LogicalToDeviceUnits(22);
            for (int i = 0; i < _elements.Count; i++)
            {
                var e = _elements[i];
                bool actif = e.EstVue && e.Cle == _actif, survol = i == _survol;
                var c = actif || survol ? _theme.Texte : _theme.TexteSecondaire;
                if (actif)
                    using (var b = new SolidBrush(_theme.Accent)) g.FillRectangle(b, 0, e.Zone.Y + LogicalToDeviceUnits(6), LogicalToDeviceUnits(2), e.Zone.Height - LogicalToDeviceUnits(12));
                g.DrawImage(Icones.Image(e.Glyphe, c, ti), e.Zone.X + (e.Zone.Width - ti) / 2, e.Zone.Y + (e.Zone.Height - ti) / 2, ti, ti);
            }
            using var p = new Pen(_theme.Bordure);
            g.DrawLine(p, Width - 1, 0, Width - 1, Height);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int s = _elements.FindIndex(x => x.Zone.Contains(e.Location));
            if (s == _survol) return;
            _survol = s;
            Cursor = s >= 0 ? Cursors.Hand : Cursors.Default;
            _bulle.SetToolTip(this, s >= 0 ? _elements[s].InfoBulle : null);
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _survol = -1; Invalidate(); }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            var el = _elements.FirstOrDefault(x => x.Zone.Contains(e.Location));
            if (el != null && e.Button == MouseButtons.Left) ElementClique?.Invoke(el);
        }

        public void AppliquerTheme(Theme t) { _theme = t; BackColor = t.FondBarre; Invalidate(); }
    }

    /// <summary>
    /// Version 5.1 — notification discrète en bas à droite de la fenêtre (comme VS Code), à la place des boîtes de
    /// message qui bloquent. Disparaît seule après quelques secondes ; un clic la ferme.
    /// </summary>
    public sealed class Notification : Control
    {
        public enum Genre { Info, Succes, Avertissement, Erreur }

        private readonly Timer _minuterie = new Timer { Interval = 4500 };
        private Genre _genre;
        private readonly Font _police = new Font("Segoe UI", 9.5f);

        private Notification()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            Cursor = Cursors.Hand;
            _minuterie.Tick += (s, e) => Fermer();
        }

        private static Notification _courante;

        /// <summary>Affiche le message dans le coin inférieur droit de <paramref name="fenetre"/> (remplace la notification précédente).</summary>
        public static void Afficher(Form fenetre, string message, Genre genre = Genre.Info)
        {
            if (fenetre == null || fenetre.IsDisposed || string.IsNullOrWhiteSpace(message)) return;
            _courante?.Fermer();
            var n = new Notification { Text = message, _genre = genre };
            int largeurMax = Math.Min(n.LogicalToDeviceUnits(440), Math.Max(n.LogicalToDeviceUnits(200), fenetre.ClientSize.Width - n.LogicalToDeviceUnits(40)));
            var taille = TextRenderer.MeasureText(message, n._police, new Size(largeurMax - n.LogicalToDeviceUnits(64), 0), TextFormatFlags.WordBreak);
            n.Size = new Size(Math.Min(largeurMax, taille.Width + n.LogicalToDeviceUnits(64)), Math.Max(n.LogicalToDeviceUnits(46), taille.Height + n.LogicalToDeviceUnits(26)));
            int bas = fenetre.ClientSize.Height - n.LogicalToDeviceUnits(40);
            n.Location = new Point(fenetre.ClientSize.Width - n.Width - n.LogicalToDeviceUnits(16), bas - n.Height);
            n.Anchor = AnchorStyles.Right | AnchorStyles.Bottom;
            fenetre.Controls.Add(n);
            n.BringToFront();
            n._minuterie.Start();
            _courante = n;
        }

        private void Fermer()
        {
            _minuterie.Stop();
            if (_courante == this) _courante = null;
            Parent?.Controls.Remove(this);
            Dispose();
        }

        protected override void OnClick(EventArgs e) { base.OnClick(e); Fermer(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var t = ThemeManager.Courant;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(t.Fond);
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var b = new SolidBrush(t.FondSaisie)) using (var p = RenduModerne.CheminArrondi(r, LogicalToDeviceUnits(8))) g.FillPath(b, p);
            using (var pen = new Pen(t.Bordure)) using (var p = RenduModerne.CheminArrondi(r, LogicalToDeviceUnits(8))) g.DrawPath(pen, p);
            Color c = _genre switch { Genre.Succes => t.Succes, Genre.Avertissement => t.Avertissement, Genre.Erreur => t.Erreur, _ => t.Accent };
            string glyphe = _genre switch { Genre.Succes => Icones.Reussi, Genre.Avertissement => Icones.Avertissement, Genre.Erreur => Icones.Erreur, _ => Icones.Info };
            int ti = LogicalToDeviceUnits(18);
            g.DrawImage(Icones.Image(glyphe, c, ti), LogicalToDeviceUnits(14), (Height - ti) / 2, ti, ti);
            TextRenderer.DrawText(g, Text, _police, new Rectangle(LogicalToDeviceUnits(42), 0, Width - LogicalToDeviceUnits(52), Height), t.Texte,
                TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { _minuterie.Dispose(); _police.Dispose(); }
            base.Dispose(disposing);
        }
    }

    /// <summary>
    /// Version 5.1 — fil d'Ariane au-dessus de l'éditeur (comme VS Code) : « Fichier.agc › Fonction courante ».
    /// Un clic sur un segment ouvre la liste des symboles du fichier pour y aller directement.
    /// </summary>
    public sealed class FilAriane : Control, IControleTheme
    {
        private Theme _theme = Theme.AlgoCraftClair;
        private readonly Font _police = new Font("Segoe UI", 8.75f);
        private string _fichier = "", _symbole = "";
        private Image _icone;
        private Rectangle _zoneFichier, _zoneSymbole;

        public event Action<Rectangle> SymbolesDemandes;

        public FilAriane()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Dock = DockStyle.Top;
            Height = 22;
            TabStop = false;
        }

        public void Definir(string fichier, Image icone, string symbole)
        {
            if (fichier == _fichier && symbole == _symbole && icone == _icone) return;
            _fichier = fichier ?? ""; _symbole = symbole ?? ""; _icone = icone;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(_theme.EditeurFond);
            int x = LogicalToDeviceUnits(12), ti = LogicalToDeviceUnits(14);
            if (_icone != null) { g.DrawImage(_icone, x, (Height - ti) / 2, ti, ti); x += ti + LogicalToDeviceUnits(5); }
            var tf = TextRenderer.MeasureText(g, _fichier, _police);
            _zoneFichier = new Rectangle(x, 0, tf.Width, Height);
            TextRenderer.DrawText(g, _fichier, _police, _zoneFichier, _theme.TexteSecondaire, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            x += tf.Width;
            if (_symbole.Length > 0)
            {
                int tc = LogicalToDeviceUnits(12);
                g.DrawImage(Icones.Image(Icones.ChevronDroite, _theme.TexteSecondaire, tc), x, (Height - tc) / 2, tc, tc);
                x += tc + LogicalToDeviceUnits(2);
                var ts = TextRenderer.MeasureText(g, _symbole, _police);
                _zoneSymbole = new Rectangle(x, 0, ts.Width, Height);
                TextRenderer.DrawText(g, _symbole, _police, _zoneSymbole, _theme.Texte, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
            else _zoneSymbole = Rectangle.Empty;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Cursor = _zoneSymbole.Contains(e.Location) || _zoneFichier.Contains(e.Location) ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (_zoneSymbole.Contains(e.Location)) SymbolesDemandes?.Invoke(_zoneSymbole);
            else if (_zoneFichier.Contains(e.Location)) SymbolesDemandes?.Invoke(_zoneFichier);
        }

        public void AppliquerTheme(Theme t) { _theme = t; BackColor = t.EditeurFond; Invalidate(); }
    }
}

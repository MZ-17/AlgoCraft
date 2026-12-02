using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Liste d'autocomplétion de l'éditeur, dessinée entièrement par AlgoCraft (version 3.2).
    ///
    /// Elle remplace la liste native de Scintilla, trop limitée (une ligne de texte par proposition, aucune
    /// mise en forme). Chaque ligne montre la nature de la proposition (pastille colorée), son nom avec les
    /// lettres retrouvées mises en valeur, et son type à droite. En bas, un panneau décrit la proposition
    /// choisie : signature, explication et aperçu du modèle de code qui sera inséré.
    ///
    /// La fenêtre ne prend jamais le focus : l'éditeur continue de recevoir la frappe, et c'est lui qui
    /// transmet les touches de navigation (↑ ↓ Pg.préc Pg.suiv Entrée Tab Échap).
    /// </summary>
    internal sealed class ListeAutocompletion : Form
    {
        /// <summary>Une ligne de la liste.</summary>
        public sealed class Element
        {
            public string Libelle;          // texte affiché
            public int[] Positions;         // indices des lettres retrouvées dans Libelle (mises en valeur)
            public string Pastille;         // une à deux lettres dans la pastille
            public Color Couleur;           // couleur de la nature (mot-clé, variable, fonction…)
            public string Droite;           // type ou nature, à droite
            public string Titre;            // première ligne du panneau de description (signature)
            public string Description;      // explication en texte courant
            public string Apercu;           // aperçu du modèle inséré (plusieurs lignes), ou null
            public string Remarque;         // ex. « trouvé par l'alias sqrt »
        }

        public event Action<int> Validation;

        private List<Element> _elements = new List<Element>();
        private int _selection, _premier, _survol = -1;
        private Theme _t = Theme.Clair;
        private bool _anglais;
        private bool _afficherDetail = true;

        private const int LignesVisibles = 8;

        public ListeAutocompletion()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            KeyPreview = false;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get
            {
                const int WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000, CS_DROPSHADOW = 0x00020000;
                var cp = base.CreateParams;
                cp.ExStyle |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
                cp.ClassStyle |= CS_DROPSHADOW;
                return cp;
            }
        }

        // Un clic dans la liste ne doit pas activer la fenêtre : l'éditeur perdrait le focus.
        protected override void WndProc(ref Message m)
        {
            const int WM_MOUSEACTIVATE = 0x21, MA_NOACTIVATE = 3;
            if (m.Msg == WM_MOUSEACTIVATE) { m.Result = (IntPtr)MA_NOACTIVATE; return; }
            base.WndProc(ref m);
        }

        // ── Données ────────────────────────────────────────────────────────

        public int Nombre => _elements.Count;
        public int Selection => _selection;
        public bool AfficherDetail { get => _afficherDetail; set { _afficherDetail = value; Recalculer(); } }

        public void Definir(List<Element> elements, Theme t, bool anglais, int selection = 0)
        {
            _elements = elements ?? new List<Element>();
            _t = t ?? Theme.Clair;
            _anglais = anglais;
            _selection = Math.Max(0, Math.Min(selection, _elements.Count - 1));
            _premier = 0;
            _survol = -1;
            AssurerVisible();
            Recalculer();
            Invalidate();
        }

        public void Deplacer(int delta)
        {
            if (_elements.Count == 0) return;
            int n = _selection + delta;
            if (Math.Abs(delta) == 1) n = (n + _elements.Count) % _elements.Count;   // une ligne : on boucle
            else n = Math.Max(0, Math.Min(_elements.Count - 1, n));                  // une page : on s'arrête aux bords
            if (n == _selection) return;
            _selection = n;
            AssurerVisible();
            Recalculer();
            Invalidate();
        }

        public void PremierOuDernier(bool premier) => Deplacer(premier ? -_elements.Count : _elements.Count);

        private void AssurerVisible()
        {
            if (_selection < _premier) _premier = _selection;
            if (_selection >= _premier + LignesVisibles) _premier = _selection - LignesVisibles + 1;
            _premier = Math.Max(0, Math.Min(_premier, Math.Max(0, _elements.Count - LignesVisibles)));
        }

        // ── Mesures (en pixels, à l'échelle de l'écran) ─────────────────────

        private float Echelle => DeviceDpi / 96f;
        private int E(float x) => (int)Math.Round(x * Echelle);
        private int HauteurLigne => E(26);
        private int LargeurListe => E(440);
        private int HauteurPied => E(24);

        private Font _policeNom, _policeNomGras, _policeTexte, _policePetite, _policePastille, _policeCode;
        private int _dpiPolices;

        private void PreparerPolices()
        {
            if (_policeNom != null && _dpiPolices == DeviceDpi) return;
            LibererPolices();
            _dpiPolices = DeviceDpi;
            string code = EditeurCode.PoliceCode;
            _policeNom = new Font(code, 10f, FontStyle.Regular, GraphicsUnit.Point);
            _policeNomGras = new Font(code, 10f, FontStyle.Bold, GraphicsUnit.Point);
            _policeCode = new Font(code, 9f, FontStyle.Regular, GraphicsUnit.Point);
            _policeTexte = new Font("Segoe UI", 9f, FontStyle.Regular, GraphicsUnit.Point);
            _policePetite = new Font("Segoe UI", 8.25f, FontStyle.Regular, GraphicsUnit.Point);
            _policePastille = new Font("Segoe UI", 7.5f, FontStyle.Bold, GraphicsUnit.Point);
        }

        private void LibererPolices()
        {
            foreach (var f in new[] { _policeNom, _policeNomGras, _policeTexte, _policePetite, _policePastille, _policeCode }) f?.Dispose();
            _policeNom = _policeNomGras = _policeTexte = _policePetite = _policePastille = _policeCode = null;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) LibererPolices();
            base.Dispose(disposing);
        }

        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            base.OnDpiChanged(e);
            Recalculer();
        }

        private const TextFormatFlags Ligne = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
        private const TextFormatFlags Paragraphe = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl;

        private int _hauteurDetail;

        /// <summary>Recalcule la taille de la fenêtre (le panneau de description dépend de la ligne choisie).</summary>
        private void Recalculer()
        {
            PreparerPolices();
            int lignes = Math.Min(LignesVisibles, Math.Max(1, _elements.Count));
            _hauteurDetail = _afficherDetail ? MesurerDetail(Courant) : 0;
            var taille = new Size(LargeurListe, 1 + lignes * HauteurLigne + _hauteurDetail + HauteurPied + 1);
            if (Size != taille) Size = taille;
        }

        private Element Courant => _selection >= 0 && _selection < _elements.Count ? _elements[_selection] : null;

        private int LargeurTexteDetail => LargeurListe - E(16) * 2;

        private int MesurerDetail(Element el)
        {
            if (el == null || (string.IsNullOrEmpty(el.Titre) && string.IsNullOrEmpty(el.Description) && string.IsNullOrEmpty(el.Apercu))) return 0;
            int h = E(12);
            var largeur = new Size(LargeurTexteDetail, int.MaxValue);
            if (!string.IsNullOrEmpty(el.Titre)) h += TextRenderer.MeasureText(el.Titre, _policeCode, largeur, Paragraphe).Height + E(4);
            if (!string.IsNullOrEmpty(el.Description)) h += TextRenderer.MeasureText(el.Description, _policeTexte, largeur, Paragraphe).Height + E(4);
            if (!string.IsNullOrEmpty(el.Remarque)) h += TextRenderer.MeasureText(el.Remarque, _policePetite, largeur, Paragraphe).Height + E(4);
            if (!string.IsNullOrEmpty(el.Apercu)) h += E(8) + LignesApercu(el.Apercu).Length * _policeCode.Height + E(8) + E(4);
            return h + E(8);
        }

        private static string[] LignesApercu(string apercu)
        {
            var l = apercu.Replace("\r\n", "\n").Split('\n');
            if (l.Length > 6) l = l.Take(5).Concat(new[] { "…" }).ToArray();
            return l;
        }

        // ── Placement ──────────────────────────────────────────────────────

        /// <summary>Affiche la liste sous la ligne (ou au-dessus s'il n'y a pas la place). X = début du mot à l'écran.</summary>
        public void Placer(Form proprietaire, Point debutMot, int hauteurLigneEditeur)
        {
            Recalculer();
            var ecran = Screen.FromPoint(debutMot).WorkingArea;
            // Les noms de la liste s'alignent sur le mot tapé dans l'éditeur
            int x = debutMot.X - (E(10) + E(18) + E(10));
            x = Math.Max(ecran.Left, Math.Min(x, ecran.Right - Width));
            int y = debutMot.Y + hauteurLigneEditeur + E(2);
            if (y + Height > ecran.Bottom) y = Math.Max(ecran.Top, debutMot.Y - Height - E(2));
            Location = new Point(x, y);
            if (!Visible)
            {
                if (proprietaire != null && Owner != proprietaire) Owner = proprietaire;
                Show();
            }
            Invalidate();
        }

        public void Masquer() { if (!IsDisposed && Visible) Hide(); }

        // ── Souris ─────────────────────────────────────────────────────────

        private int IndexSous(Point p)
        {
            if (p.Y < 1 || p.Y >= 1 + Math.Min(LignesVisibles, _elements.Count) * HauteurLigne) return -1;
            int i = _premier + (p.Y - 1) / HauteurLigne;
            return i < _elements.Count ? i : -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int i = IndexSous(e.Location);
            if (i != _survol) { _survol = i; Invalidate(); }
            Cursor = i >= 0 ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_survol != -1) { _survol = -1; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            int i = IndexSous(e.Location);
            if (i < 0 || e.Button != MouseButtons.Left) return;
            _selection = i;
            Recalculer();
            Invalidate();
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            int i = IndexSous(e.Location);
            if (i >= 0 && e.Button == MouseButtons.Left) Validation?.Invoke(i);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            int max = Math.Max(0, _elements.Count - LignesVisibles);
            _premier = Math.Max(0, Math.Min(max, _premier - Math.Sign(e.Delta) * 3));
            Invalidate();
        }

        // ── Dessin ─────────────────────────────────────────────────────────

        private static Color Melange(Color a, Color b, float part)
        {
            part = Math.Max(0, Math.Min(1, part));
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * part),
                (int)(a.G + (b.G - a.G) * part),
                (int)(a.B + (b.B - a.B) * part));
        }

        private static GraphicsPath Arrondi(Rectangle r, int rayon)
        {
            var p = new GraphicsPath();
            int d = rayon * 2;
            if (d <= 0) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            PreparerPolices();
            var g = e.Graphics;
            var t = _t;
            Color fond = t.FondBarre;
            Color fondDetail = Melange(t.FondBarre, t.EditeurFond, 0.5f);
            g.Clear(fond);

            int largeur = ClientSize.Width;
            int lignes = Math.Min(LignesVisibles, _elements.Count);
            int y = 1;

            for (int k = 0; k < lignes; k++)
            {
                int i = _premier + k;
                var el = _elements[i];
                var r = new Rectangle(1, y, largeur - 2, HauteurLigne);
                bool choisi = i == _selection;
                if (choisi)
                {
                    using (var b = new SolidBrush(Melange(fond, t.Accent, t.EstSombre ? 0.28f : 0.14f))) g.FillRectangle(b, r);
                    using (var b = new SolidBrush(t.Accent)) g.FillRectangle(b, new Rectangle(1, y, E(3), HauteurLigne));
                }
                else if (i == _survol)
                {
                    using var b = new SolidBrush(t.FondSurvol);
                    g.FillRectangle(b, r);
                }
                DessinerLigne(g, el, r, choisi);
                y += HauteurLigne;
            }

            // Ascenseur discret
            if (_elements.Count > LignesVisibles)
            {
                int hListe = lignes * HauteurLigne;
                int hCurseur = Math.Max(E(16), hListe * LignesVisibles / _elements.Count);
                int yCurseur = 1 + (hListe - hCurseur) * _premier / Math.Max(1, _elements.Count - LignesVisibles);
                using var b = new SolidBrush(Color.FromArgb(t.EstSombre ? 90 : 70, t.TexteSecondaire));
                using var chemin = Arrondi(new Rectangle(largeur - E(6), yCurseur + E(2), E(3), hCurseur - E(4)), E(1));
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.FillPath(b, chemin);
                g.SmoothingMode = SmoothingMode.None;
            }

            // Panneau de description
            if (_hauteurDetail > 0 && Courant != null)
            {
                var zone = new Rectangle(1, y, largeur - 2, _hauteurDetail);
                using (var b = new SolidBrush(fondDetail)) g.FillRectangle(b, zone);
                using (var p = new Pen(t.Bordure)) g.DrawLine(p, 1, y, largeur - 2, y);
                DessinerDetail(g, Courant, zone);
                y += _hauteurDetail;
            }

            // Pied : raccourcis et position
            var pied = new Rectangle(1, y, largeur - 2, HauteurPied);
            using (var b = new SolidBrush(fondDetail)) g.FillRectangle(b, pied);
            using (var p = new Pen(t.Bordure)) g.DrawLine(p, 1, y, largeur - 2, y);
            string aide = _anglais ? "↑↓ choose   Enter / Tab insert   Esc close   Ctrl+Space details"
                                   : "↑↓ choisir   Entrée / Tab insérer   Échap fermer   Ctrl+Espace détails";
            string compte = _elements.Count == 0 ? "" : $"{_selection + 1} / {_elements.Count}";
            var rAide = new Rectangle(pied.X + E(10), pied.Y, pied.Width - E(20), pied.Height);
            TextRenderer.DrawText(g, aide, _policePetite, rAide, t.TexteSecondaire, Ligne | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, compte, _policePetite, rAide, t.TexteSecondaire, Ligne | TextFormatFlags.VerticalCenter | TextFormatFlags.Right);

            // Bordure
            using (var p = new Pen(t.EstSombre ? Melange(t.Bordure, t.Texte, 0.15f) : t.Bordure))
                g.DrawRectangle(p, 0, 0, largeur - 1, ClientSize.Height - 1);
        }

        private void DessinerLigne(Graphics g, Element el, Rectangle r, bool choisi)
        {
            var t = _t;
            // Pastille de nature
            int taille = E(18);
            var rp = new Rectangle(r.X + E(10), r.Y + (r.Height - taille) / 2, taille, taille);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var chemin = Arrondi(rp, E(4)))
            using (var b = new SolidBrush(Color.FromArgb(t.EstSombre ? 60 : 34, el.Couleur)))
            {
                g.FillPath(b, chemin);
            }
            g.SmoothingMode = SmoothingMode.None;
            TextRenderer.DrawText(g, el.Pastille ?? "", _policePastille, rp, el.Couleur,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

            // Texte de droite (type, nature), mesuré d'abord pour laisser la place au nom
            int xNom = rp.Right + E(10);
            int finDroite = r.Right - E(14);
            int largeurDroite = 0;
            if (!string.IsNullOrEmpty(el.Droite))
            {
                largeurDroite = Math.Min(E(150), TextRenderer.MeasureText(g, el.Droite, _policePetite, Size.Empty, Ligne).Width);
                var rd = new Rectangle(finDroite - largeurDroite, r.Y, largeurDroite, r.Height);
                TextRenderer.DrawText(g, el.Droite, _policePetite, rd, t.TexteSecondaire, Ligne | TextFormatFlags.VerticalCenter | TextFormatFlags.Right | TextFormatFlags.EndEllipsis);
            }
            int limite = finDroite - largeurDroite - E(12);

            // Nom : les lettres retrouvées sont en gras et en couleur d'accent
            string texte = el.Libelle ?? "";
            var marques = new HashSet<int>(el.Positions ?? Array.Empty<int>());
            int hNom = TextRenderer.MeasureText(g, "Ag", _policeNom, Size.Empty, Ligne).Height;
            int yNom = r.Y + (r.Height - hNom) / 2;
            int x = xNom;
            int debut = 0;
            Color normal = t.Texte;
            Color accent = t.EstSombre ? Melange(t.Accent, Color.White, 0.25f) : t.Accent;
            while (debut < texte.Length && x < limite)
            {
                bool marque = marques.Contains(debut);
                int fin = debut + 1;
                while (fin < texte.Length && marques.Contains(fin) == marque) fin++;
                string morceau = texte.Substring(debut, fin - debut);
                var police = marque ? _policeNomGras : _policeNom;
                int l = TextRenderer.MeasureText(g, morceau, police, Size.Empty, Ligne).Width;
                var rm = new Rectangle(x, yNom, Math.Max(0, Math.Min(l, limite - x)), hNom);
                TextRenderer.DrawText(g, morceau, police, rm, marque ? accent : normal, Ligne | TextFormatFlags.EndEllipsis);
                x += l;
                debut = fin;
            }
        }

        private void DessinerDetail(Graphics g, Element el, Rectangle zone)
        {
            var t = _t;
            int x = zone.X + E(16) - 1;
            int y = zone.Y + E(12);
            int largeur = LargeurTexteDetail;
            void Texte(string s, Font f, Color c)
            {
                if (string.IsNullOrEmpty(s)) return;
                var taille = TextRenderer.MeasureText(g, s, f, new Size(largeur, int.MaxValue), Paragraphe);
                TextRenderer.DrawText(g, s, f, new Rectangle(x, y, largeur, taille.Height), c, Paragraphe);
                y += taille.Height + E(4);
            }
            Texte(el.Titre, _policeCode, t.Texte);
            Texte(el.Description, _policeTexte, t.TexteSecondaire);
            Texte(el.Remarque, _policePetite, t.Accent);

            if (!string.IsNullOrEmpty(el.Apercu))
            {
                y += E(4);
                var lignes = LignesApercu(el.Apercu);
                int h = lignes.Length * _policeCode.Height + E(8);
                var r = new Rectangle(x, y, largeur, h);
                using (var b = new SolidBrush(t.EditeurFond)) g.FillRectangle(b, r);
                using (var p = new Pen(t.Bordure)) g.DrawRectangle(p, r.X, r.Y, r.Width - 1, r.Height - 1);
                int yl = y + E(4);
                foreach (var l in lignes)
                {
                    TextRenderer.DrawText(g, l, _policeCode, new Rectangle(x + E(8), yl, largeur - E(16), _policeCode.Height), t.EditeurTexte, Ligne | TextFormatFlags.EndEllipsis);
                    yl += _policeCode.Height;
                }
            }
        }
    }
}

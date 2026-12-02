using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using AlgoCraft.Core.Semantique;
using AlgoCraft.Core.Syntaxe;
using AlgoCraft.Core.Outils;
using Forme = AlgoCraft.Core.Outils.Organigramme.Forme;
using Role = AlgoCraft.Core.Outils.Organigramme.Role;
using Primitive = AlgoCraft.Core.Outils.Organigramme.Primitive;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Algorigramme affiché par <see cref="VueAlgorigramme"/> et exporté en SVG. La construction (formes, liaisons,
    /// mise en page) est dans AlgoCraft.Core (<see cref="Organigramme"/>), partagée avec la version macOS ;
    /// cette classe ajoute la mesure du texte WinForms, le dessin GDI et l'export SVG.
    /// </summary>
    public sealed class Algorigramme
    {
        internal static readonly Font PoliceNoeud = new Font("Segoe UI", 9.5f);
        internal static readonly Font PoliceEtiquette = new Font("Segoe UI Semibold", 8f);

        private readonly Organigramme _modele;
        private Algorigramme(Organigramme modele) { _modele = modele; }

        public string Titre => _modele.Titre;
        public List<Primitive> Primitives => _modele.Primitives;
        public RectangleF Limites => _modele.Limites;

        private static void ConfigurerMesure()
        {
            Organigramme.MesurerTexte = s => TextRenderer.MeasureText(s ?? "", PoliceNoeud).Width;
            Organigramme.HauteurLigneTexte = PoliceNoeud.Height + 1;
        }

        /// <summary>Diagramme du programme principal.</summary>
        public static Algorigramme DuProgramme(Programme p, bool anglais) { ConfigurerMesure(); return new Algorigramme(Organigramme.DuProgramme(p, anglais)); }

        /// <summary>Diagramme d'une fonction ou d'une procédure.</summary>
        public static Algorigramme DeLaRoutine(Routine r, bool anglais) { ConfigurerMesure(); return new Algorigramme(Organigramme.DeLaRoutine(r, anglais)); }

        // ══════════════════════════════════════════════════════════════════
        // Couleurs et dessin
        // ══════════════════════════════════════════════════════════════════

        public static Color Couleur(Role r, Theme t) => r switch
        {
            Role.Terminal => t.Accent,
            Role.Traitement => t.Info,
            Role.EntreeSortie => t.SyntaxeFonction,
            Role.Decision => t.SyntaxeControle,
            Role.Boucle => t.SyntaxeType,
            Role.Appel => t.SyntaxeStructure,
            Role.Retour => t.Accent,
            Role.Oui => t.Succes,
            Role.Non => t.Erreur,
            _ => t.TexteSecondaire
        };

        private static Color Melanger(Color a, Color b, float k) =>
            Color.FromArgb((int)(a.R + (b.R - a.R) * k), (int)(a.G + (b.G - a.G) * k), (int)(a.B + (b.B - a.B) * k));

        internal static GraphicsPath Contour(Forme f, RectangleF r)
        {
            var p = new GraphicsPath();
            switch (f)
            {
                case Forme.Terminal:
                case Forme.Retour:
                    float d = r.Height;
                    p.AddArc(r.X, r.Y, d, d, 90, 180);
                    p.AddArc(r.Right - d, r.Y, d, d, 270, 180);
                    p.CloseFigure();
                    break;
                case Forme.Decision:
                    p.AddPolygon(new[] { new PointF(r.X + r.Width / 2, r.Y), new PointF(r.Right, r.Y + r.Height / 2), new PointF(r.X + r.Width / 2, r.Bottom), new PointF(r.X, r.Y + r.Height / 2) });
                    break;
                case Forme.EntreeSortie:
                    float k = 14;
                    p.AddPolygon(new[] { new PointF(r.X + k, r.Y), new PointF(r.Right, r.Y), new PointF(r.Right - k, r.Bottom), new PointF(r.X, r.Bottom) });
                    break;
                case Forme.Preparation:
                    float h = 16;
                    p.AddPolygon(new[] { new PointF(r.X + h, r.Y), new PointF(r.Right - h, r.Y), new PointF(r.Right, r.Y + r.Height / 2), new PointF(r.Right - h, r.Bottom), new PointF(r.X + h, r.Bottom), new PointF(r.X, r.Y + r.Height / 2) });
                    break;
                default:
                    float rr = 7, dd = rr * 2;
                    p.AddArc(r.X, r.Y, dd, dd, 180, 90); p.AddArc(r.Right - dd, r.Y, dd, dd, 270, 90);
                    p.AddArc(r.Right - dd, r.Bottom - dd, dd, dd, 0, 90); p.AddArc(r.X, r.Bottom - dd, dd, dd, 90, 90);
                    p.CloseFigure();
                    break;
            }
            return p;
        }

        /// <summary>Dessine le diagramme (coordonnées du diagramme ; la transformation est déjà appliquée).</summary>
        public void Dessiner(Graphics g, Theme t)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

            // Liaisons d'abord (sous les formes)
            foreach (var p in Primitives.Where(p => p.Points != null))
            {
                Color c = p.Role == Role.Boucle ? Melanger(t.TexteSecondaire, Couleur(Role.Boucle, t), 0.6f) : t.TexteSecondaire;
                using var stylo = new Pen(c, 1.6f) { LineJoin = LineJoin.Round };
                if (p.Fleche)
                    stylo.CustomEndCap = new AdjustableArrowCap(4.5f, 5.5f, true);
                g.DrawLines(stylo, p.Points);
            }
            foreach (var p in Primitives.Where(p => p.Jonction))
                using (var b = new SolidBrush(t.TexteSecondaire)) g.FillEllipse(b, p.Cadre.X - 3.5f, p.Cadre.Y - 3.5f, 7, 7);

            // Formes
            foreach (var p in Primitives.Where(p => p.Forme.HasValue))
            {
                Color c = Couleur(p.Role, t);
                Color fond = Melanger(t.Fond, c, t.EstSombre ? 0.20f : 0.10f);
                using var chemin = Contour(p.Forme.Value, p.Cadre);
                using (var ombre = (GraphicsPath)chemin.Clone())
                {
                    using var m = new Matrix(); m.Translate(0, 2.5f); ombre.Transform(m);
                    using var bo = new SolidBrush(Color.FromArgb(t.EstSombre ? 70 : 28, 0, 0, 0));
                    g.FillPath(bo, ombre);
                }
                using (var b = new SolidBrush(fond)) g.FillPath(b, chemin);
                using (var stylo = new Pen(c, p.Role == Role.Terminal || p.Role == Role.Retour ? 2f : 1.6f)) g.DrawPath(stylo, chemin);
                if (p.Forme == Forme.Appel)
                    using (var stylo = new Pen(c, 1.2f))
                    {
                        g.DrawLine(stylo, p.Cadre.X + 9, p.Cadre.Y + 1, p.Cadre.X + 9, p.Cadre.Bottom - 1);
                        g.DrawLine(stylo, p.Cadre.Right - 9, p.Cadre.Y + 1, p.Cadre.Right - 9, p.Cadre.Bottom - 1);
                    }
                using var police = p.Role == Role.Terminal ? new Font(PoliceNoeud, FontStyle.Bold) : (Font)PoliceNoeud.Clone();
                using var bt = new SolidBrush(t.Texte);
                g.DrawString(string.Join("\n", p.Lignes), police, bt, p.Cadre, fmt);
            }

            // Étiquettes Oui / Non
            foreach (var p in Primitives.Where(p => p.Etiquette != null))
                using (var b = new SolidBrush(Couleur(p.Role, t)))
                    g.DrawString(p.Etiquette, PoliceEtiquette, b, p.Cadre.Location);
        }

        // ══════════════════════════════════════════════════════════════════
        // Export SVG
        // ══════════════════════════════════════════════════════════════════

        private static string Hex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";
        private static string F(float v) => v.ToString("0.##", CultureInfo.InvariantCulture);
        private static string Xml(string s) => (s ?? "").Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");

        public string VersSvg(Theme t)
        {
            var r = Limites;
            var sb = new StringBuilder();
            sb.AppendLine($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{F(r.Width)}\" height=\"{F(r.Height)}\" viewBox=\"{F(r.X)} {F(r.Y)} {F(r.Width)} {F(r.Height)}\" font-family=\"Segoe UI, Arial, sans-serif\" font-size=\"12.5\">");
            sb.AppendLine($"<title>{Xml(Titre)}</title>");
            sb.AppendLine($"<defs><marker id=\"f\" markerWidth=\"10\" markerHeight=\"10\" refX=\"8\" refY=\"4\" orient=\"auto\"><path d=\"M0,0 L9,4 L0,8 z\" fill=\"{Hex(t.TexteSecondaire)}\"/></marker></defs>");
            sb.AppendLine($"<rect x=\"{F(r.X)}\" y=\"{F(r.Y)}\" width=\"{F(r.Width)}\" height=\"{F(r.Height)}\" fill=\"{Hex(t.Fond)}\"/>");
            foreach (var p in Primitives.Where(p => p.Points != null))
                sb.AppendLine($"<polyline points=\"{string.Join(" ", p.Points.Select(pt => F(pt.X) + "," + F(pt.Y)))}\" fill=\"none\" stroke=\"{Hex(t.TexteSecondaire)}\" stroke-width=\"1.6\" stroke-linejoin=\"round\"{(p.Fleche ? " marker-end=\"url(#f)\"" : "")}/>");
            foreach (var p in Primitives.Where(p => p.Jonction))
                sb.AppendLine($"<circle cx=\"{F(p.Cadre.X)}\" cy=\"{F(p.Cadre.Y)}\" r=\"3.5\" fill=\"{Hex(t.TexteSecondaire)}\"/>");
            foreach (var p in Primitives.Where(p => p.Forme.HasValue))
            {
                Color c = Couleur(p.Role, t);
                Color fond = Melanger(t.Fond, c, t.EstSombre ? 0.20f : 0.10f);
                var q = p.Cadre;
                string forme = p.Forme switch
                {
                    Forme.Terminal or Forme.Retour => $"<rect x=\"{F(q.X)}\" y=\"{F(q.Y)}\" width=\"{F(q.Width)}\" height=\"{F(q.Height)}\" rx=\"{F(q.Height / 2)}\"",
                    Forme.Decision => $"<polygon points=\"{F(q.X + q.Width / 2)},{F(q.Y)} {F(q.Right)},{F(q.Y + q.Height / 2)} {F(q.X + q.Width / 2)},{F(q.Bottom)} {F(q.X)},{F(q.Y + q.Height / 2)}\"",
                    Forme.EntreeSortie => $"<polygon points=\"{F(q.X + 14)},{F(q.Y)} {F(q.Right)},{F(q.Y)} {F(q.Right - 14)},{F(q.Bottom)} {F(q.X)},{F(q.Bottom)}\"",
                    Forme.Preparation => $"<polygon points=\"{F(q.X + 16)},{F(q.Y)} {F(q.Right - 16)},{F(q.Y)} {F(q.Right)},{F(q.Y + q.Height / 2)} {F(q.Right - 16)},{F(q.Bottom)} {F(q.X + 16)},{F(q.Bottom)} {F(q.X)},{F(q.Y + q.Height / 2)}\"",
                    _ => $"<rect x=\"{F(q.X)}\" y=\"{F(q.Y)}\" width=\"{F(q.Width)}\" height=\"{F(q.Height)}\" rx=\"7\"",
                };
                sb.AppendLine($"{forme} fill=\"{Hex(fond)}\" stroke=\"{Hex(c)}\" stroke-width=\"1.6\"/>");
                if (p.Forme == Forme.Appel)
                    sb.AppendLine($"<path d=\"M{F(q.X + 9)},{F(q.Y)} V{F(q.Bottom)} M{F(q.Right - 9)},{F(q.Y)} V{F(q.Bottom)}\" stroke=\"{Hex(c)}\" stroke-width=\"1.2\"/>");
                float lh = 16, y0 = q.Y + q.Height / 2 - (p.Lignes.Length - 1) * lh / 2 + 4.5f;
                for (int i = 0; i < p.Lignes.Length; i++)
                    sb.AppendLine($"<text x=\"{F(q.X + q.Width / 2)}\" y=\"{F(y0 + i * lh)}\" text-anchor=\"middle\" fill=\"{Hex(t.Texte)}\"{(p.Role == Role.Terminal ? " font-weight=\"bold\"" : "")}>{Xml(p.Lignes[i])}</text>");
            }
            foreach (var p in Primitives.Where(p => p.Etiquette != null))
                sb.AppendLine($"<text x=\"{F(p.Cadre.X)}\" y=\"{F(p.Cadre.Y + 10)}\" font-size=\"10.5\" font-weight=\"600\" fill=\"{Hex(Couleur(p.Role, t))}\">{Xml(p.Etiquette)}</text>");
            sb.AppendLine("</svg>");
            return sb.ToString();
        }
    }

    /// <summary>
    /// Surface d'affichage d'un algorigramme : zoom (Ctrl+molette, boutons), défilement (molette, Maj+molette),
    /// déplacement à la souris (glisser), ajustement automatique à la fenêtre, fond quadrillé discret.
    /// </summary>
    public sealed class VueAlgorigramme : Control, IControleTheme
    {
        private Algorigramme _diagramme;
        private float _echelle = 1f;
        private PointF _decalage = new PointF(0, 0);
        private Point? _glisser;
        private Theme _theme = Theme.Clair;
        private string _message;

        public event EventHandler EchelleChange;
        /// <summary>Version 5 : double-clic sur une forme → numéro de la ligne correspondante du pseudo-code.</summary>
        public event Action<int> LigneChoisie;

        public VueAlgorigramme()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.UserPaint | ControlStyles.Selectable, true);
            Cursor = Cursors.Hand;
            AppliquerTheme(ThemeManager.Courant);
        }

        public Algorigramme Diagramme => _diagramme;
        public float Echelle => _echelle;

        public void Afficher(Algorigramme d)
        {
            _diagramme = d; _message = null;
            Ajuster();
        }

        /// <summary>Affiche un message à la place du diagramme (algorithme qui contient des erreurs…).</summary>
        public void AfficherMessage(string message)
        {
            _diagramme = null; _message = message; Invalidate();
        }

        public void Zoomer(float facteur, Point? centre = null)
        {
            var c = centre ?? new Point(Width / 2, Height / 2);
            float ancienne = _echelle;
            _echelle = Math.Max(0.15f, Math.Min(4f, _echelle * facteur));
            // Le point sous la souris reste fixe
            _decalage = new PointF(c.X - (c.X - _decalage.X) * _echelle / ancienne, c.Y - (c.Y - _decalage.Y) * _echelle / ancienne);
            Invalidate();
            EchelleChange?.Invoke(this, EventArgs.Empty);
        }

        public void DefinirEchelle(float e) => Zoomer(e / _echelle);

        /// <summary>Ajuste le zoom pour voir tout le diagramme en largeur (100 % maximum).</summary>
        public void Ajuster()
        {
            if (_diagramme == null || Width <= 0) { Invalidate(); return; }
            var r = _diagramme.Limites;
            _echelle = Math.Max(0.2f, Math.Min(1.15f, Math.Min((Width - 20) / r.Width, 1.15f)));
            if (r.Height * _echelle < Height) _echelle = Math.Min(1.15f, Math.Min((Width - 20) / r.Width, (Height - 20) / r.Height));
            _echelle = Math.Max(0.2f, _echelle);
            _decalage = new PointF((Width - r.Width * _echelle) / 2 - r.X * _echelle, 10 - r.Y * _echelle);
            Invalidate();
            EchelleChange?.Invoke(this, EventArgs.Empty);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(_theme.Fond);
            // Quadrillage de points
            using (var b = new SolidBrush(Color.FromArgb(_theme.EstSombre ? 40 : 55, _theme.TexteSecondaire)))
            {
                float pas = 24 * _echelle;
                if (pas >= 8)
                {
                    float x0 = _decalage.X % pas, y0 = _decalage.Y % pas;
                    for (float x = x0; x < Width; x += pas)
                        for (float y = y0; y < Height; y += pas)
                            g.FillRectangle(b, x, y, 1.4f, 1.4f);
                }
            }
            if (_diagramme == null)
            {
                if (!string.IsNullOrEmpty(_message))
                    TextRenderer.DrawText(g, _message, new Font("Segoe UI", 10.5f), ClientRectangle, _theme.TexteSecondaire,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                return;
            }
            var etat = g.Save();
            g.TranslateTransform(_decalage.X, _decalage.Y);
            g.ScaleTransform(_echelle, _echelle);
            _diagramme.Dessiner(g, _theme);
            g.Restore(etat);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if ((ModifierKeys & Keys.Control) != 0) Zoomer(e.Delta > 0 ? 1.12f : 1 / 1.12f, e.Location);
            else if ((ModifierKeys & Keys.Shift) != 0) { _decalage.X += e.Delta * 0.6f; Invalidate(); }
            else { _decalage.Y += e.Delta * 0.6f; Invalidate(); }
            base.OnMouseWheel(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            if (e.Button == MouseButtons.Left || e.Button == MouseButtons.Middle) { _glisser = e.Location; Cursor = Cursors.SizeAll; }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_glisser is Point p)
            {
                _decalage = new PointF(_decalage.X + e.X - p.X, _decalage.Y + e.Y - p.Y);
                _glisser = e.Location;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _glisser = null; Cursor = Cursors.Hand;
            base.OnMouseUp(e);
        }

        /// <summary>Forme sous le point de l'écran (ou null).</summary>
        private Primitive FormeA(Point ecran)
        {
            if (_diagramme == null) return null;
            var p = new PointF((ecran.X - _decalage.X) / _echelle, (ecran.Y - _decalage.Y) / _echelle);
            return _diagramme.Primitives.LastOrDefault(x => x.Forme != null && x.Ligne > 0 && x.Cadre.Contains(p));
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            var f = FormeA(e.Location);
            if (f != null) LigneChoisie?.Invoke(f.Ligne);
        }

        protected override bool IsInputKey(Keys keyData) =>
            keyData == Keys.Up || keyData == Keys.Down || keyData == Keys.Left || keyData == Keys.Right || base.IsInputKey(keyData);

        protected override void OnKeyDown(KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Up: _decalage.Y += 40; break;
                case Keys.Down: _decalage.Y -= 40; break;
                case Keys.Left: _decalage.X += 40; break;
                case Keys.Right: _decalage.X -= 40; break;
                case Keys.Add: case Keys.Oemplus: Zoomer(1.12f); return;
                case Keys.Subtract: case Keys.OemMinus: Zoomer(1 / 1.12f); return;
                default: base.OnKeyDown(e); return;
            }
            Invalidate();
        }

        /// <summary>Image du diagramme entier (export PNG, copie).</summary>
        public Bitmap Image(float echelle = 2f)
        {
            if (_diagramme == null) return null;
            var r = _diagramme.Limites;
            int w = (int)Math.Ceiling(r.Width * echelle), h = (int)Math.Ceiling(r.Height * echelle);
            var bmp = new Bitmap(Math.Max(1, w), Math.Max(1, h));
            using var g = Graphics.FromImage(bmp);
            g.Clear(_theme.Fond);
            g.ScaleTransform(echelle, echelle);
            g.TranslateTransform(-r.X, -r.Y);
            _diagramme.Dessiner(g, _theme);
            return bmp;
        }

        public void AppliquerTheme(Theme t)
        {
            _theme = t;
            BackColor = t.Fond;
            Invalidate();
        }
    }
}

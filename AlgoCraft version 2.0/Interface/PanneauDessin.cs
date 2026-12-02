using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using AlgoCraft.Core.Execution;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Onglet « Graphique » (version 4.12) : repère où s'affichent les points et segments tracés par l'algorithme
    /// (TracerPoint, TracerSegment, EffacerDessin — comme l'onglet « Dessiner dans un repère » d'AlgoBox).
    /// Le repère s'adapte tout seul aux éléments tracés ; les couleurs se donnent par leur nom (« rouge », "blue"…).
    /// Les tracés arrivent du fil d'exécution : l'ajout est protégé et l'affichage regroupé.
    /// </summary>
    public sealed class PanneauDessin : Control, IControleTheme
    {
        private readonly List<Trace> _traces = new List<Trace>();
        private readonly object _verrou = new object();
        private bool _redessinPrevu;
        private Theme _theme = ThemeManager.Courant;
        private readonly Font _police = new Font("Segoe UI", 8.5f);
        private readonly Font _policeVide = new Font("Segoe UI", 10f);

        /// <summary>Texte affiché quand rien n'est tracé.</summary>
        public string TexteVide { get; set; } = "";

        /// <summary>Nombre d'éléments tracés.</summary>
        public int Nombre { get { lock (_verrou) return _traces.Count; } }

        public PanneauDessin()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Dock = DockStyle.Fill;
        }

        /// <summary>Ajoute un tracé (appelable depuis n'importe quel fil).</summary>
        public void Ajouter(Trace t)
        {
            if (t == null) return;
            lock (_verrou)
            {
                if (t.Genre == Trace.Forme.Effacer) _traces.Clear();
                else if (_traces.Count < 200_000) _traces.Add(t);
                if (_redessinPrevu) return;
                _redessinPrevu = true;
            }
            DemanderRedessin();
        }

        public void Vider()
        {
            lock (_verrou) _traces.Clear();
            DemanderRedessin();
        }

        private void DemanderRedessin()
        {
            void Faire() { lock (_verrou) _redessinPrevu = false; Invalidate(); }
            if (!IsHandleCreated) { lock (_verrou) _redessinPrevu = false; return; }
            if (InvokeRequired) { try { BeginInvoke((Action)Faire); } catch (InvalidOperationException) { } }
            else Faire();
        }

        /// <summary>Couleur d'après son nom, en français ou en anglais (sinon la couleur d'accent du thème).</summary>
        private Color Couleur(string nom)
        {
            switch (AlgoCraft.Core.Lexique.AnalyseurLexical.Normaliser((nom ?? "").Trim()))
            {
                case "rouge": case "red": return Color.FromArgb(220, 50, 47);
                case "bleu": case "blue": return Color.FromArgb(38, 110, 210);
                case "vert": case "green": return Color.FromArgb(40, 160, 70);
                case "noir": case "black": return _theme.EstSombre ? Color.Gainsboro : Color.Black;
                case "blanc": case "white": return Color.White;
                case "orange": return Color.FromArgb(240, 140, 20);
                case "jaune": case "yellow": return Color.FromArgb(220, 190, 0);
                case "violet": case "purple": return Color.FromArgb(140, 70, 190);
                case "rose": case "pink": return Color.FromArgb(230, 90, 160);
                case "gris": case "gray": case "grey": return Color.Gray;
                case "marron": case "brun": case "brown": return Color.FromArgb(140, 90, 50);
                case "cyan": return Color.FromArgb(0, 170, 190);
                default:
                    if (!string.IsNullOrWhiteSpace(nom))
                    {
                        var c = Color.FromName(nom.Trim());
                        if (c.IsKnownColor) return c;
                    }
                    return _theme.Accent;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(_theme.Fond);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Trace[] traces;
            lock (_verrou) traces = _traces.ToArray();
            if (traces.Length == 0)
            {
                TextRenderer.DrawText(g, TexteVide, _policeVide, ClientRectangle, _theme.TexteSecondaire,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                return;
            }

            // Bornes du repère : tous les points tracés, l'origine si elle est proche, et une marge
            var xs = traces.SelectMany(t => t.Genre == Trace.Forme.Segment ? new[] { t.X1, t.X2 } : new[] { t.X1 }).Where(v => !double.IsNaN(v) && !double.IsInfinity(v)).ToList();
            var ys = traces.SelectMany(t => t.Genre == Trace.Forme.Segment ? new[] { t.Y1, t.Y2 } : new[] { t.Y1 }).Where(v => !double.IsNaN(v) && !double.IsInfinity(v)).ToList();
            if (xs.Count == 0 || ys.Count == 0) return;
            double xmin = xs.Min(), xmax = xs.Max(), ymin = ys.Min(), ymax = ys.Max();
            Inclure0(ref xmin, ref xmax); Inclure0(ref ymin, ref ymax);
            Elargir(ref xmin, ref xmax); Elargir(ref ymin, ref ymax);

            var zone = new Rectangle(48, 12, Math.Max(10, Width - 64), Math.Max(10, Height - 40));
            float X(double v) => (float)(zone.Left + (v - xmin) / (xmax - xmin) * zone.Width);
            float Y(double v) => (float)(zone.Bottom - (v - ymin) / (ymax - ymin) * zone.Height);

            // Quadrillage et graduations
            using (var grille = new Pen(Color.FromArgb(_theme.EstSombre ? 40 : 28, _theme.Texte)))
            using (var axes = new Pen(Color.FromArgb(150, _theme.TexteSecondaire), 1.2f))
            {
                foreach (double v in Graduations(xmin, xmax))
                {
                    float x = X(v);
                    g.DrawLine(grille, x, zone.Top, x, zone.Bottom);
                    TextRenderer.DrawText(g, Format(v), _police, new Point((int)x - 20, zone.Bottom + 4), _theme.TexteSecondaire);
                }
                foreach (double v in Graduations(ymin, ymax))
                {
                    float y = Y(v);
                    g.DrawLine(grille, zone.Left, y, zone.Right, y);
                    var t = TextRenderer.MeasureText(Format(v), _police);
                    TextRenderer.DrawText(g, Format(v), _police, new Point(zone.Left - t.Width - 4, (int)y - t.Height / 2), _theme.TexteSecondaire);
                }
                if (xmin <= 0 && 0 <= xmax) g.DrawLine(axes, X(0), zone.Top, X(0), zone.Bottom);
                if (ymin <= 0 && 0 <= ymax) g.DrawLine(axes, zone.Left, Y(0), zone.Right, Y(0));
                g.DrawRectangle(axes, zone);
            }

            // Tracés
            foreach (var t in traces)
            {
                var c = Couleur(t.Couleur);
                if (t.Genre == Trace.Forme.Segment)
                    using (var p = new Pen(c, 2f)) g.DrawLine(p, X(t.X1), Y(t.Y1), X(t.X2), Y(t.Y2));
                else
                    using (var b = new SolidBrush(c)) g.FillEllipse(b, X(t.X1) - 3.5f, Y(t.Y1) - 3.5f, 7, 7);
            }
        }

        private static void Inclure0(ref double min, ref double max)
        {
            double etendue = Math.Max(max - min, Math.Max(Math.Abs(max), Math.Abs(min)));
            if (min > 0 && min < etendue * 0.5) min = 0;
            if (max < 0 && -max < etendue * 0.5) max = 0;
        }

        private static void Elargir(ref double min, ref double max)
        {
            if (max - min < 1e-12) { min -= 1; max += 1; return; }
            double m = (max - min) * 0.06;
            min -= m; max += m;
        }

        /// <summary>Graduations « rondes » (1, 2, 5 × 10ⁿ) entre deux bornes.</summary>
        private static IEnumerable<double> Graduations(double min, double max)
        {
            double brut = (max - min) / 8;
            double p = Math.Pow(10, Math.Floor(Math.Log10(brut)));
            double pas = brut / p < 2 ? p : brut / p < 5 ? 2 * p : 5 * p;
            for (double v = Math.Ceiling(min / pas) * pas; v <= max + pas * 1e-9; v += pas)
                yield return Math.Abs(v) < pas * 1e-9 ? 0 : v;
        }

        private static string Format(double v) => v.ToString(Math.Abs(v) >= 1e5 || (Math.Abs(v) < 1e-3 && v != 0) ? "0.##E+0" : "0.###", CultureInfo.InvariantCulture);

        public void AppliquerTheme(Theme theme)
        {
            _theme = theme ?? Theme.Clair;
            BackColor = _theme.Fond;
            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { _police.Dispose(); _policeVide.Dispose(); }
            base.Dispose(disposing);
        }
    }
}

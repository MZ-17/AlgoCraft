using System;
using System.Collections.Generic;
using System.Linq;
using AlgoCraft.Core.Execution;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace AlgoCraft.Mac
{
    /// <summary>
    /// Onglet « Graphique » : repère où s'affichent TracerPoint et TracerSegment.
    /// L'échelle s'adapte aux points tracés (avec les axes quand l'origine est visible).
    /// </summary>
    public sealed class PanneauDessin : Control
    {
        private readonly List<Trace> _traces = new List<Trace>();
        public Palette Couleurs = Palette.Claire;

        public void Ajouter(Trace t)
        {
            if (t.Genre == Trace.Forme.Effacer) _traces.Clear();
            else _traces.Add(t);
            InvalidateVisual();
        }

        public void Effacer() { _traces.Clear(); InvalidateVisual(); }

        private static IBrush Pinceau(string couleur, Palette p)
        {
            if (!string.IsNullOrWhiteSpace(couleur))
            {
                try { return new SolidColorBrush(Color.Parse(couleur.Trim())); } catch (Exception) { /* couleur inconnue */ }
                switch (couleur.Trim().ToLowerInvariant())
                {
                    case "rouge": return Brushes.Red;
                    case "vert": return Brushes.Green;
                    case "bleu": return Brushes.Blue;
                    case "noir": return Brushes.Black;
                    case "jaune": return Brushes.Gold;
                    case "orange": return Brushes.Orange;
                    case "violet": return Brushes.Purple;
                    case "gris": return Brushes.Gray;
                }
            }
            return new SolidColorBrush(p.Accent);
        }

        public override void Render(DrawingContext dc)
        {
            var p = Couleurs;
            var zone = new Rect(Bounds.Size);
            dc.FillRectangle(new SolidColorBrush(p.EditeurFond), zone);
            if (zone.Width < 20 || zone.Height < 20) return;

            double minX = -10, maxX = 10, minY = -10, maxY = 10;
            if (_traces.Count > 0)
            {
                var xs = _traces.SelectMany(t => t.Genre == Trace.Forme.Segment ? new[] { t.X1, t.X2 } : new[] { t.X1 }).ToList();
                var ys = _traces.SelectMany(t => t.Genre == Trace.Forme.Segment ? new[] { t.Y1, t.Y2 } : new[] { t.Y1 }).ToList();
                minX = Math.Min(0, xs.Min()); maxX = Math.Max(0, xs.Max());
                minY = Math.Min(0, ys.Min()); maxY = Math.Max(0, ys.Max());
                double mx = Math.Max(1e-9, (maxX - minX) * 0.08), my = Math.Max(1e-9, (maxY - minY) * 0.08);
                minX -= mx; maxX += mx; minY -= my; maxY += my;
                if (maxX - minX < 1e-9) { minX -= 1; maxX += 1; }
                if (maxY - minY < 1e-9) { minY -= 1; maxY += 1; }
            }
            double marge = 24;
            double kx = (zone.Width - 2 * marge) / (maxX - minX), ky = (zone.Height - 2 * marge) / (maxY - minY);
            Point P(double x, double y) => new Point(marge + (x - minX) * kx, zone.Height - marge - (y - minY) * ky);

            var axe = new Pen(new SolidColorBrush(p.TexteSecondaire), 1);
            dc.DrawLine(axe, P(minX, 0), P(maxX, 0));
            dc.DrawLine(axe, P(0, minY), P(0, maxY));

            foreach (var t in _traces)
            {
                var pinceau = Pinceau(t.Couleur, p);
                if (t.Genre == Trace.Forme.Segment) dc.DrawLine(new Pen(pinceau, 2), P(t.X1, t.Y1), P(t.X2, t.Y2));
                else dc.DrawEllipse(pinceau, null, P(t.X1, t.Y1), 3, 3);
            }
        }
    }
}

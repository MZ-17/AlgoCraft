using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AlgoCraft.Core.Outils;
using AlgoCraft.Core.Syntaxe;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Point = Avalonia.Point;
using Rect = Avalonia.Rect;
using Forme = AlgoCraft.Core.Outils.Organigramme.Forme;
using Role = AlgoCraft.Core.Outils.Organigramme.Role;

namespace AlgoCraft.Mac
{
    /// <summary>
    /// Version 5.1 — surface Avalonia qui dessine un algorigramme construit par AlgoCraft.Core (<see cref="Organigramme"/>) :
    /// même mise en page que sous Windows. Zoom : ⌘ + molette ou boutons ; déplacement : glisser ou molette ;
    /// double-clic sur une forme : le curseur de l'éditeur va à la ligne correspondante.
    /// </summary>
    public sealed class VueOrganigramme : Control
    {
        private static readonly Typeface Police = new Typeface("Inter, Helvetica Neue, Segoe UI, Arial");
        private static readonly Typeface PoliceGras = new Typeface("Inter, Helvetica Neue, Segoe UI, Arial", FontStyle.Normal, FontWeight.SemiBold);
        private const double TaillePolice = 12.5;

        private Organigramme _diagramme;
        private Palette _p = Palette.Claire;
        private double _echelle = 1;
        private Vector _decalage;
        private Point? _glisser;

        public event Action<int> LigneDemandee;

        static VueOrganigramme()
        {
            // Mesure du texte avec la police réellement utilisée : les formes ont la bonne largeur
            Organigramme.MesurerTexte = s => (float)Texte(s ?? "", Police, Brushes.Black).Width;
            Organigramme.HauteurLigneTexte = 17f;
        }

        public VueOrganigramme() { ClipToBounds = true; Focusable = true; }

        private static FormattedText Texte(string s, Typeface t, IBrush b, double taille = TaillePolice) =>
            new FormattedText(s, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, t, taille, b);

        public Palette Couleurs { get => _p; set { _p = value ?? Palette.Claire; InvalidateVisual(); } }

        public void Afficher(Organigramme d) { _diagramme = d; Ajuster(); }

        public void Zoomer(double facteur)
        {
            var centre = new Point(Bounds.Width / 2, Bounds.Height / 2);
            double ancienne = _echelle;
            _echelle = Math.Max(0.2, Math.Min(4, _echelle * facteur));
            _decalage = (Vector)centre - ((Vector)centre - _decalage) * (_echelle / ancienne);
            InvalidateVisual();
        }

        /// <summary>Le diagramme entier tient dans la vue (sans agrandir au-delà de 100 %).</summary>
        public void Ajuster()
        {
            if (_diagramme == null || Bounds.Width < 10) { InvalidateVisual(); return; }
            var l = _diagramme.Limites;
            _echelle = Math.Min(1, Math.Min(Bounds.Width / Math.Max(1, l.Width), Bounds.Height / Math.Max(1, l.Height)));
            _decalage = new Vector((Bounds.Width - l.Width * _echelle) / 2 - l.X * _echelle, Math.Max(0, (Bounds.Height - l.Height * _echelle) / 2) - l.Y * _echelle);
            InvalidateVisual();
        }

        protected override void OnSizeChanged(SizeChangedEventArgs e) { base.OnSizeChanged(e); if (e.PreviousSize.Width < 10) Ajuster(); }

        private Color CouleurRole(Role r) => r switch
        {
            Role.Terminal => _p.Accent,
            Role.Traitement => _p.Logique,
            Role.EntreeSortie => _p.Fonction,
            Role.Decision => _p.Controle,
            Role.Boucle => _p.Type,
            Role.Appel => _p.Structure,
            Role.Retour => _p.Accent,
            Role.Oui => _p.Succes,
            Role.Non => _p.Erreur,
            _ => _p.TexteSecondaire
        };

        private static Color Melanger(Color a, Color b, double k) =>
            Color.FromRgb((byte)(a.R + (b.R - a.R) * k), (byte)(a.G + (b.G - a.G) * k), (byte)(a.B + (b.B - a.B) * k));

        private static Geometry Contour(Forme f, Rect r)
        {
            var g = new StreamGeometry();
            using var c = g.Open();
            void Poly(params Point[] pts) { c.BeginFigure(pts[0], true); foreach (var p in pts.Skip(1)) c.LineTo(p); c.EndFigure(true); }
            switch (f)
            {
                case Forme.Terminal:
                case Forme.Retour:
                    return new RectangleGeometry(r, r.Height / 2, r.Height / 2);
                case Forme.Decision:
                    Poly(new Point(r.Center.X, r.Y), new Point(r.Right, r.Center.Y), new Point(r.Center.X, r.Bottom), new Point(r.X, r.Center.Y)); break;
                case Forme.EntreeSortie:
                    Poly(new Point(r.X + 14, r.Y), new Point(r.Right, r.Y), new Point(r.Right - 14, r.Bottom), new Point(r.X, r.Bottom)); break;
                case Forme.Preparation:
                    Poly(new Point(r.X + 16, r.Y), new Point(r.Right - 16, r.Y), new Point(r.Right, r.Center.Y), new Point(r.Right - 16, r.Bottom), new Point(r.X + 16, r.Bottom), new Point(r.X, r.Center.Y)); break;
                default:
                    return new RectangleGeometry(r, 7, 7);
            }
            return g;
        }

        public override void Render(DrawingContext dc)
        {
            dc.FillRectangle(Palette.B(_p.EditeurFond), new Rect(Bounds.Size));
            if (_diagramme == null) return;
            using (dc.PushTransform(Matrix.CreateScale(_echelle, _echelle) * Matrix.CreateTranslation(_decalage.X, _decalage.Y)))
                DessinerDiagramme(dc);
        }

        private void DessinerDiagramme(DrawingContext dc)
        {
            var liaison = Palette.B(_p.TexteSecondaire);
            foreach (var p in _diagramme.Primitives.Where(p => p.Points != null && p.Points.Length > 1))
            {
                var stylo = new Pen(p.Role == Role.Boucle ? Palette.B(Melanger(_p.TexteSecondaire, CouleurRole(Role.Boucle), 0.6)) : liaison, 1.6, lineJoin: PenLineJoin.Round);
                for (int i = 1; i < p.Points.Length; i++)
                    dc.DrawLine(stylo, new Point(p.Points[i - 1].X, p.Points[i - 1].Y), new Point(p.Points[i].X, p.Points[i].Y));
                if (p.Fleche)
                {
                    var a = p.Points[^2]; var b = p.Points[^1];
                    var dir = new Vector(b.X - a.X, b.Y - a.Y);
                    double n = Math.Max(0.001, Math.Sqrt(dir.X * dir.X + dir.Y * dir.Y));
                    dir /= n;
                    var perp = new Vector(-dir.Y, dir.X);
                    var pointe = new Point(b.X, b.Y);
                    var g = new StreamGeometry();
                    using (var c = g.Open())
                    {
                        c.BeginFigure(pointe, true);
                        c.LineTo(pointe - dir * 9 + perp * 4.5);
                        c.LineTo(pointe - dir * 9 - perp * 4.5);
                        c.EndFigure(true);
                    }
                    dc.DrawGeometry(stylo.Brush, null, g);
                }
            }
            foreach (var p in _diagramme.Primitives.Where(p => p.Jonction))
                dc.DrawEllipse(liaison, null, new Point(p.Cadre.X, p.Cadre.Y), 3.5, 3.5);

            foreach (var p in _diagramme.Primitives.Where(p => p.Forme.HasValue))
            {
                var c = CouleurRole(p.Role);
                var r = new Rect(p.Cadre.X, p.Cadre.Y, p.Cadre.Width, p.Cadre.Height);
                var contour = Contour(p.Forme.Value, r);
                dc.DrawGeometry(Palette.B(Melanger(_p.Fond, c, _p.Sombre ? 0.2 : 0.1)), new Pen(Palette.B(c), p.Role is Role.Terminal or Role.Retour ? 2 : 1.6), contour);
                if (p.Forme == Forme.Appel)
                {
                    var s = new Pen(Palette.B(c), 1.2);
                    dc.DrawLine(s, new Point(r.X + 9, r.Y + 1), new Point(r.X + 9, r.Bottom - 1));
                    dc.DrawLine(s, new Point(r.Right - 9, r.Y + 1), new Point(r.Right - 9, r.Bottom - 1));
                }
                var lignes = p.Lignes ?? Array.Empty<string>();
                double lh = 17, y0 = r.Center.Y - lignes.Length * lh / 2;
                for (int i = 0; i < lignes.Length; i++)
                {
                    var ft = Texte(lignes[i], p.Role == Role.Terminal ? PoliceGras : Police, Palette.B(_p.Texte));
                    dc.DrawText(ft, new Point(r.Center.X - ft.Width / 2, y0 + i * lh + (lh - ft.Height) / 2));
                }
            }
            foreach (var p in _diagramme.Primitives.Where(p => p.Etiquette != null))
                dc.DrawText(Texte(p.Etiquette, PoliceGras, Palette.B(CouleurRole(p.Role)), 10.5), new Point(p.Cadre.X, p.Cadre.Y));
        }

        protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
        {
            base.OnPointerWheelChanged(e);
            if (e.KeyModifiers.HasFlag(KeyModifiers.Control) || e.KeyModifiers.HasFlag(KeyModifiers.Meta)) Zoomer(e.Delta.Y > 0 ? 1.15 : 1 / 1.15);
            else { _decalage += new Vector(e.Delta.X * 40, e.Delta.Y * 40); InvalidateVisual(); }
            e.Handled = true;
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);
            var pos = e.GetPosition(this);
            if (e.ClickCount == 2 && _diagramme != null)
            {
                var d = (pos - _decalage) / _echelle;
                var forme = _diagramme.Primitives.FirstOrDefault(p => p.Forme.HasValue && p.Ligne > 0 && new Rect(p.Cadre.X, p.Cadre.Y, p.Cadre.Width, p.Cadre.Height).Contains(new Point(d.X, d.Y)));
                if (forme != null) LigneDemandee?.Invoke(forme.Ligne);
                return;
            }
            _glisser = pos;
            Cursor = new Cursor(StandardCursorType.SizeAll);
        }

        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e);
            if (_glisser == null) return;
            var pos = e.GetPosition(this);
            _decalage += pos - _glisser.Value;
            _glisser = pos;
            InvalidateVisual();
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e) { base.OnPointerReleased(e); _glisser = null; Cursor = Cursor.Default; }

        /// <summary>Image PNG du diagramme entier (2× pour l'impression).</summary>
        public RenderTargetBitmap Image()
        {
            if (_diagramme == null) return null;
            var l = _diagramme.Limites;
            var bmp = new RenderTargetBitmap(new PixelSize((int)Math.Ceiling(l.Width * 2), (int)Math.Ceiling(l.Height * 2)), new Vector(192, 192));
            using (var dc = bmp.CreateDrawingContext())
            {
                dc.FillRectangle(Palette.B(_p.EditeurFond), new Rect(0, 0, l.Width, l.Height));
                using (dc.PushTransform(Matrix.CreateTranslation(-l.X, -l.Y))) DessinerDiagramme(dc);
            }
            return bmp;
        }
    }

    /// <summary>Version 5.1 — fenêtre Algorigramme de la version Mac : diagramme du programme ou de chaque routine.</summary>
    public sealed class FenetreAlgorigramme : Window
    {
        private readonly Programme _programme;
        private readonly bool _anglais;
        private readonly VueOrganigramme _vue = new VueOrganigramme();
        private readonly ComboBox _choix = new ComboBox { MinWidth = 260 };
        private string T(string fr, string en) => _anglais ? en : fr;

        public FenetreAlgorigramme(Programme programme, bool anglais, Palette p, Action<int> allerALigne)
        {
            _programme = programme;
            _anglais = anglais;
            Title = T("Algorigramme", "Flowchart") + " — " + (programme.Nom ?? "AlgoCraft");
            Width = 980; Height = 760; MinWidth = 520; MinHeight = 360;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = Palette.B(p.Fond);
            RequestedThemeVariant = p.Sombre ? Avalonia.Styling.ThemeVariant.Dark : Avalonia.Styling.ThemeVariant.Light;
            _vue.Couleurs = p;
            _vue.LigneDemandee += l => allerALigne?.Invoke(l);

            _choix.Items.Add(T("Programme principal", "Main program"));
            foreach (var r in programme.Routines) _choix.Items.Add((r.EstFonction ? T("Fonction ", "Function ") : T("Procédure ", "Procedure ")) + r.Nom);
            _choix.SelectionChanged += (s, e) => Afficher();

            Button B(string texte, Action a) { var b = new Button { Content = texte, MinWidth = 36 }; b.Click += (s, e) => a(); return b; }
            var barre = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(12, 8) };
            barre.Children.Add(_choix);
            barre.Children.Add(B("−", () => _vue.Zoomer(1 / 1.2)));
            barre.Children.Add(B("+", () => _vue.Zoomer(1.2)));
            barre.Children.Add(B(T("Ajuster", "Fit"), _vue.Ajuster));
            barre.Children.Add(B(T("Exporter en PNG…", "Export as PNG…"), () => _ = Exporter()));
            barre.Children.Add(new TextBlock
            {
                Text = T("Double-clic sur une forme : aller à la ligne", "Double-click a shape: go to the line"),
                VerticalAlignment = VerticalAlignment.Center, Foreground = Palette.B(p.TexteSecondaire), FontSize = 12, Margin = new Thickness(8, 0)
            });
            var cadre = new Border { Child = barre, Background = Palette.B(p.FondBarre), BorderBrush = Palette.B(p.Bordure), BorderThickness = new Thickness(0, 0, 0, 1) };
            var racine = new DockPanel();
            DockPanel.SetDock(cadre, Dock.Top);
            racine.Children.Add(cadre);
            racine.Children.Add(_vue);
            Content = racine;
            KeyDown += (s, e) => { if (e.Key == Key.Escape) Close(); };
            _choix.SelectedIndex = 0;
        }

        private void Afficher()
        {
            int i = _choix.SelectedIndex;
            _vue.Afficher(i <= 0 ? Organigramme.DuProgramme(_programme, _anglais) : Organigramme.DeLaRoutine(_programme.Routines[i - 1], _anglais));
        }

        private async Task Exporter()
        {
            var image = _vue.Image();
            if (image == null) return;
            var f = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = T("Exporter l'algorigramme", "Export the flowchart"),
                SuggestedFileName = (_programme.Nom ?? "algorigramme") + ".png",
                FileTypeChoices = new[] { new FilePickerFileType("PNG") { Patterns = new[] { "*.png" } } }
            });
            if (f == null) return;
            await using var flux = await f.OpenWriteAsync();
            image.Save(flux);
        }
    }
}

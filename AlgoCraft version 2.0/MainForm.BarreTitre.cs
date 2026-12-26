using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Version 5.1 — barre de titre dessinée par AlgoCraft (comme VS Code) à la place de celle de Windows :
    /// aux couleurs du thème (Windows 10 la colorait avec l'accent du système), plus haute, avec l'icône, le menu,
    /// le titre centré et des boutons Réduire / Agrandir / Fermer plus larges.
    /// Le cadre de Windows est conservé (redimensionnement par les bords, ancrage sur les côtés de l'écran,
    /// double-clic et glisser sur la barre, ombre) : seule la zone de titre est remplacée (WM_NCCALCSIZE / WM_NCHITTEST).
    /// </summary>
    public partial class MainForm
    {
        private BarreTitre _barreTitre;

        private void InitialiserBarreTitre()
        {
            _barreTitre = new BarreTitre(this) { Dock = DockStyle.Top, Height = D(40) };
            Controls.Remove(menuPrincipal);
            _barreTitre.PlacerMenu(menuPrincipal);
            Controls.Add(_barreTitre);
            Controls.SetChildIndex(_barreTitre, Controls.Count - 1);   // ancrée en premier : tout en haut
            TextChanged += (s, e) => _barreTitre.Invalidate();
            Activated += (s, e) => _barreTitre.Invalidate();
            Deactivate += (s, e) => _barreTitre.Invalidate();
            SizeChanged += (s, e) => _barreTitre.MajBoutons();
            ThemeManager.ThemeChanged += () => _barreTitre.AppliquerTheme(ThemeManager.Courant);
            _barreTitre.AppliquerTheme(ThemeManager.Courant);
            // Les menus ajoutés après cette initialisation (Affichage, Enseignant…) reçoivent aussi le thème.
            Shown += (s, e) => _barreTitre.AppliquerTheme(ThemeManager.Courant);
            if (IsHandleCreated) RecalculerCadre();
            else HandleCreated += (s, e) => RecalculerCadre();
        }

        /// <summary>Barre visible sauf en mode présentation (plein écran).</summary>
        private void MajBarreTitre()
        {
            if (_barreTitre == null) return;
            _barreTitre.Visible = !EnPresentation;
            RecalculerCadre();
        }

        private void RecalculerCadre()
        {
            if (!IsHandleCreated) return;
            const uint SWP_NOSIZE = 0x1, SWP_NOMOVE = 0x2, SWP_NOZORDER = 0x4, SWP_NOACTIVATE = 0x10, SWP_FRAMECHANGED = 0x20;
            SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED);
        }

        private bool CadrePersonnalise => _barreTitre != null && _barreTitre.Visible && FormBorderStyle == FormBorderStyle.Sizable;

        protected override void WndProc(ref Message m)
        {
            const int WM_NCCALCSIZE = 0x83, WM_NCHITTEST = 0x84;
            SurveillerDialogueDemarrage(ref m);
            if (CadrePersonnalise)
            {
                if (m.Msg == WM_NCCALCSIZE && m.WParam != IntPtr.Zero)
                {
                    // Calcul normal (bords latéraux et bas invisibles de Windows 10/11 conservés), puis on rend
                    // la place de la barre de titre à la fenêtre : le haut de la zone cliente = le haut de la fenêtre.
                    var avant = Marshal.PtrToStructure<NCCALCSIZE_PARAMS>(m.LParam);
                    int haut = avant.rgrc0.top;
                    base.WndProc(ref m);
                    var p = Marshal.PtrToStructure<NCCALCSIZE_PARAMS>(m.LParam);
                    // Fenêtre agrandie : Windows la fait déborder de l'écran de l'épaisseur du cadre
                    p.rgrc0.top = haut + (WindowState == FormWindowState.Maximized ? EpaisseurCadre() : 0);
                    Marshal.StructureToPtr(p, m.LParam, false);
                    m.Result = IntPtr.Zero;
                    return;
                }
                if (m.Msg == WM_NCHITTEST)
                {
                    base.WndProc(ref m);
                    const int HTCLIENT = 1, HTCAPTION = 2, HTTOP = 12, HTTOPLEFT = 13, HTTOPRIGHT = 14;
                    if ((int)m.Result != HTCLIENT) return;
                    var pt = PointToClient(new Point(unchecked((short)(long)m.LParam), unchecked((short)((long)m.LParam >> 16))));
                    int bord = D(5);
                    if (WindowState != FormWindowState.Maximized && pt.Y < bord)
                    {
                        m.Result = (IntPtr)(pt.X < bord * 3 ? HTTOPLEFT : pt.X > ClientSize.Width - bord * 3 ? HTTOPRIGHT : HTTOP);
                        return;
                    }
                    if (pt.Y < _barreTitre.Bottom && _barreTitre.EstZoneLibre(_barreTitre.PointToClient(PointToScreen(pt))))
                        m.Result = (IntPtr)HTCAPTION;
                    return;
                }
            }
            base.WndProc(ref m);
        }

        private int EpaisseurCadre()
        {
            const int SM_CYSIZEFRAME = 33, SM_CXPADDEDBORDER = 92;
            try { return GetSystemMetricsForDpi(SM_CYSIZEFRAME, (uint)DeviceDpi) + GetSystemMetricsForDpi(SM_CXPADDEDBORDER, (uint)DeviceDpi); }
            catch (EntryPointNotFoundException) { return GetSystemMetrics(SM_CYSIZEFRAME) + GetSystemMetrics(SM_CXPADDEDBORDER); }
        }

        [StructLayout(LayoutKind.Sequential)] private struct RECT { public int left, top, right, bottom; }
        [StructLayout(LayoutKind.Sequential)] private struct NCCALCSIZE_PARAMS { public RECT rgrc0, rgrc1, rgrc2; public IntPtr lppos; }
        [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] private static extern int GetSystemMetrics(int index);
        [DllImport("user32.dll")] private static extern int GetSystemMetricsForDpi(int index, uint dpi);
    }

    /// <summary>Barre de titre : icône, menu, titre centré, boutons de la fenêtre. Fond et texte suivent le thème.</summary>
    public sealed class BarreTitre : Panel, IControleTheme
    {
        private readonly Form _fenetre;
        private readonly BoutonLegende _reduire, _agrandir, _fermer;
        private readonly FlowLayoutPanel _boutons = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, Margin = Padding.Empty, Padding = Padding.Empty };
        private MenuStrip _menu;
        private Theme _theme = Theme.AlgoCraftClair;
        private readonly Font _police = new Font("Segoe UI", 9.5f);

        public BarreTitre(Form fenetre)
        {
            _fenetre = fenetre;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            _reduire = new BoutonLegende(BoutonLegende.Genre.Reduire);
            _agrandir = new BoutonLegende(BoutonLegende.Genre.Agrandir);
            _fermer = new BoutonLegende(BoutonLegende.Genre.Fermer);
            _reduire.Click += (s, e) => _fenetre.WindowState = FormWindowState.Minimized;
            _agrandir.Click += (s, e) => _fenetre.WindowState = _fenetre.WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;
            _fermer.Click += (s, e) => _fenetre.Close();
            _boutons.Controls.AddRange(new Control[] { _reduire, _agrandir, _fermer });
            Controls.Add(_boutons);
            Resize += (s, e) => PlacerElements();
        }

        public void PlacerMenu(MenuStrip menu)
        {
            _menu = menu;
            menu.Dock = DockStyle.None;
            menu.AutoSize = true;
            menu.LayoutStyle = ToolStripLayoutStyle.HorizontalStackWithOverflow;
            menu.GripStyle = ToolStripGripStyle.Hidden;
            Controls.Add(menu);
            menu.SizeChanged += (s, e) => { PlacerElements(); Invalidate(); };
            PlacerElements();
        }

        private int Icone => LogicalToDeviceUnits(18);

        private void PlacerElements()
        {
            int lb = LogicalToDeviceUnits(46);
            foreach (Control b in _boutons.Controls) { b.Size = new Size(lb, Height); b.Margin = Padding.Empty; }
            if (_menu != null) _menu.Location = new Point(LogicalToDeviceUnits(12) + Icone + LogicalToDeviceUnits(6), Math.Max(0, (Height - _menu.Height) / 2));
        }

        public void MajBoutons()
        {
            _agrandir.Restaurer = _fenetre.WindowState == FormWindowState.Maximized;
            _agrandir.Invalidate();
            PlacerElements();
        }

        /// <summary>Zone qui sert à déplacer la fenêtre (ni le menu, ni les boutons).</summary>
        public bool EstZoneLibre(Point p)
        {
            if (!ClientRectangle.Contains(p)) return false;
            if (_menu != null && _menu.Visible && _menu.Bounds.Contains(p)) return false;
            return !_boutons.Bounds.Contains(p);
        }

        protected override void WndProc(ref Message m)
        {
            const int WM_NCHITTEST = 0x84, HTTRANSPARENT = -1;
            if (m.Msg == WM_NCHITTEST)
            {
                // La partie libre de la barre (et son bord supérieur) est traitée par la fenêtre : glisser, double-clic, redimensionner
                var p = PointToClient(new Point(unchecked((short)(long)m.LParam), unchecked((short)((long)m.LParam >> 16))));
                if (EstZoneLibre(p) || (p.Y < LogicalToDeviceUnits(5) && _fenetre.WindowState != FormWindowState.Maximized))
                {
                    m.Result = (IntPtr)HTTRANSPARENT;
                    return;
                }
            }
            base.WndProc(ref m);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(_theme.FondBarre);
            bool actif = Form.ActiveForm == _fenetre;
            int ti = Icone, x = LogicalToDeviceUnits(12);
            if (_fenetre.Icon != null)
                using (var ic = new Icon(_fenetre.Icon, ti, ti)) g.DrawIcon(ic, new Rectangle(x, (Height - ti) / 2, ti, ti));
            // Titre centré dans la fenêtre, s'il y a la place entre le menu et les boutons
            string titre = _fenetre.Text ?? "";
            var taille = TextRenderer.MeasureText(g, titre, _police);
            int gauche = (_menu != null && _menu.Visible ? _menu.Right : x + ti) + LogicalToDeviceUnits(16);
            int droite = _boutons.Left - LogicalToDeviceUnits(16);
            int tx = Math.Max(gauche, (Width - taille.Width) / 2);
            if (droite - tx > LogicalToDeviceUnits(60))
                TextRenderer.DrawText(g, titre, _police, new Rectangle(tx, 0, droite - tx, Height), actif ? _theme.Texte : _theme.TexteSecondaire,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            using var trait = new Pen(_theme.Bordure);
            g.DrawLine(trait, 0, Height - 1, Width, Height - 1);
        }

        public void AppliquerTheme(Theme t)
        {
            _theme = t;
            BackColor = t.FondBarre;
            _boutons.BackColor = t.FondBarre;
            // La barre se colore elle-même (IControleTheme) : ThemeManager ne descend donc pas jusqu'au menu,
            // qui garderait le rendu par défaut (texte noir, menus déroulants blancs). On le lui applique ici.
            if (_menu != null) { ThemeManager.Appliquer(_menu, t); _menu.BackColor = t.FondBarre; }
            foreach (BoutonLegende b in _boutons.Controls) b.AppliquerTheme(t);
            Invalidate();
        }

        protected override void Dispose(bool disposing) { if (disposing) _police.Dispose(); base.Dispose(disposing); }
    }

    /// <summary>Bouton de la barre de titre : Réduire, Agrandir / Restaurer, Fermer (survol rouge, comme Windows).</summary>
    public sealed class BoutonLegende : Control
    {
        public enum Genre { Reduire, Agrandir, Fermer }
        private readonly Genre _genre;
        private bool _survol, _appui;
        private Theme _theme = Theme.AlgoCraftClair;
        public bool Restaurer;

        public BoutonLegende(Genre genre)
        {
            _genre = genre;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            TabStop = false;
        }

        public void AppliquerTheme(Theme t) { _theme = t; Invalidate(); }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _survol = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _survol = false; _appui = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); _appui = true; Invalidate(); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _appui = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Color fond = _theme.FondBarre, trait = _theme.Texte;
            if (_survol)
            {
                if (_genre == Genre.Fermer) { fond = _appui ? Color.FromArgb(241, 112, 122) : Color.FromArgb(232, 17, 35); trait = Color.White; }
                else fond = _appui ? _theme.FondSelection : _theme.FondSurvol;
            }
            g.Clear(fond);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None;
            int s = LogicalToDeviceUnits(10), cx = Width / 2, cy = Height / 2;
            using var p = new Pen(trait, Math.Max(1f, LogicalToDeviceUnits(1)));
            switch (_genre)
            {
                case Genre.Reduire:
                    g.DrawLine(p, cx - s / 2, cy, cx + s / 2, cy);
                    break;
                case Genre.Agrandir when Restaurer:
                    int d = LogicalToDeviceUnits(2);
                    g.DrawRectangle(p, cx - s / 2, cy - s / 2 + d, s - d, s - d);
                    g.DrawLine(p, cx - s / 2 + d, cy - s / 2, cx + s / 2, cy - s / 2);
                    g.DrawLine(p, cx + s / 2, cy - s / 2, cx + s / 2, cy + s / 2 - d);
                    break;
                case Genre.Agrandir:
                    g.DrawRectangle(p, cx - s / 2, cy - s / 2, s, s);
                    break;
                default:
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    g.DrawLine(p, cx - s / 2, cy - s / 2, cx + s / 2, cy + s / 2);
                    g.DrawLine(p, cx + s / 2, cy - s / 2, cx - s / 2, cy + s / 2);
                    break;
            }
        }
    }
}

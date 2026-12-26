using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Écran de démarrage (version 3.2) : sobre, et sans attente inutile.
    ///
    /// L'ancien écran (particules, orbites, faux messages de chargement) imposait près de trois secondes d'animation
    /// avant même de commencer à préparer l'application. Celui-ci s'affiche pendant que la fenêtre principale est
    /// réellement construite (<see cref="SplashForm(Action, Action)"/>) : il ne rallonge le démarrage que de son fondu
    /// d'apparition et de disparition (≈ 0,3 s), avec une durée d'affichage minimale pour ne pas « clignoter ».
    ///
    /// Le contrat avec <see cref="Program"/> est inchangé : <c>ShowDialog()</c> renvoie <see cref="DialogResult.OK"/>.
    /// </summary>
    public partial class SplashForm : Form
    {
        // Couleurs du logo AlgoCraft (bleu nuit et or)
        private static readonly Color Fond = Color.FromArgb(13, 25, 51);
        private static readonly Color Bord = Color.FromArgb(34, 50, 84);
        private static readonly Color Or = Color.FromArgb(232, 181, 71);
        private static readonly Color Blanc = Color.FromArgb(244, 246, 250);
        private static readonly Color Gris = Color.FromArgb(160, 172, 194);
        private static readonly Color Piste = Color.FromArgb(31, 46, 78);

        private const int DureeFondu = 140;          // ms
        private const int DureeMinimale = 700;       // ms, du premier affichage au début du fondu de sortie
        private const int DureeFinBarre = 160;       // ms

        private readonly Action _preparation, _revelation;
        private readonly Timer _minuterie;
        private DateTime _debut, _debutEtape;
        private int _etape;                          // 0 apparition, 1 préparation, 2 fin de la barre, 3 disparition
        private float _progres, _progresDepart;
        private string _statut;

        private Font _policeTitre, _policeMonogramme, _policeTexte, _policePetite;

        /// <summary>Erreur survenue pendant la préparation (rapportée ensuite par <see cref="Program"/>).</summary>
        public Exception Echec { get; private set; }

        public SplashForm() : this(null, null) { }

        /// <param name="preparation">Travail de démarrage exécuté pendant l'affichage (création de la fenêtre principale).</param>
        /// <param name="revelation">Montre la fenêtre principale, juste avant que cet écran disparaisse en fondu.</param>
        public SplashForm(Action preparation, Action revelation)
        {
            _preparation = preparation;
            _revelation = revelation;
            components = new Container();
            _minuterie = new Timer(components) { Interval = 15 };
            _minuterie.Tick += SurTic;

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = false;
            TopMost = true;
            Text = "AlgoCraft";
            BackColor = Fond;
            Opacity = 0;
            AutoScaleMode = AutoScaleMode.None;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);

            float e = DeviceDpi / 96f;
            ClientSize = new Size((int)(460 * e), (int)(272 * e));
            _statut = Libelle("Démarrage…", "Starting…");
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { /* icône facultative */ }
        }

        private static bool Anglais
        {
            get
            {
                try { return Preferences.Charger()?.Anglais ?? false; }
                catch { return false; }
            }
        }

        private readonly bool _anglais = Anglais;
        private string Libelle(string fr, string en) => _anglais ? en : fr;

        // Coins arrondis natifs de Windows 11 (sans effet sur Windows 10)
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try { int arrondi = 2; DwmSetWindowAttribute(Handle, 33, ref arrondi, sizeof(int)); }
            catch { /* Windows 10 : coins droits */ }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _debut = _debutEtape = DateTime.Now;
            _minuterie.Start();
        }

        /// <summary>Avancement réel, signalé par le travail de préparation (affiché tout de suite).</summary>
        public void Avancer(float progres, string statut)
        {
            _progres = progres;
            _statut = statut;
            Refresh();
        }

        /// <summary>Une boîte de dialogue s'ouvre pendant la préparation : ne pas la cacher.</summary>
        public void Effacer()
        {
            _efface = true;
            TopMost = false;
            Opacity = 0;
        }

        private bool _efface;

        /// <summary>La fenêtre principale est révélée derrière cet écran, qui disparaît ensuite en fondu.</summary>
        private void CommencerDisparition()
        {
            if (_etape == 3) return;
            _etape = 3;
            if (Echec == null) _revelation?.Invoke();
            _debutEtape = DateTime.Now;   // après la révélation : le fondu garde toute sa durée
        }

        private double Ecoule(DateTime depuis) => (DateTime.Now - depuis).TotalMilliseconds;

        private void SurTic(object sender, EventArgs e)
        {
            switch (_etape)
            {
                case 0: // apparition
                    Opacity = Math.Min(1.0, Ecoule(_debutEtape) / DureeFondu);
                    _progres = 0.12f;
                    Invalidate();
                    if (Opacity >= 1.0) { _etape = 1; _debutEtape = DateTime.Now; }
                    break;

                case 1: // préparation de l'application (une seule fois)
                    _minuterie.Stop();
                    _statut = Libelle("Préparation de l'éditeur…", "Preparing the editor…");
                    _progres = 0.35f;
                    Refresh();   // afficher l'état avant le travail, qui occupe le fil de l'interface
                    if (_preparation != null)
                    {
                        try { _preparation(); }
                        catch (Exception ex) { Echec = ex; }
                    }
                    _statut = Libelle("Prêt", "Ready");
                    _progresDepart = _progres;
                    _etape = 2; _debutEtape = DateTime.Now;
                    _minuterie.Start();
                    break;

                case 2: // la barre se termine
                    float t = (float)Math.Min(1.0, Ecoule(_debutEtape) / DureeFinBarre);
                    _progres = _progresDepart + (1f - _progresDepart) * (1f - (1f - t) * (1f - t));
                    Invalidate();
                    if (t >= 1f && (_efface || Ecoule(_debut) >= DureeMinimale)) CommencerDisparition();
                    break;

                case 3: // disparition
                    Opacity = _efface ? 0.0 : Math.Max(0.0, 1.0 - Ecoule(_debutEtape) / DureeFondu);
                    if (Opacity <= 0.0)
                    {
                        _minuterie.Stop();
                        DialogResult = DialogResult.OK;
                        Close();
                    }
                    break;
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _minuterie.Stop();
            foreach (var f in new[] { _policeTitre, _policeMonogramme, _policeTexte, _policePetite }) f?.Dispose();
            base.OnFormClosed(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            float k = DeviceDpi / 96f;
            int E(float x) => (int)Math.Round(x * k);
            _policeTitre ??= new Font("Georgia", 26f, FontStyle.Regular, GraphicsUnit.Point);
            _policeMonogramme ??= new Font("Georgia", 15f, FontStyle.Italic, GraphicsUnit.Point);
            _policeTexte ??= new Font("Segoe UI", 10f, FontStyle.Regular, GraphicsUnit.Point);
            _policePetite ??= new Font("Segoe UI", 8.25f, FontStyle.Regular, GraphicsUnit.Point);

            var g = e.Graphics;
            g.Clear(Fond);
            const TextFormatFlags plat = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;

            int marge = E(40);
            int largeur = ClientSize.Width - 2 * marge;

            // Monogramme « AC » doré, dans un carré au trait fin
            var carre = new Rectangle(marge, E(40), E(40), E(40));
            using (var p = new Pen(Or, Math.Max(1f, k)))
                g.DrawRectangle(p, carre);
            TextRenderer.DrawText(g, "AC", _policeMonogramme, carre, Or,
                plat | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            // Nom et phrase de présentation
            int y = carre.Bottom + E(24);
            TextRenderer.DrawText(g, "AlgoCraft", _policeTitre, new Point(marge - E(2), y), Blanc, plat);
            y += TextRenderer.MeasureText(g, "AlgoCraft", _policeTitre, Size.Empty, plat).Height + E(4);
            TextRenderer.DrawText(g, Libelle("Écrire, exécuter et traduire ses algorithmes.", "Write, run and translate your algorithms."),
                _policeTexte, new Point(marge, y), Gris, plat);

            // Barre de progression : une ligne fine
            int yBarre = ClientSize.Height - E(48);
            var piste = new Rectangle(marge, yBarre, largeur, Math.Max(2, E(2)));
            using (var b = new SolidBrush(Piste)) g.FillRectangle(b, piste);
            using (var b = new SolidBrush(Or)) g.FillRectangle(b, new Rectangle(piste.X, piste.Y, (int)(piste.Width * Math.Max(0f, Math.Min(1f, _progres))), piste.Height));

            // État et mention
            var zoneBas = new Rectangle(marge, yBarre + E(12), largeur, E(18));
            TextRenderer.DrawText(g, _statut, _policePetite, zoneBas, Gris, plat | TextFormatFlags.Left);
            TextRenderer.DrawText(g, "© 2026 AlgoCraft", _policePetite, zoneBas, Gris, plat | TextFormatFlags.Right);

            // Bordure d'un pixel
            using (var p = new Pen(Bord))
                g.DrawRectangle(p, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
        }

        // Échap ou clic : passer directement à la suite (une fois la préparation terminée)
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape && _etape >= 2) { CommencerDisparition(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (_etape == 2) CommencerDisparition();
        }
    }
}

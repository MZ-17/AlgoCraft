using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Démarrage sans clignotement.
    ///
    /// Avant : la fenêtre était affichée, puis OnShown construisait encore une bonne partie de l'interface (barre de titre,
    /// barre d'activité, explorateur, minimap, tailles des panneaux…). Pendant plusieurs secondes, on voyait donc des
    /// rectangles blancs et des dispositions intermédiaires se succéder.
    ///
    /// Maintenant : la fenêtre est affichée « occultée » (DWMWA_CLOAK : Windows la dispose et la dessine normalement, mais
    /// ne la montre pas) derrière l'écran de démarrage. Quand tout est en place et peint, elle s'ouvre en fondu.
    /// </summary>
    public partial class MainForm
    {
        private bool _demarrageMasque;      // la fenêtre doit être occultée dès la création de son handle
        private bool _demarrageTermine;     // TerminerDemarrage a été exécuté
        private bool _apresDemarrageFait;
        private readonly List<Action> _actionsApresDemarrage = new List<Action>();

        /// <summary>
        /// Une boîte de dialogue s'ouvre pendant le démarrage (fichier illisible, erreur…) : l'écran de démarrage,
        /// toujours au premier plan, doit s'effacer pour ne pas la cacher.
        /// </summary>
        internal Action DialoguePendantDemarrage;

        /// <summary>Affiche la fenêtre sans la montrer, et termine toute la construction de l'interface.</summary>
        internal void AfficherMasquee()
        {
            _demarrageMasque = true;
            Show();                 // Load : taille, session… (synchrone)
            TerminerDemarrage();    // panneaux, barres, thème
        }

        private const int DureeOuverture = 350;   // ms

        /// <summary>Montre la fenêtre, entièrement construite et peinte.</summary>
        /// <param name="enFondu">Ouverture progressive ; faux si une boîte de dialogue attend.</param>
        internal void Reveler(bool enFondu = true)
        {
            if (!_demarrageMasque || IsDisposed) return;
            _demarrageMasque = false;
            if (!IsHandleCreated) return;

            // Pas d'animation si Windows les désactive, en bureau à distance ou en mode sans échec
            enFondu = enFondu && SystemInformation.IsMinimizeRestoreAnimationEnabled
                      && !SystemInformation.TerminalServerSession && !Program.ModeSansEchec;
            // La transparence est préparée tant que la fenêtre est occultée : aucun changement de style visible ensuite
            enFondu = enFondu && PreparerTransparence();

            const uint RDW_INVALIDATE = 0x1, RDW_ERASE = 0x4, RDW_ALLCHILDREN = 0x80, RDW_UPDATENOW = 0x100, RDW_FRAME = 0x400;
            RedrawWindow(Handle, IntPtr.Zero, IntPtr.Zero, RDW_INVALIDATE | RDW_ERASE | RDW_FRAME | RDW_ALLCHILDREN | RDW_UPDATENOW);
            Occulter(false);
            if (enFondu) OuvrirEnFondu();
        }

        /// <summary>Rend la fenêtre transparente (opacité 0) ; faux si Windows refuse : elle s'affiche alors directement.</summary>
        private bool PreparerTransparence()
        {
            const int GWL_EXSTYLE = -20, WS_EX_LAYERED = 0x80000;
            int style = GetWindowLong(Handle, GWL_EXSTYLE);
            SetWindowLong(Handle, GWL_EXSTYLE, style | WS_EX_LAYERED);
            if (DefinirOpacite(0)) return true;
            SetWindowLong(Handle, GWL_EXSTYLE, style);
            return false;
        }

        // On ne passe pas par Form.Opacity : arrivée à 1, elle retire le style « layered », ce qui peut faire clignoter la fenêtre.
        private bool DefinirOpacite(byte opacite)
        {
            const uint LWA_ALPHA = 0x2;
            return SetLayeredWindowAttributes(Handle, 0, opacite, LWA_ALPHA);
        }

        private void OuvrirEnFondu()
        {
            var chrono = System.Diagnostics.Stopwatch.StartNew();
            var minuterie = new Timer { Interval = 15 };
            minuterie.Tick += (s, e) =>
            {
                // Calculé sur le temps écoulé : l'ouverture se termine toujours à l'heure, même si le PC est lent
                double t = Math.Min(1.0, chrono.ElapsedMilliseconds / (double)DureeOuverture);
                bool vivante = !IsDisposed && IsHandleCreated;
                if (vivante) DefinirOpacite((byte)Math.Round(255 * (1 - (1 - t) * (1 - t))));
                if (t >= 1.0 || !vivante) { minuterie.Stop(); minuterie.Dispose(); }
            };
            minuterie.Start();
        }

        /// <summary>L'écran de démarrage est fermé : actions qui peuvent ouvrir une boîte de dialogue.</summary>
        internal void ApresDemarrage()
        {
            if (_apresDemarrageFait || IsDisposed) return;
            _apresDemarrageFait = true;
            Reveler();
            Activate();
            foreach (var action in _actionsApresDemarrage) BeginInvoke(action);
            _actionsApresDemarrage.Clear();
        }

        /// <summary>Exécute l'action une fois la fenêtre visible (tout de suite si le démarrage est fini).</summary>
        private void QuandDemarrageFini(Action action)
        {
            if (_apresDemarrageFait) BeginInvoke(action);
            else _actionsApresDemarrage.Add(action);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (_demarrageMasque) Occulter(true);
        }

        private void Occulter(bool masquer)
        {
            const int DWMWA_CLOAK = 13;
            try
            {
                int valeur = masquer ? 1 : 0;
                int hr = DwmSetWindowAttribute(Handle, DWMWA_CLOAK, ref valeur, sizeof(int));
                // Sans gravité : la fenêtre se construit alors à l'écran, comme avant
                if (hr != 0) Journal.Avertir("Occultation de la fenêtre", Marshal.GetExceptionForHR(hr));
            }
            catch (Exception ex) { Journal.Avertir("Occultation de la fenêtre", ex); }
        }

        /// <summary>WM_ENABLE(faux) pendant le démarrage : Windows désactive la fenêtre car une boîte de dialogue s'ouvre.</summary>
        private void SurveillerDialogueDemarrage(ref Message m)
        {
            const int WM_ENABLE = 0x0A;
            if (!_demarrageMasque || m.Msg != WM_ENABLE || m.WParam != IntPtr.Zero) return;
            Reveler(enFondu: false);
            DialoguePendantDemarrage?.Invoke();
        }

        [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribut, ref int valeur, int taille);
        [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hWnd, int index);
        [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr hWnd, int index, int valeur);
        [DllImport("user32.dll")] private static extern bool SetLayeredWindowAttributes(IntPtr hWnd, uint couleur, byte opacite, uint options);
        [DllImport("user32.dll")] private static extern bool RedrawWindow(IntPtr hWnd, IntPtr rect, IntPtr region, uint options);
    }
}

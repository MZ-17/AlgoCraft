using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Console d'exécution intégrée (remplace « rtbConsole » et les boîtes InputBox de Lire).
    /// - Écriture possible depuis n'importe quel thread : le texte est mis en mémoire tampon et affiché
    ///   par paquets toutes les 40 ms, ce qui évite de bloquer l'interface quand un algorithme écrit beaucoup.
    /// - Lire : une ligne de saisie apparaît sous la sortie, l'exécution attend la validation (Entrée)
    ///   ou l'annulation (Échap, bouton Arrêter).
    /// </summary>
    public class ConsoleExecution : UserControl, IControleTheme
    {
        public enum Genre { Normal, Erreur, Info, Saisie, Succes }

        private readonly RichTextBox _sortie = new RichTextBox();
        private readonly Panel _ligneSaisie = new Panel();
        private readonly Label _invite = new Label();
        private readonly TextBox _saisie = new TextBox();
        private readonly Label _aideSaisie = new Label();
        private readonly System.Windows.Forms.Timer _minuterie = new System.Windows.Forms.Timer { Interval = 40 };

        private readonly object _verrou = new object();
        private readonly List<(string texte, Genre genre)> _tampon = new List<(string, Genre)>();
        private bool _viderDemande;

        private readonly ManualResetEventSlim _saisieValidee = new ManualResetEventSlim(false);
        private string _valeurSaisie;
        private readonly List<string> _historique = new List<string>();
        private int _indexHistorique = -1;

        private Theme _theme = Theme.Clair;
        private const int LongueurMax = 400_000;

        /// <summary>Une saisie est demandée (pour afficher l'onglet Console et l'état « En attente de saisie »).</summary>
        public event EventHandler SaisieDemandee;
        /// <summary>La saisie demandée est terminée (validée ou annulée).</summary>
        public event EventHandler SaisieTerminee;

        public ConsoleExecution()
        {
            _sortie.Dock = DockStyle.Fill;
            _sortie.ReadOnly = true;
            _sortie.BorderStyle = System.Windows.Forms.BorderStyle.None;
            _sortie.DetectUrls = false;
            _sortie.WordWrap = true;
            _sortie.ScrollBars = RichTextBoxScrollBars.Vertical;
            _sortie.Font = new Font(EditeurCode.PoliceCode, 10.5f);
            _sortie.HideSelection = false;

            _ligneSaisie.Dock = DockStyle.Bottom;
            _ligneSaisie.Height = 34;
            _ligneSaisie.Padding = new Padding(10, 5, 10, 5);
            _ligneSaisie.Visible = false;

            _invite.Dock = DockStyle.Left;
            _invite.AutoSize = true;
            _invite.TextAlign = ContentAlignment.MiddleLeft;
            _invite.Padding = new Padding(0, 4, 6, 0);
            _invite.Font = new Font("Segoe UI Semibold", 9.5f);

            _aideSaisie.Dock = DockStyle.Right;
            _aideSaisie.AutoSize = true;
            _aideSaisie.Padding = new Padding(8, 5, 0, 0);
            _aideSaisie.Font = new Font("Segoe UI", 8.5f);
            _aideSaisie.Text = Libelles.Tr("Entrée : valider · Échap : annuler", "Enter: confirm · Esc: cancel");

            _saisie.Dock = DockStyle.Fill;
            _saisie.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            _saisie.Font = new Font(EditeurCode.PoliceCode, 10.5f);
            _saisie.KeyDown += SurToucheSaisie;

            _ligneSaisie.Controls.Add(_saisie);
            _ligneSaisie.Controls.Add(_aideSaisie);
            _ligneSaisie.Controls.Add(_invite);

            Controls.Add(_sortie);
            Controls.Add(_ligneSaisie);
            Padding = new Padding(12, 6, 0, 0);

            _minuterie.Tick += (s, e) => Vidanger();
            _minuterie.Start();
            AppliquerTheme(ThemeManager.Courant);
        }

        /// <summary>Zone de texte de la sortie (fenêtre pas-à-pas, exports).</summary>
        [Browsable(false)]
        public RichTextBox Sortie => _sortie;

        /// <summary>Texte affiché (sortie de l'algorithme).</summary>
        [Browsable(false)]
        public string TexteSortie { get { Vidanger(); return _sortie.Text; } }

        [Browsable(false)]
        public bool SaisieEnCours => _ligneSaisie.Visible;

        /// <summary>Texte de l'aide affichée à droite de la ligne de saisie (langue de l'interface).</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string AideSaisie { get => _aideSaisie.Text; set => _aideSaisie.Text = value; }

        // ── Écriture (tout thread) ───────────────────────────────────────

        /// <summary>Compatibilité : même nom que RichTextBox.AppendText, utilisé par l'interpréteur.</summary>
        public void AppendText(string texte) => Ecrire(texte, Genre.Normal);

        public void Ecrire(string texte, Genre genre = Genre.Normal)
        {
            if (string.IsNullOrEmpty(texte)) return;
            lock (_verrou) _tampon.Add((texte, genre));
        }

        public void EcrireLigne(string texte, Genre genre = Genre.Normal) => Ecrire(texte + "\n", genre);

        /// <summary>Efface la console (tout thread).</summary>
        public void Clear()
        {
            lock (_verrou) { _tampon.Clear(); _viderDemande = true; }
            if (!InvokeRequired) Vidanger();
        }

        private void Vidanger()
        {
            List<(string texte, Genre genre)> lot;
            bool vider;
            lock (_verrou)
            {
                vider = _viderDemande; _viderDemande = false;
                if (_tampon.Count == 0 && !vider) return;
                lot = new List<(string, Genre)>(_tampon);
                _tampon.Clear();
            }
            if (IsDisposed) return;
            if (vider) _sortie.Clear();
            if (lot.Count == 0) return;

            // Regrouper les morceaux consécutifs de même genre : un seul AppendText par couleur
            int i = 0;
            while (i < lot.Count)
            {
                var genre = lot[i].genre;
                var sb = new System.Text.StringBuilder();
                while (i < lot.Count && lot[i].genre == genre) sb.Append(lot[i++].texte);
                _sortie.SelectionStart = _sortie.TextLength;
                _sortie.SelectionLength = 0;
                _sortie.SelectionColor = Couleur(genre);
                _sortie.SelectionFont = genre == Genre.Normal ? _sortie.Font : new Font(_sortie.Font, genre == Genre.Saisie ? FontStyle.Bold : FontStyle.Regular);
                _sortie.AppendText(sb.ToString());
            }
            if (_sortie.TextLength > LongueurMax)
            {
                _sortie.Select(0, _sortie.TextLength - LongueurMax * 3 / 4);
                _sortie.ReadOnly = false;
                _sortie.SelectedText = "";
                _sortie.ReadOnly = true;
            }
            _sortie.SelectionStart = _sortie.TextLength;
            _sortie.ScrollToCaret();
        }

        private Color Couleur(Genre g) => g switch
        {
            Genre.Erreur => _theme.Erreur,
            Genre.Info => _theme.TexteSecondaire,
            Genre.Saisie => _theme.Accent,
            Genre.Succes => _theme.Succes,
            _ => _theme.EditeurTexte
        };

        // ── Saisie (appelée depuis le thread d'exécution) ─────────────────

        /// <summary>
        /// Demande une valeur à l'utilisateur et attend sa réponse. Appelée depuis le thread d'exécution.
        /// Renvoie null si l'utilisateur annule (Échap) ou si l'exécution est arrêtée.
        /// </summary>
        public string DemanderSaisie(string invite, CancellationToken annulation)
        {
            _saisieValidee.Reset();
            _valeurSaisie = null;
            try
            {
                BeginInvoke((Action)(() => OuvrirSaisie(invite)));
                _saisieValidee.Wait(annulation);
                return _valeurSaisie;
            }
            catch (OperationCanceledException)
            {
                return null;
            }
            finally
            {
                if (!IsDisposed && IsHandleCreated) BeginInvoke((Action)FermerSaisie);
            }
        }

        private void OuvrirSaisie(string invite)
        {
            Vidanger();
            _invite.Text = "▸ " + invite;
            _saisie.Clear();
            _indexHistorique = -1;
            _ligneSaisie.Visible = true;
            SaisieDemandee?.Invoke(this, EventArgs.Empty);
            _saisie.Focus();
        }

        private void FermerSaisie()
        {
            if (!_ligneSaisie.Visible) return;
            _ligneSaisie.Visible = false;
            SaisieTerminee?.Invoke(this, EventArgs.Empty);
        }

        private void SurToucheSaisie(object sender, KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Enter:
                    _valeurSaisie = _saisie.Text;
                    // La saisie reste visible dans la sortie, comme dans un terminal
                    Ecrire(_invite.Text + " ", Genre.Info);
                    Ecrire(_valeurSaisie + "\n", Genre.Saisie);
                    if (_valeurSaisie.Length > 0 && (_historique.Count == 0 || _historique[0] != _valeurSaisie))
                        _historique.Insert(0, _valeurSaisie);
                    e.SuppressKeyPress = true;
                    _ligneSaisie.Visible = false;
                    SaisieTerminee?.Invoke(this, EventArgs.Empty);
                    _saisieValidee.Set();
                    break;
                case Keys.Escape:
                    _valeurSaisie = null;
                    e.SuppressKeyPress = true;
                    _ligneSaisie.Visible = false;
                    SaisieTerminee?.Invoke(this, EventArgs.Empty);
                    _saisieValidee.Set();
                    break;
                case Keys.Up when _historique.Count > 0:
                    _indexHistorique = Math.Min(_historique.Count - 1, _indexHistorique + 1);
                    _saisie.Text = _historique[_indexHistorique];
                    _saisie.SelectionStart = _saisie.TextLength;
                    e.SuppressKeyPress = true;
                    break;
                case Keys.Down when _historique.Count > 0:
                    _indexHistorique = Math.Max(-1, _indexHistorique - 1);
                    _saisie.Text = _indexHistorique < 0 ? "" : _historique[_indexHistorique];
                    _saisie.SelectionStart = _saisie.TextLength;
                    e.SuppressKeyPress = true;
                    break;
            }
        }

        /// <summary>Donne le focus à la ligne de saisie si une saisie est en attente.</summary>
        public void ActiverSaisie()
        {
            if (_ligneSaisie.Visible) _saisie.Focus();
        }

        public void AppliquerTheme(Theme t)
        {
            _theme = t;
            BackColor = t.EditeurFond;
            _sortie.BackColor = t.EditeurFond;
            _sortie.ForeColor = t.EditeurTexte;
            _ligneSaisie.BackColor = t.FondBarre;
            _invite.ForeColor = t.Accent;
            _aideSaisie.ForeColor = t.TexteSecondaire;
            _saisie.BackColor = t.FondSaisie;
            _saisie.ForeColor = t.Texte;
            // Recolorer le texte déjà écrit
            string texte = _sortie.Text;
            if (texte.Length > 0)
            {
                _sortie.SelectAll();
                _sortie.SelectionColor = t.EditeurTexte;
                _sortie.SelectionStart = _sortie.TextLength;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _minuterie.Dispose();
                _saisieValidee.Set();
                _saisieValidee.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}

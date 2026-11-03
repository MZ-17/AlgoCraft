using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Fenêtre d'exécution pédagogique pas-à-pas.
    /// Utilise son propre interpréteur dédié — aucun état partagé avec MainForm.
    /// </summary>
    public sealed class FormPasAPas : Form
    {
        // ── Contrôles ─────────────────────────────────────────────────────────
        private readonly RichTextBox  _rtbCode       = new RichTextBox();
        private readonly DataGridView _dgvVariables  = new DataGridView();
        private readonly RichTextBox  _rtbConsole    = new RichTextBox();
        private readonly Button       _btnEtape      = new Button();
        private readonly Button       _btnContinuer  = new Button();
        private readonly Button       _btnArreter    = new Button();
        private readonly Label        _lblEtape      = new Label();
        private readonly Label        _lblStatut     = new Label();
        private readonly SplitContainer _splitH      = new SplitContainer();
        private readonly SplitContainer _splitV      = new SplitContainer();

        // ── État ──────────────────────────────────────────────────────────────
        private readonly bool   _estEnAnglais;
        private readonly string _codeSource;
        private readonly string[] _lignesCode;

        // Interpréteur DÉDIÉ créé au démarrage — indépendant de MainForm
        private Interpreteur _interpLocal;
        private CancellationTokenSource _cts;

        private int  _etapeNum    = 0;
        private int  _dernierIndex = -1;
        private bool _termine     = false;

        // ── Couleurs ──────────────────────────────────────────────────────────
        private static readonly Color FOND       = Color.FromArgb(24, 26, 36);
        private static readonly Color FOND_CLAIR = Color.FromArgb(35, 40, 54);
        private static readonly Color ACCENT     = Color.FromArgb(0, 200, 170);
        private static readonly Color TEXTE      = Color.FromArgb(220, 230, 245);
        private static readonly Color ROUGE_ERR  = Color.FromArgb(220, 60, 60);

        // ── Constructeur ──────────────────────────────────────────────────────
        /// <param name="estEnAnglais">Langue de l'interpréteur (même que MainForm).</param>
        /// <param name="codeSource">Code à exécuter.</param>
        /// <param name="consoleSource">Copie initiale de la console principale (optionnel).</param>
        public FormPasAPas(bool estEnAnglais, string codeSource, RichTextBox consoleSource)
        {
            _estEnAnglais = estEnAnglais;
            _codeSource   = codeSource ?? "";
            _lignesCode   = _codeSource.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');

            InitialiserFormulaire();
            ChargerCode();

            if (consoleSource != null && !string.IsNullOrWhiteSpace(consoleSource.Text))
                _rtbConsole.Text = consoleSource.Text;

            this.FormClosing += (s, e) => Arreter();
        }

        // ── Initialisation UI ─────────────────────────────────────────────────
        private void InitialiserFormulaire()
        {
            this.Text          = "AlgoCraft — Exécution Pas-à-Pas Pédagogique";
            this.Size          = new Size(1100, 720);
            this.MinimumSize   = new Size(800, 500);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor     = FOND;
            this.ForeColor     = TEXTE;
            this.Font          = new Font("Segoe UI", 9f);

            // ── Barre d'outils ─────────────────────────────────────────────
            var barre = new Panel { Height = 56, Dock = DockStyle.Top, BackColor = FOND_CLAIR, Padding = new Padding(8) };

            StylerBouton(_btnEtape,    "▶  Étape suivante  (F10)", ACCENT,           Color.Black);
            StylerBouton(_btnContinuer,"▶▶ Continuer  (F5)",       Color.DodgerBlue,  Color.White);
            StylerBouton(_btnArreter,  "⬛ Arrêter  (Echap)",       ROUGE_ERR,         Color.White);
            _btnEtape.Width    = 180;
            _btnContinuer.Width = 150;
            _btnArreter.Width  = 150;

            _lblEtape.AutoSize = true; _lblEtape.ForeColor = ACCENT;
            _lblEtape.Font     = new Font("Segoe UI Semibold", 10f);
            _lblEtape.Text     = "Étape 0"; _lblEtape.Left = 500; _lblEtape.Top = 16;

            _lblStatut.AutoSize = true; _lblStatut.ForeColor = TEXTE;
            _lblStatut.Font     = new Font("Segoe UI", 9f, FontStyle.Italic);
            _lblStatut.Text     = "Prêt — appuyez sur F10 pour démarrer";
            _lblStatut.Left     = 660; _lblStatut.Top = 18;

            int x = 10;
            foreach (var btn in new[] { _btnEtape, _btnContinuer, _btnArreter })
            { btn.Left = x; btn.Top = 10; x += btn.Width + 8; barre.Controls.Add(btn); }
            barre.Controls.Add(_lblEtape);
            barre.Controls.Add(_lblStatut);

            // ── Code ──────────────────────────────────────────────────────
            _rtbCode.Dock = DockStyle.Fill; _rtbCode.BackColor = FOND; _rtbCode.ForeColor = TEXTE;
            _rtbCode.Font = new Font("Consolas", 10f); _rtbCode.ReadOnly = true;
            _rtbCode.BorderStyle = BorderStyle.None; _rtbCode.WordWrap = false;
            _rtbCode.ScrollBars = RichTextBoxScrollBars.Both;
            var panelCode = new Panel { Dock = DockStyle.Fill };
            panelCode.Controls.Add(_rtbCode); panelCode.Controls.Add(CreerLabelSection("Code source"));

            // ── Variables ─────────────────────────────────────────────────
            _dgvVariables.Dock = DockStyle.Fill;
            _dgvVariables.BackgroundColor = FOND_CLAIR;
            _dgvVariables.GridColor       = Color.FromArgb(50, 60, 80);
            _dgvVariables.ForeColor       = TEXTE;
            _dgvVariables.DefaultCellStyle.BackColor          = FOND_CLAIR;
            _dgvVariables.DefaultCellStyle.ForeColor          = TEXTE;
            _dgvVariables.DefaultCellStyle.SelectionBackColor = ACCENT;
            _dgvVariables.DefaultCellStyle.SelectionForeColor = Color.Black;
            _dgvVariables.ColumnHeadersDefaultCellStyle.BackColor = FOND;
            _dgvVariables.ColumnHeadersDefaultCellStyle.ForeColor = ACCENT;
            _dgvVariables.ColumnHeadersDefaultCellStyle.Font      = new Font("Segoe UI Semibold", 9f);
            _dgvVariables.RowHeadersVisible = false;
            _dgvVariables.AllowUserToAddRows    = false;
            _dgvVariables.AllowUserToDeleteRows = false;
            _dgvVariables.ReadOnly              = true;
            _dgvVariables.SelectionMode         = DataGridViewSelectionMode.FullRowSelect;
            _dgvVariables.AutoSizeColumnsMode   = DataGridViewAutoSizeColumnsMode.Fill;
            _dgvVariables.BorderStyle           = BorderStyle.None;
            _dgvVariables.Columns.Add("nom",    "Variable");
            _dgvVariables.Columns.Add("valeur", "Valeur");
            _dgvVariables.Columns["nom"].FillWeight    = 40;
            _dgvVariables.Columns["valeur"].FillWeight = 60;
            var panelVars = new Panel { Dock = DockStyle.Fill };
            panelVars.Controls.Add(_dgvVariables); panelVars.Controls.Add(CreerLabelSection("Inspecteur de variables"));

            // ── Console ───────────────────────────────────────────────────
            _rtbConsole.Dock = DockStyle.Fill;
            _rtbConsole.BackColor = Color.FromArgb(15, 17, 25);
            _rtbConsole.ForeColor = Color.FromArgb(0, 230, 150);
            _rtbConsole.Font      = new Font("Consolas", 10f);
            _rtbConsole.ReadOnly  = true; _rtbConsole.BorderStyle = BorderStyle.None;
            var panelConsole = new Panel { Dock = DockStyle.Fill };
            panelConsole.Controls.Add(_rtbConsole); panelConsole.Controls.Add(CreerLabelSection("Sortie"));

            // ── Splits ────────────────────────────────────────────────────
            _splitV.Dock = DockStyle.Fill; _splitV.Orientation = Orientation.Horizontal;
            _splitV.SplitterDistance = 260;
            _splitV.Panel1.Controls.Add(panelVars);   _splitV.Panel1.BackColor = FOND_CLAIR;
            _splitV.Panel2.Controls.Add(panelConsole); _splitV.Panel2.BackColor = Color.FromArgb(15, 17, 25);

            _splitH.Dock = DockStyle.Fill; _splitH.Orientation = Orientation.Vertical;
            _splitH.SplitterDistance = 560;
            _splitH.Panel1.Controls.Add(panelCode); _splitH.Panel1.BackColor = FOND;
            _splitH.Panel2.Controls.Add(_splitV);   _splitH.Panel2.BackColor = FOND_CLAIR;

            this.Controls.Add(_splitH);
            this.Controls.Add(barre);

            // ── Raccourcis ────────────────────────────────────────────────
            this.KeyPreview = true;
            this.KeyDown   += (s, e) =>
            {
                if      (e.KeyCode == Keys.F10)    { e.Handled = true; _btnEtape_Click();    }
                else if (e.KeyCode == Keys.F5)     { e.Handled = true; _btnContinuer_Click(); }
                else if (e.KeyCode == Keys.Escape) { e.Handled = true; Arreter();             }
            };
            _btnEtape.Click    += (s, e) => _btnEtape_Click();
            _btnContinuer.Click += (s, e) => _btnContinuer_Click();
            _btnArreter.Click  += (s, e) => Arreter();
        }

        private static Label CreerLabelSection(string texte) => new Label
        {
            Text = texte, Dock = DockStyle.Top, Height = 24,
            BackColor = Color.FromArgb(30, 35, 50), ForeColor = Color.FromArgb(140, 170, 210),
            Font = new Font("Segoe UI Semibold", 8.5f),
            TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(6, 0, 0, 0)
        };

        private static void StylerBouton(Button btn, string texte, Color fond, Color fore)
        {
            btn.Text = texte; btn.BackColor = fond; btn.ForeColor = fore;
            btn.FlatStyle = FlatStyle.Flat; btn.FlatAppearance.BorderSize = 0;
            btn.Height = 34; btn.Font = new Font("Segoe UI Semibold", 9f); btn.Cursor = Cursors.Hand;
        }

        // ── Chargement du code source ─────────────────────────────────────────
        private void ChargerCode()
        {
            _rtbCode.Clear();
            for (int i = 0; i < _lignesCode.Length; i++)
            {
                _rtbCode.SelectionColor = Color.FromArgb(80, 100, 130);
                _rtbCode.AppendText($"{(i + 1),4}  ");
                _rtbCode.SelectionColor = TEXTE;
                _rtbCode.AppendText(_lignesCode[i] + "\n");
            }
        }

        // ── Démarrage de l'exécution ──────────────────────────────────────────
        /// <summary>
        /// Crée un interpréteur frais et lance l'exécution sur un thread de fond.
        /// </summary>
        public void DemarrerExecution()
        {
            // Nouvel interpréteur dédié — pas de partage avec MainForm
            _cts        = new CancellationTokenSource();
            _interpLocal = new Interpreteur(_rtbConsole, null, _estEnAnglais);

            _interpLocal.AvantExecutionLigne += OnAvantExecutionLigne;
            _interpLocal.LigneEnErreur       += OnLigneEnErreur;

            // Thread dédié : STA pour les boîtes de saisie de Lire, et grande pile pour la récursivité
            var execution = new Thread(() =>
            {
                try
                {
                    _interpLocal.ActiverModePasAPas(true, _cts.Token);
                    _interpLocal.Executer(_codeSource);
                }
                catch (OperationCanceledException)
                { /* annulation normale */ }
                catch (Exception ex)
                {
                    InvokerUI(() => AjouterConsole("Erreur : " + ex.Message + "\n", ROUGE_ERR));
                }
                finally
                {
                    _interpLocal.ActiverModePasAPas(false);
                    _interpLocal.AvantExecutionLigne -= OnAvantExecutionLigne;
                    _interpLocal.LigneEnErreur       -= OnLigneEnErreur;
                    InvokerUI(() =>
                    {
                        if (!_termine)
                            MarquerTermine(_cts.IsCancellationRequested
                                ? "Arrêté par l'utilisateur"
                                : "Exécution terminée");
                    });
                }
            }, 64 * 1024 * 1024);
            execution.IsBackground = true;
            execution.SetApartmentState(ApartmentState.STA);
            execution.Start();
        }

        // Helper : exécute une action sur le thread UI, en ignorant si le form est déjà détruit.
        private void InvokerUI(Action action)
        {
            if (this.IsDisposed || !this.IsHandleCreated) return;
            try
            {
                this.BeginInvoke((Action)(() =>
                {
                    if (!this.IsDisposed) action();
                }));
            }
            catch (ObjectDisposedException) { }
            catch (InvalidOperationException) { }
        }

        // ── Événements de l'interpréteur ──────────────────────────────────────
        private void OnAvantExecutionLigne(int index, string ligne, Dictionary<string, string> variables)
        {
            // Snapshot des variables capturé AVANT l'appel BeginInvoke (thread d'exécution)
            var snap = variables;
            InvokerUI(() =>
            {
                SurlignerLigne(index);
                MettreAJourVariables(snap);
                _etapeNum++;
                _lblEtape.Text  = $"Étape {_etapeNum}";
                _lblStatut.Text = $"→  Ligne {index + 1} : {ligne.Trim()}";
                if (!_termine)
                {
                    _btnEtape.Enabled     = true;
                    _btnContinuer.Enabled = true;
                }
            });
        }

        private void OnLigneEnErreur(int index, string message)
        {
            InvokerUI(() =>
            {
                RecolorerLigne(index, Color.White, Color.FromArgb(180, 40, 40));
                _lblStatut.ForeColor = ROUGE_ERR;
                _lblStatut.Text = $"Erreur ligne {index + 1} : {message}";
                MarquerTermine("Arrêté sur erreur");
            });
        }

        // ── Mise en évidence de la ligne ──────────────────────────────────────
        private void SurlignerLigne(int index)
        {
            if (_dernierIndex >= 0) RecolorerLigne(_dernierIndex, TEXTE, FOND);
            _dernierIndex = index;
            RecolorerLigne(index, Color.Black, Color.FromArgb(255, 215, 50));
            int charPos = _rtbCode.GetFirstCharIndexFromLine(index);
            if (charPos >= 0) { _rtbCode.SelectionStart = charPos; _rtbCode.ScrollToCaret(); }
        }

        private void RecolorerLigne(int idx, Color fore, Color back)
        {
            if (idx < 0 || idx >= _rtbCode.Lines.Length) return;
            int debut = _rtbCode.GetFirstCharIndexFromLine(idx);
            int fin   = (idx + 1 < _rtbCode.Lines.Length)
                        ? _rtbCode.GetFirstCharIndexFromLine(idx + 1) - 1
                        : _rtbCode.TextLength;
            _rtbCode.SelectionStart  = debut;
            _rtbCode.SelectionLength = Math.Max(0, fin - debut);
            _rtbCode.SelectionColor     = fore;
            _rtbCode.SelectionBackColor = back;
            _rtbCode.SelectionStart = _rtbCode.TextLength;
        }

        // ── Inspecteur de variables ───────────────────────────────────────────
        private void MettreAJourVariables(Dictionary<string, string> etat)
        {
            _dgvVariables.Rows.Clear();
            foreach (var kv in etat.OrderBy(x => x.Key))
            {
                var parts = kv.Value.Split(new[] { " = " }, 2, StringSplitOptions.None);
                string val = parts.Length >= 2 ? parts[1].Trim() : kv.Value;
                int row = _dgvVariables.Rows.Add(kv.Key, val);
                _dgvVariables.Rows[row].Cells["nom"].Style.ForeColor = ACCENT;
                if (!string.IsNullOrWhiteSpace(val) && val != "(non initialisé)")
                    _dgvVariables.Rows[row].DefaultCellStyle.BackColor = Color.FromArgb(40, 55, 45);
            }
        }

        // ── Boutons ────────────────────────────────────────────────────────────
        private void _btnEtape_Click()
        {
            if (_termine || _interpLocal == null) return;
            // Désactiver jusqu'à la prochaine notification OnAvantExecutionLigne
            _btnEtape.Enabled     = false;
            _btnContinuer.Enabled = false;
            _interpLocal.EtapeSuivante();
        }

        private void _btnContinuer_Click()
        {
            if (_termine || _interpLocal == null) return;
            _btnEtape.Enabled     = false;
            _btnContinuer.Enabled = false;
            _lblStatut.Text       = "Exécution en cours...";
            _interpLocal.ContinuerSansPause();
        }

        private void Arreter()
        {
            if (_cts == null || _cts.IsCancellationRequested) return;
            _cts.Cancel();
            // Le SemaphoreSlim.Wait(token) dans NotifierEtape lève OperationCanceledException
            // dès que le token est annulé → le thread se débloque automatiquement.
            // On libère aussi le sémaphore au cas où le thread est bloqué avant le Wait.
            _interpLocal?.ContinuerSansPause();
            MarquerTermine("Arrêté par l'utilisateur");
        }

        private void MarquerTermine(string message)
        {
            _termine              = true;
            _btnEtape.Enabled     = false;
            _btnContinuer.Enabled = false;
            _btnArreter.Enabled   = false;
            _lblStatut.Text       = message;
            _lblStatut.ForeColor  = Color.FromArgb(180, 200, 180);
        }

        // ── Console de sortie ─────────────────────────────────────────────────
        public void AjouterConsole(string texte, Color? couleur = null)
        {
            _rtbConsole.SelectionColor = couleur ?? Color.FromArgb(0, 230, 150);
            _rtbConsole.AppendText(texte);
            _rtbConsole.ScrollToCaret();
        }

        // ── Nettoyage ─────────────────────────────────────────────────────────
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (_interpLocal != null)
            {
                _interpLocal.AvantExecutionLigne -= OnAvantExecutionLigne;
                _interpLocal.LigneEnErreur       -= OnLigneEnErreur;
            }
            _cts?.Cancel();
            base.OnFormClosed(e);
        }
    }
}

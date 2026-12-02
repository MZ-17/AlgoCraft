using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using AlgoCraft.Core.Execution;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Fenêtre d'exécution pédagogique pas-à-pas.
    /// Utilise son propre interpréteur dédié — aucun état partagé avec MainForm.
    /// Version 4 : onglet « Tableau de suivi » (une ligne par instruction exécutée, une colonne par variable,
    /// valeurs modifiées mises en évidence ; copie et export CSV) et prise en compte des points d'arrêt de l'éditeur
    /// (« Continuer » s'arrête au prochain point d'arrêt).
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

        // ── Tableau de suivi ──────────────────────────────────────────────────
        private readonly DataGridView _dgvTrace       = new DataGridView();
        private readonly Panel        _panelVariables = new Panel { Dock = DockStyle.Fill };
        private readonly Panel        _panelTrace     = new Panel { Dock = DockStyle.Fill, Visible = false };
        private readonly Button       _ongletVars     = new Button();
        private readonly Button       _ongletTrace    = new Button();
        private readonly Button       _btnCopierTrace = new Button();
        private readonly Button       _btnExporterTrace = new Button();
        private readonly Label        _lblTraceNote   = new Label();

        // ── Version 5 : onglets Mémoire / Tableaux / Appels et retour en arrière ──
        private readonly Button _ongletMemoire = new Button(), _ongletTableaux = new Button(), _ongletAppels = new Button();
        private readonly PanneauMemoire _panneauMemoire = new PanneauMemoire { Visible = false };
        private readonly PanneauTableaux _panneauTableaux = new PanneauTableaux { Visible = false };
        private readonly TreeView _arbreAppels = new TreeView { Dock = DockStyle.Fill, Visible = false };
        private readonly Button _btnRetour = new Button();
        private readonly ToolTip _bulleRetour = new ToolTip();
        private int _ongletActif;
        private readonly object _verrouAcces = new object();
        private Dictionary<TableauValeur, (HashSet<int> lues, HashSet<int> ecrites)> _acces = new Dictionary<TableauValeur, (HashSet<int>, HashSet<int>)>();
        private Thread _threadExecution;
        private int _generation;          // change à chaque relance : l'ancien fil n'écrit plus dans la fenêtre
        private List<string> _saisiesRejeu;
        private List<long> _pausesRejeu;
        private int _graine = Rejeu.NouvelleGraine();
        private long _cibleRejeu;
        private string _consoleInitiale = "";

        /// <summary>Fichier .agc de l'algorithme (Importer et fichiers texte), null s'il n'est pas enregistré.</summary>
        public string CheminFichier { get; set; }
        private readonly Dictionary<string, string> _dernieresValeurs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private (int index, string ligne)? _instructionPrecedente;
        private int _numeroTrace;
        private Font _policeTraceGras;
        private readonly HashSet<int> _pointsArret;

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
        public FormPasAPas(bool estEnAnglais, string codeSource, RichTextBox consoleSource, IEnumerable<int> pointsArret = null)
        {
            _pointsArret = new HashSet<int>(pointsArret ?? Enumerable.Empty<int>());
            _estEnAnglais = estEnAnglais;
            _codeSource   = codeSource ?? "";
            _lignesCode   = _codeSource.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');

            InitialiserFormulaire();
            ChargerCode();

            if (consoleSource != null && !string.IsNullOrWhiteSpace(consoleSource.Text))
                _rtbConsole.Text = _consoleInitiale = consoleSource.Text;

            this.FormClosing += (s, e) => Arreter();
        }

        // ── Initialisation UI ─────────────────────────────────────────────────
        private void InitialiserFormulaire()
        {
            this.Text          = Libelles.Tr("AlgoCraft — Exécution Pas-à-Pas Pédagogique", "AlgoCraft — Step-by-step execution");
            this.Size          = new Size(1100, 720);
            this.MinimumSize   = new Size(800, 500);
            Adaptatif.Activer(this);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor     = FOND;
            this.ForeColor     = TEXTE;
            this.Font          = new Font("Segoe UI", 9f);

            // ── Barre d'outils ─────────────────────────────────────────────
            var barre = new Panel { Height = 56, Dock = DockStyle.Top, BackColor = FOND_CLAIR, Padding = new Padding(8) };

            StylerBouton(_btnEtape,    Libelles.Tr("▶  Étape suivante  (F10)", "▶  Next step  (F10)"), ACCENT,           Color.Black);
            StylerBouton(_btnContinuer,Libelles.Tr("▶▶ Continuer  (F5)", "▶▶ Continue  (F5)"),       Color.DodgerBlue,  Color.White);
            StylerBouton(_btnArreter,  Libelles.Tr("⬛ Arrêter  (Echap)", "⬛ Stop  (Esc)"),       ROUGE_ERR,         Color.White);
            StylerBouton(_btnRetour, Libelles.Tr("◀  Retour  (Maj+F10)", "◀  Back  (Shift+F10)"), Color.FromArgb(90, 100, 130), Color.White);
            _btnRetour.Width = 150;
            _btnRetour.Enabled = false;
            _bulleRetour.SetToolTip(_btnRetour, Libelles.Tr("Revenir à l'étape précédente (l'algorithme est rejoué avec les mêmes saisies)",
                                                           "Go back one step (the algorithm is replayed with the same inputs)"));
            _btnEtape.Width    = 180;
            _btnContinuer.Width = 150;
            _btnArreter.Width  = 150;

            _lblEtape.AutoSize = true; _lblEtape.ForeColor = ACCENT;
            _lblEtape.Font     = new Font("Segoe UI Semibold", 10f);
            _lblEtape.Text     = Libelles.Tr("Étape 0", "Step 0"); _lblEtape.Left = 500; _lblEtape.Top = 16;

            _lblStatut.AutoSize = true; _lblStatut.ForeColor = TEXTE;
            _lblStatut.Font     = new Font("Segoe UI", 9f, FontStyle.Italic);
            _lblStatut.Text     = Libelles.Tr("Prêt — appuyez sur F10 pour démarrer", "Ready — press F10 to start");
            _lblStatut.Left     = 660; _lblStatut.Top = 18;

            int x = 10;
            _lblEtape.Left = 660; _lblStatut.Left = 820;
            foreach (var btn in new[] { _btnRetour, _btnEtape, _btnContinuer, _btnArreter })
            { btn.Left = x; btn.Top = 10; x += btn.Width + 8; barre.Controls.Add(btn); }
            barre.Controls.Add(_lblEtape);
            barre.Controls.Add(_lblStatut);

            // ── Code ──────────────────────────────────────────────────────
            _rtbCode.Dock = DockStyle.Fill; _rtbCode.BackColor = FOND; _rtbCode.ForeColor = TEXTE;
            _rtbCode.Font = new Font("Consolas", 10f); _rtbCode.ReadOnly = true;
            _rtbCode.BorderStyle = BorderStyle.None; _rtbCode.WordWrap = false;
            _rtbCode.ScrollBars = RichTextBoxScrollBars.Both;
            var panelCode = new Panel { Dock = DockStyle.Fill };
            panelCode.Controls.Add(_rtbCode); panelCode.Controls.Add(CreerLabelSection(Libelles.Tr("Code source", "Source code")));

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
            _dgvVariables.Columns.Add("valeur", Libelles.Tr("Valeur", "Value"));
            _dgvVariables.Columns["nom"].FillWeight    = 40;
            _dgvVariables.Columns["valeur"].FillWeight = 60;
            var panelVars = new Panel { Dock = DockStyle.Fill };
            _panelVariables.Controls.Add(_dgvVariables);
            ConfigurerTrace();
            _arbreAppels.BackColor = FOND_CLAIR; _arbreAppels.ForeColor = TEXTE; _arbreAppels.BorderStyle = BorderStyle.None;
            _arbreAppels.Font = new Font("Consolas", 9.5f); _arbreAppels.ShowLines = true;
            panelVars.Controls.Add(_panneauMemoire);
            panelVars.Controls.Add(_panneauTableaux);
            panelVars.Controls.Add(_arbreAppels);
            panelVars.Controls.Add(_panelTrace);
            panelVars.Controls.Add(_panelVariables);
            panelVars.Controls.Add(CreerEnTeteOnglets());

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
            _splitV.SplitterDistance = 340;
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
                if      (e.KeyData == (Keys.Shift | Keys.F10)) { e.Handled = true; Revenir(); }
                else if (e.KeyCode == Keys.F10)    { e.Handled = true; _btnEtape_Click();    }
                else if (e.KeyCode == Keys.F5)     { e.Handled = true; _btnContinuer_Click(); }
                else if (e.KeyCode == Keys.Escape) { e.Handled = true; Arreter();             }
            };
            _btnEtape.Click    += (s, e) => _btnEtape_Click();
            _btnContinuer.Click += (s, e) => _btnContinuer_Click();
            _btnArreter.Click  += (s, e) => Arreter();
            _btnRetour.Click   += (s, e) => Revenir();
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
                _rtbCode.AppendText($"{(i + 1),4}");
                // Point d'arrêt de l'éditeur : rond rouge devant le numéro de ligne
                _rtbCode.SelectionColor = ROUGE_ERR;
                _rtbCode.AppendText(_pointsArret.Contains(i + 1) ? " ● " : "   ");
                _rtbCode.SelectionColor = TEXTE;
                _rtbCode.AppendText(_lignesCode[i] + "\n");
            }
            if (_pointsArret.Count > 0)
                _lblStatut.Text = Libelles.Tr($"Prêt — {_pointsArret.Count} point(s) d'arrêt : F10 pour avancer ligne par ligne, F5 pour aller au prochain point d'arrêt", $"Ready — {_pointsArret.Count} breakpoint(s): F10 to go line by line, F5 to go to the next breakpoint");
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
            int generation = ++_generation;
            var interp = _interpLocal;
            var cts = _cts;
            interp.CheminFichier = CheminFichier;
            interp.ObserverAppels = true;
            interp.Graine = _graine;
            interp.AccesTableau = a =>
            {
                lock (_verrouAcces)
                {
                    if (!_acces.TryGetValue(a.Tableau, out var ens)) _acces[a.Tableau] = ens = (new HashSet<int>(), new HashSet<int>());
                    (a.Ecriture ? ens.ecrites : ens.lues).Add(a.Rang);
                }
            };
            if (_cibleRejeu > 0) { interp.Saisies = _saisiesRejeu; interp.RejouerJusqua = _cibleRejeu; }

            _interpLocal.AvantExecutionLigne += OnAvantExecutionLigne;
            _interpLocal.LigneEnErreur       += OnLigneEnErreur;
            _interpLocal.InstructionTracee   += OnInstructionTracee;
            _interpLocal.DefinirPointsArret(_pointsArret);

            // Thread dédié : STA pour les boîtes de saisie de Lire, et grande pile pour la récursivité
            var execution = new Thread(() =>
            {
                try
                {
                    interp.ActiverModePasAPas(true, cts.Token);
                    interp.Executer(_codeSource);
                }
                catch (OperationCanceledException)
                { /* annulation normale */ }
                catch (Exception ex)
                {
                    if (generation == _generation) InvokerUI(() => AjouterConsole(Libelles.Tr("Erreur : ", "Error: ") + ex.Message + "\n", ROUGE_ERR));
                }
                finally
                {
                    interp.ActiverModePasAPas(false);
                    interp.AvantExecutionLigne -= OnAvantExecutionLigne;
                    interp.LigneEnErreur       -= OnLigneEnErreur;
                    interp.InstructionTracee   -= OnInstructionTracee;
                }
                // Une relance (retour en arrière) a remplacé ce fil : il ne touche plus à la fenêtre
                if (generation != _generation) return;
                {
                    // État final (lu sur le thread d'exécution) : dernière ligne du tableau de suivi
                    Dictionary<string, string> etatFinal = null;
                    try { etatFinal = interp.GetEtatVariables(); } catch (Exception) { }
                    bool tronque = interp.TraceTronquee;
                    InvokerUI(() => TerminerTrace(etatFinal, tronque));
                    InvokerUI(() =>
                    {
                        if (!_termine)
                            MarquerTermine(cts.IsCancellationRequested
                                ? Libelles.Tr("Arrêté par l'utilisateur", "Stopped by the user")
                                : Libelles.Tr("Exécution terminée", "Execution finished"));
                    });
                }
            }, 64 * 1024 * 1024);
            execution.IsBackground = true;
            execution.SetApartmentState(ApartmentState.STA);
            _threadExecution = execution;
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
            // Version 5 : mémoire, tableaux et arbre des appels figés maintenant (les valeurs changeront ensuite)
            InstantaneMemoire memoire = null; NoeudFige arbre = null;
            bool retourPossible = false;
            try
            {
                Dictionary<TableauValeur, (HashSet<int>, HashSet<int>)> acces;
                lock (_verrouAcces) { acces = _acces; _acces = new Dictionary<TableauValeur, (HashSet<int>, HashSet<int>)>(); }
                memoire = InstantaneMemoire.Prendre(_interpLocal.PileAppels(), acces, _estEnAnglais);
                arbre = NoeudFige.Copier(_interpLocal.ArbreAppels);
                retourPossible = _interpLocal.Pauses.Count >= 2 && Rejeu.Impossible(_interpLocal.DernierProgramme, _estEnAnglais) == null;
            }
            catch (Exception ex) { Journal.Avertir("Instantané du pas-à-pas", ex); }
            InvokerUI(() =>
            {
                SurlignerLigne(index);
                MettreAJourVariables(snap);
                if (memoire != null) { _panneauMemoire.Afficher(memoire); _panneauTableaux.Afficher(memoire); }
                arbre?.Remplir(_arbreAppels);
                _btnRetour.Enabled = retourPossible && !_termine;
                if (_panelTrace.Visible && _dgvTrace.Rows.Count > 0) _dgvTrace.FirstDisplayedScrollingRowIndex = _dgvTrace.Rows.Count - 1;
                _etapeNum = Math.Max(1, _interpLocal?.Pauses.Count ?? (_etapeNum + 1));
                _lblEtape.Text  = Libelles.Tr($"Étape {_etapeNum}", $"Step {_etapeNum}");
                _lblStatut.Text = Libelles.Tr($"→  Ligne {index + 1} : {ligne.Trim()}", $"→  Line {index + 1}: {ligne.Trim()}");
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
                _lblStatut.Text = Libelles.Tr($"Erreur ligne {index + 1} : {message}", $"Error on line {index + 1}: {message}");
                MarquerTermine(Libelles.Tr("Arrêté sur erreur", "Stopped on an error"));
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
            _lblStatut.Text       = _pointsArret.Count > 0 ? Libelles.Tr("Exécution jusqu'au prochain point d'arrêt...", "Running to the next breakpoint...") : Libelles.Tr("Exécution en cours...", "Running...");
            _interpLocal.ContinuerSansPause();
        }

        // ── Tableau de suivi ──────────────────────────────────────────────────

        private Control CreerEnTeteOnglets()
        {
            var entete = new Panel { Dock = DockStyle.Top, Height = 30, BackColor = Color.FromArgb(30, 35, 50) };
            void Onglet(Button b, string texte, int x)
            {
                b.Text = texte; b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderSize = 0; b.Cursor = Cursors.Hand;
                b.Font = new Font("Segoe UI Semibold", 8.75f); b.Height = 30; b.Width = 150; b.Left = x; b.Top = 0;
                b.ForeColor = Color.FromArgb(140, 170, 210); b.BackColor = Color.FromArgb(30, 35, 50);
                entete.Controls.Add(b);
            }
            Onglet(_ongletVars, Libelles.Tr("Variables", "Variables"), 0);
            Onglet(_ongletTrace, Libelles.Tr("Suivi", "Trace"), 90);
            Onglet(_ongletMemoire, Libelles.Tr("Mémoire", "Memory"), 180);
            Onglet(_ongletTableaux, Libelles.Tr("Tableaux", "Arrays"), 270);
            Onglet(_ongletAppels, Libelles.Tr("Appels", "Calls"), 360);
            foreach (var b in new[] { _ongletVars, _ongletTrace, _ongletMemoire, _ongletTableaux, _ongletAppels }) b.Width = 90;
            _ongletVars.Click += (s, e) => AfficherOnglet(0);
            _ongletTrace.Click += (s, e) => AfficherOnglet(1);
            _ongletMemoire.Click += (s, e) => AfficherOnglet(2);
            _ongletTableaux.Click += (s, e) => AfficherOnglet(3);
            _ongletAppels.Click += (s, e) => AfficherOnglet(4);

            void Action(Button b, string texte, string bulle)
            {
                b.Text = texte; b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderSize = 0; b.Cursor = Cursors.Hand;
                b.Font = new Font("Segoe UI", 8.5f); b.Height = 24; b.AutoSize = true; b.Top = 3; b.Dock = DockStyle.Right;
                b.ForeColor = TEXTE; b.BackColor = Color.FromArgb(45, 52, 70); b.Visible = false;
                new ToolTip().SetToolTip(b, bulle);
                entete.Controls.Add(b);
            }
            Action(_btnExporterTrace, Libelles.Tr("Exporter CSV…", "Export CSV…"), Libelles.Tr("Enregistrer le tableau de suivi (ouvrable dans Excel)", "Save the trace table (opens in Excel)"));
            Action(_btnCopierTrace, Libelles.Tr("Copier", "Copy"), Libelles.Tr("Copier le tableau (à coller dans Excel ou Word)", "Copy the table (to paste into Excel or Word)"));
            _btnCopierTrace.Click += (s, e) => CopierTrace();
            _btnExporterTrace.Click += (s, e) => ExporterTrace();
            AfficherOnglet(0);
            return entete;
        }

        private void AfficherOnglet(bool trace) => AfficherOnglet(trace ? 1 : 0);

        /// <summary>0 Variables, 1 Suivi, 2 Mémoire, 3 Tableaux, 4 Appels.</summary>
        private void AfficherOnglet(int onglet)
        {
            _ongletActif = onglet;
            bool trace = onglet == 1;
            _panelVariables.Visible = onglet == 0;
            _panelTrace.Visible = trace;
            _panneauMemoire.Visible = onglet == 2;
            _panneauTableaux.Visible = onglet == 3;
            _arbreAppels.Visible = onglet == 4;
            _btnCopierTrace.Visible = _btnExporterTrace.Visible = trace;
            var onglets = new[] { _ongletVars, _ongletTrace, _ongletMemoire, _ongletTableaux, _ongletAppels };
            foreach (var (b, actif) in onglets.Select((b, i) => (b, i == onglet)))
            {
                b.BackColor = actif ? FOND_CLAIR : Color.FromArgb(30, 35, 50);
                b.ForeColor = actif ? ACCENT : Color.FromArgb(140, 170, 210);
            }
            if (trace && _dgvTrace.Rows.Count > 0) _dgvTrace.FirstDisplayedScrollingRowIndex = _dgvTrace.Rows.Count - 1;
        }

        private void ConfigurerTrace()
        {
            var g = _dgvTrace;
            g.Dock = DockStyle.Fill;
            g.BackgroundColor = FOND_CLAIR;
            g.GridColor = Color.FromArgb(50, 60, 80);
            g.BorderStyle = BorderStyle.None;
            g.DefaultCellStyle.BackColor = FOND_CLAIR;
            g.DefaultCellStyle.ForeColor = Color.FromArgb(120, 135, 160);   // valeur inchangée : discrète
            g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(55, 70, 95);
            g.DefaultCellStyle.SelectionForeColor = TEXTE;
            g.DefaultCellStyle.Font = new Font("Consolas", 9.5f);
            g.ColumnHeadersDefaultCellStyle.BackColor = FOND;
            g.ColumnHeadersDefaultCellStyle.ForeColor = ACCENT;
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9f);
            g.EnableHeadersVisualStyles = false;
            g.RowHeadersVisible = false;
            g.AllowUserToAddRows = g.AllowUserToDeleteRows = g.AllowUserToResizeRows = false;
            g.ReadOnly = true;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            g.ClipboardCopyMode = DataGridViewClipboardCopyMode.EnableAlwaysIncludeHeaderText;
            g.Columns.Add("num", "N°");
            g.Columns.Add("ligne", Libelles.Tr("Ligne", "Line"));
            g.Columns.Add("instruction", Libelles.Tr("Instruction exécutée", "Executed instruction"));
            g.Columns["num"].Width = 48;
            g.Columns["ligne"].Width = 52;
            g.Columns["instruction"].Width = 230;
            foreach (DataGridViewColumn c in g.Columns) { c.SortMode = DataGridViewColumnSortMode.NotSortable; c.DefaultCellStyle.ForeColor = TEXTE; }
            g.Columns["instruction"].DefaultCellStyle.Font = new Font("Consolas", 9.5f);
            g.CellDoubleClick += (s, e) =>
            {
                // Double-clic : la ligne correspondante est surlignée dans le code
                if (e.RowIndex >= 0 && int.TryParse(Convert.ToString(g.Rows[e.RowIndex].Cells["ligne"].Value), out int l)) SurlignerLigne(l - 1);
            };
            _policeTraceGras = new Font("Consolas", 9.5f, FontStyle.Bold);

            _lblTraceNote.Dock = DockStyle.Bottom;
            _lblTraceNote.Height = 22;
            _lblTraceNote.ForeColor = Color.FromArgb(140, 170, 210);
            _lblTraceNote.BackColor = FOND;
            _lblTraceNote.Font = new Font("Segoe UI", 8.5f, FontStyle.Italic);
            _lblTraceNote.Padding = new Padding(6, 3, 0, 0);
            _lblTraceNote.Text = Libelles.Tr("Une ligne par instruction exécutée : valeurs des variables juste après. En couleur : ce qui vient de changer.", "One row per executed instruction: values of the variables just after it. In colour: what has just changed.");
            _panelTrace.Controls.Add(g);
            _panelTrace.Controls.Add(_lblTraceNote);
        }

        // Appelé avant chaque instruction (thread d'exécution) : l'état reçu est celui qui suit l'instruction précédente
        private void OnInstructionTracee(int index, string ligne, Dictionary<string, string> variables)
        {
            var snap = variables;
            InvokerUI(() =>
            {
                if (_instructionPrecedente.HasValue) AjouterLigneTrace(_instructionPrecedente.Value.index, _instructionPrecedente.Value.ligne, snap);
                _instructionPrecedente = (index, ligne);
            });
        }

        private void TerminerTrace(Dictionary<string, string> etatFinal, bool tronque)
        {
            if (_instructionPrecedente.HasValue && etatFinal != null && !tronque)
                AjouterLigneTrace(_instructionPrecedente.Value.index, _instructionPrecedente.Value.ligne, etatFinal);
            _instructionPrecedente = null;
            if (tronque)
                _lblTraceNote.Text = Libelles.Tr($"Tableau limité aux {_interpLocal?.MaxTrace ?? 5000} premières instructions exécutées.", $"Table limited to the first {_interpLocal?.MaxTrace ?? 5000} executed instructions.");
            if (_dgvTrace.Rows.Count > 0) _dgvTrace.FirstDisplayedScrollingRowIndex = _dgvTrace.Rows.Count - 1;
        }

        private static string Valeur(string brut)
        {
            var parts = (brut ?? "").Split(new[] { " = " }, 2, StringSplitOptions.None);
            return parts.Length >= 2 ? parts[1].Trim() : brut;
        }

        private void AjouterLigneTrace(int index, string ligne, Dictionary<string, string> etat)
        {
            var g = _dgvTrace;
            // Nouvelles variables (locales d'une fonction…) : nouvelles colonnes, dans l'ordre d'apparition
            foreach (var nom in etat.Keys.OrderBy(k => k, StringComparer.OrdinalIgnoreCase))
            {
                if (g.Columns.Contains("v_" + nom)) continue;
                int c = g.Columns.Add("v_" + nom, nom);
                g.Columns[c].Width = 96;
                g.Columns[c].SortMode = DataGridViewColumnSortMode.NotSortable;
            }
            var valeurs = new object[g.Columns.Count];
            valeurs[0] = ++_numeroTrace;
            valeurs[1] = index + 1;
            valeurs[2] = ligne;
            int r = g.Rows.Add(valeurs);
            var row = g.Rows[r];
            foreach (var kv in etat)
            {
                string v = Valeur(kv.Value);
                var cell = row.Cells["v_" + kv.Key];
                cell.Value = v;
                bool change = !_dernieresValeurs.TryGetValue(kv.Key, out var avant) || avant != v;
                if (change)
                {
                    cell.Style.ForeColor = ACCENT;
                    cell.Style.Font = _policeTraceGras;
                }
                _dernieresValeurs[kv.Key] = v;
            }
            // Défilement : à chaque ligne au début, puis toutes les 50 lignes (« Continuer » sur une longue boucle)
            if (_panelTrace.Visible && (r < 200 || r % 50 == 0)) g.FirstDisplayedScrollingRowIndex = r;
        }

        private string TraceEnTexte(char separateur)
        {
            var sb = new StringBuilder();
            string Cellule(object v)
            {
                string s = Convert.ToString(v) ?? "";
                if (separateur == ';' && (s.Contains(';') || s.Contains('"') || s.Contains('\n')))
                    s = "\"" + s.Replace("\"", "\"\"") + "\"";
                return s;
            }
            sb.AppendLine(string.Join(separateur.ToString(), _dgvTrace.Columns.Cast<DataGridViewColumn>().Select(c => Cellule(c.HeaderText))));
            foreach (DataGridViewRow row in _dgvTrace.Rows)
                sb.AppendLine(string.Join(separateur.ToString(), row.Cells.Cast<DataGridViewCell>().Select(c => Cellule(c.Value))));
            return sb.ToString();
        }

        private void CopierTrace()
        {
            if (_dgvTrace.Rows.Count == 0) return;
            try { Clipboard.SetText(TraceEnTexte('\t')); _lblStatut.Text = Libelles.Tr("Tableau de suivi copié dans le presse-papiers.", "Trace table copied to the clipboard."); }
            catch (Exception ex) { Journal.Avertir("Copie du tableau de suivi", ex); }
        }

        private void ExporterTrace()
        {
            if (_dgvTrace.Rows.Count == 0) return;
            using var sfd = new SaveFileDialog
            {
                Filter = Libelles.Tr("Tableau CSV (*.csv)|*.csv", "CSV table (*.csv)|*.csv"), FileName = "tableau-de-suivi.csv", Title = Libelles.Tr("Exporter le tableau de suivi", "Export the trace table")
            };
            if (sfd.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                // Point-virgule et BOM UTF-8 : Excel en français l'ouvre directement en colonnes, accents compris
                File.WriteAllText(sfd.FileName, TraceEnTexte(';'), new UTF8Encoding(true));
                _lblStatut.Text = Libelles.Tr("Tableau de suivi exporté : ", "Trace table exported: ") + Path.GetFileName(sfd.FileName);
            }
            catch (Exception ex) { Journal.Signaler(this, Libelles.Tr("L'export du tableau de suivi", "Exporting the trace table"), ex); }
        }

        private void Arreter()
        {
            if (_cts == null || _cts.IsCancellationRequested) return;
            _cts.Cancel();
            // Le SemaphoreSlim.Wait(token) dans NotifierEtape lève OperationCanceledException
            // dès que le token est annulé → le thread se débloque automatiquement.
            // On libère aussi le sémaphore au cas où le thread est bloqué avant le Wait.
            _interpLocal?.ContinuerSansPause();
            MarquerTermine(Libelles.Tr("Arrêté par l'utilisateur", "Stopped by the user"));
        }

        private void MarquerTermine(string message)
        {
            _termine              = true;
            _btnEtape.Enabled     = false;
            _btnContinuer.Enabled = false;
            _btnArreter.Enabled   = false;
            _btnRetour.Enabled    = false;
            _lblStatut.Text       = message;
            _lblStatut.ForeColor  = Color.FromArgb(180, 200, 180);
        }

        // ── Version 5 : retour en arrière ─────────────────────────────────────

        /// <summary>
        /// Revient à l'étape précédente : l'exécution en cours est arrêtée, puis l'algorithme est relancé avec les
        /// mêmes saisies et le même hasard, sans s'arrêter, jusqu'à l'étape d'avant. La console et le tableau de
        /// suivi sont reconstruits au passage.
        /// </summary>
        private void Revenir()
        {
            if (_interpLocal == null || !_btnRetour.Enabled) return;
            var pauses = _interpLocal.Pauses;
            if (pauses.Count < 2) return;
            string raison = Rejeu.Impossible(_interpLocal.DernierProgramme, _estEnAnglais);
            if (raison != null) { _lblStatut.Text = raison; return; }

            _cibleRejeu = pauses[pauses.Count - 2];
            _saisiesRejeu = new List<string>(_interpLocal.Saisies);
            _btnRetour.Enabled = _btnEtape.Enabled = _btnContinuer.Enabled = false;
            _lblStatut.Text = Libelles.Tr("Retour à l'étape précédente…", "Going back one step…");

            // Arrêter le fil actuel ; il ignorera la fenêtre (génération périmée)
            var ancien = _threadExecution;
            _generation++;
            _cts?.Cancel();
            _interpLocal.ContinuerSansPause();
            System.Threading.Tasks.Task.Run(() =>
            {
                ancien?.Join(3000);
                InvokerUI(() =>
                {
                    // Console et tableau de suivi repartent de zéro : le rejeu les remplit à nouveau
                    _rtbConsole.Text = _consoleInitiale;
                    _dgvTrace.Rows.Clear();
                    _numeroTrace = 0;
                    _instructionPrecedente = null;
                    _dernieresValeurs.Clear();
                    lock (_verrouAcces) _acces = new Dictionary<TableauValeur, (HashSet<int>, HashSet<int>)>();
                    _termine = false;
                    _btnArreter.Enabled = true;
                    DemarrerExecution();
                    _cibleRejeu = 0;
                });
            });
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

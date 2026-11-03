using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Text.RegularExpressions;
using AlgoCraft_version_2;
using System.Data.SqlClient;
using System.Configuration;
using DAL;
using BLL;
using Services;
using System.Resources;
using System.Globalization;
using System.Threading;
using System.Text;
using Models;
using Compilation;
using System.Reflection;
using System.Diagnostics;
using Microsoft.Win32;
using System.Runtime.InteropServices;

namespace AlgoCraft_version_2._0
{
    // Main window class for the AlgoCraft editor application.
    // Responsibilities:
    // - host the editor UI (RichTextBox `rtbCode`, panels, menus)
    // - wire the interpreter and translation services
    // - manage project files in-memory and on-disk
    // - provide syntax colouring, line numbers and error highlighting
    // - offer translation of the pseudo-language to target languages
    public partial class MainForm : Form, IAutoCompletionProvider
    {
        // P/Invoke declarations used to interact with native Windows APIs
        // for sending messages (used to force the taskbar icon etc.).
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        // Native constants used with SendMessage above when forcing window icons.
        private const int WM_SETICON = 0x0080;
        private const int ICON_SMALL = 0;
        private const int ICON_BIG = 1;
        private string _fileToOpen;

        private Dictionary<string, string> _fichiersProjet = new Dictionary<string, string>();
        private string _fichierActif = "";




        // Resource manager used to load localized strings for the UI.
        ResourceManager rm = new ResourceManager("AlgoCraft_version_2._0.Algocraft", typeof(MainForm).Assembly);
        // Private fields for services and UI helpers used by the form.
        private AutoCompletionService _autoCompletionService;
        private SuggestionBLL _suggestionBLL;
        SqlConnection cnx = new SqlConnection(ConfigurationManager.ConnectionStrings["AlgoCraftDB"].ConnectionString);
        public string CurrentProjectPath { get; set; }
        private string currentFilePath = "";
        private bool estAgrandie = false;
        // Liste temporaire des suggestions (objets complets)

        // Permet de savoir si l’utilisateur navigue dans la liste de suggestions
        //  private bool navigatingSuggestions = false;

        private bool _estEnAnglais = false;
        private Interpreteur _interpreteur;
        private ResourceManager _rm;
        // 🔥 NOUVEAU : Listes pour suivre les variables et structures
        private List<string> _variablesDeclarees = new List<string>();
        private List<string> _structuresDeclarees = new List<string>();
        private Dictionary<string, List<string>> _champsStructures = new Dictionary<string, List<string>>();
        // Lignes marquées en erreur (indices 0-based)
        private List<int> _lignesErreurs = new List<int>();
        private Dictionary<int, string> _lignesErreursMessages = new Dictionary<int, string>();
        // Labels affichant la correction sous la ligne en erreur
        private Dictionary<int, Label> _labelsCorrections = new Dictionary<int, Label>();

        // Translation helper instance (hybrid manager which may call remote services).
        private Services.GestionnaireTraductionHybride _gestionnaireTraduction;

        // Initialize the hybrid translation manager with configured API key.
        // This is a thin wrapper that reads the OpenAI key (if present) and
        // constructs the translation helper object used elsewhere in the UI.
        private void InitialiserGestionnaireTraduction()
        {
            var apiKey = ConfigurationManager.AppSettings["OpenAIKey"];
            _gestionnaireTraduction = new Services.GestionnaireTraductionHybride(apiKey);
        }

        private void visualisationDesTableauxToolStripMenuItem_Click(object sender, EventArgs e)
        {
            try
            {
                string code = rtbCode.Text;
                if (string.IsNullOrWhiteSpace(code))
                {
                    MessageBox.Show("Aucun algorithme à visualiser !", "Visualisation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var frm = new FormVisualisationTableaux(code);
                if (this.IsMdiContainer)
                {
                    frm.MdiParent = this;
                    frm.WindowState = FormWindowState.Normal;
                    frm.Show();
                }
                else
                {
                    frm.Show(this);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erreur lors de la visualisation des tableaux : " + ex.Message, "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }



        #region Gestion des Fichiers Projet
        // Methods to keep track of files in the current project. The form keeps an
        // in-memory dictionary of file name -> content so multiple files can be
        // opened, saved and shown in the project panel without immediate disk IO.
        // 🔥 MÉTHODE POUR AJOUTER UN FICHIER AU PROJET
        public void AjouterFichierProjet(string nomFichier, string contenu)
        {
            if (!_fichiersProjet.ContainsKey(nomFichier))
            {
                _fichiersProjet[nomFichier] = contenu;

                // 🔥 METTRE À JOUR L'AFFICHAGE DES FICHIERS
                MettreAJourAffichageFichiers();

                // 🔥 CHARGER DIRECTEMENT LE NOUVEAU FICHIER
                ChargerFichier(nomFichier);
            }
            else
            {
                // Si le fichier existe déjà, demander si on veut le remplacer
                var result = MessageBox.Show(
                    $"Le fichier {nomFichier} existe déjà. Voulez-vous le remplacer ?",
                    "Fichier existant",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question
                );

                if (result == DialogResult.Yes)
                {
                    _fichiersProjet[nomFichier] = contenu;
                    MettreAJourAffichageFichiers();
                    ChargerFichier(nomFichier);
                }
            }
        }

        // 🔥 MÉTHODE POUR METTRE À JOUR L'AFFICHAGE DES FICHIERS
        private void MettreAJourAffichageFichiers()
        {
            // Vider le panel existant mais garder le label2
            var controlsToRemove = new List<Control>();
            foreach (Control control in panelNomProjet.Controls)
            {
                if (control != label2) // 🔥 NE PAS SUPPRIMER LE LABEL2
                {
                    controlsToRemove.Add(control);
                }
            }

            foreach (Control control in controlsToRemove)
            {
                panelNomProjet.Controls.Remove(control);
                control.Dispose();
            }

            // 🔥 POSITIONNEMENT : COMMENCER EN DESSOUS DU LABEL2
            int y = label2.Bottom + 1; // 5 pixels sous le label2

            // 🔥 AJOUTER CHAQUE FICHIER COMME UN LABEL CLICKABLE
            foreach (var fichier in _fichiersProjet)
            {
                var lblFichier = new Label();
                lblFichier.Text = fichier.Key;
                lblFichier.Size = new Size(panelNomProjet.Width - 10, 25);
                lblFichier.Location = new Point(5, y);
                lblFichier.TextAlign = ContentAlignment.MiddleLeft;
                lblFichier.Font = new Font("Segoe UI", 9, FontStyle.Regular);
                lblFichier.Cursor = Cursors.Hand;

                // 🔥 STYLE DIFFÉRENT POUR LE FICHIER ACTIF
                if (_fichierActif == fichier.Key)
                {
                    lblFichier.BackColor = Color.DodgerBlue;
                    lblFichier.ForeColor = Color.White;
                    lblFichier.BorderStyle = BorderStyle.FixedSingle;
                }
                else
                {
                    lblFichier.BackColor = Color.LightGray;
                    lblFichier.ForeColor = Color.Black;
                    lblFichier.BorderStyle = BorderStyle.None;
                }

                // 🔥 ÉVÉNEMENT CLICK POUR CHARGER LE FICHIER
                lblFichier.Click += (s, e) => ChargerFichier(fichier.Key);

                panelNomProjet.Controls.Add(lblFichier);
                y += 30;// 🔥 ESPACEMENT DE 30 PIXELS ENTRE CHAQUE FICHIER
            }


        }

        // 🔥 MÉTHODE POUR CHARGER UN FICHIER
        public void ChargerFichier(string nomFichier)
        {
            if (_fichiersProjet.ContainsKey(nomFichier))
            {
                // 🔥 SAUVEGARDER LE FICHIER ACTUEL AVANT DE CHANGER
                if (!string.IsNullOrEmpty(_fichierActif) && _fichiersProjet.ContainsKey(_fichierActif))
                {
                    _fichiersProjet[_fichierActif] = rtbCode.Text;
                }

                // 🔥 CHARGER LE NOUVEAU FICHIER
                rtbCode.Text = _fichiersProjet[nomFichier];
                _fichierActif = nomFichier;

                // 🔥 METTRE À JOUR L'AFFICHAGE ET LE LABEL PRINCIPAL
                MettreAJourAffichageFichiers();
                label2.Text = nomFichier;
            }
        }
        #endregion


        private void SetFormIcon()
        {
            try
            {
                // Méthode 1: Icône embarquée dans l'exe
                string exePath = Assembly.GetExecutingAssembly().Location;
                this.Icon = Icon.ExtractAssociatedIcon(exePath);

                Debug.WriteLine("Icône chargée depuis EXE: " + exePath);
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Erreur méthode 1: " + ex.Message);
                LoadIconFromFile();
            }
        }

        private void LoadIconFromFile()
        {
            try
            {
                // Méthode 2: Fichier .ico à côté de l'exe
                string appDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                string[] possibleIconPaths = {
                    Path.Combine(appDir, "telechargement.ico"),
                    Path.Combine(appDir, "icon.ico"),
                    Path.Combine(appDir, "app.ico")
                };

                foreach (string iconPath in possibleIconPaths)
                {
                    if (File.Exists(iconPath))
                    {
                        using (FileStream stream = new FileStream(iconPath, FileMode.Open, FileAccess.Read))
                        {
                            this.Icon = new Icon(stream);
                            Debug.WriteLine("Icône chargée depuis fichier: " + iconPath);
                            return;
                        }
                    }
                }

                Debug.WriteLine("Aucun fichier icône trouvé");
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Erreur méthode 2: " + ex.Message);
            }
        }

        private void RefreshIcon()
        {
            // Forcer le rafraîchissement de l'icône
            this.ShowIcon = true;
            this.ShowInTaskbar = true;

            // Triche: Redimensionner pour forcer le refresh
            this.Size = new Size(this.Width + 1, this.Height);
            this.Size = new Size(this.Width - 1, this.Height);

            Debug.WriteLine("Icon refresh forcé");
        }

        // Ajoute un bouton de test pour debugger
        private void btnTestIcon_Click(object sender, EventArgs e)
        {
            string debugInfo = $"Icon présent: {this.Icon != null}\n";
            debugInfo += $"ShowIcon: {this.ShowIcon}\n";
            debugInfo += $"ShowInTaskbar: {this.ShowInTaskbar}\n";

            MessageBox.Show(debugInfo, "Debug Icône");
        }



        private void TraduireEtAfficher(string langageCible)
        {
            try
            {
                var codeAlgo = rtbCode.Text;

                if (string.IsNullOrWhiteSpace(codeAlgo))
                {
                    MessageBox.Show("Aucun code à traduire !", "Traduction",
                                  MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                Cursor = Cursors.WaitCursor;

                try
                {
                    // Traduction, post-traitement et réindentation (projet Compilation, testable sans interface)
                    string output = Compilation.TraductionComplete.Traduire(codeAlgo, langageCible);

                    if (string.IsNullOrWhiteSpace(output))
                    {
                        MessageBox.Show("La traduction vers " + langageCible + " a retourné un résultat vide.", "Traduction vide", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        output = "// Traduction vide ou erreur lors de la génération du code pour " + langageCible;
                    }

                    var form = new FormCodeTraduit(langageCible, output);
                    form.Show();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Erreur lors de la traduction: {ex.Message}", "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    string codeErreur = $"// ERREUR\n// Type: {ex.GetType().Name}\n// Message: {ex.Message}";
                    var formCode = new FormCodeTraduit(langageCible, codeErreur);
                    formCode.Show();
                }

                Cursor = Cursors.Default;
            }
            catch (Exception ex)
            {
                Cursor = Cursors.Default;
                MessageBox.Show($"Erreur générale: {ex.Message}", "Erreur",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        public MainForm(string fileToOpen = null)
        {
            _fileToOpen = fileToOpen;
            SetFormIcon();
            InitializeComponent();
            InitializeApplication();
            InitialiserGestionnaireTraduction();
            IconManager.SetFormIcon(this);
            IconManager.FixTaskbarIcon();
            ForceTaskbarIcon();
            if (!string.IsNullOrEmpty(_fileToOpen))
            {
                OpenProject(_fileToOpen);
            }
            if (!IsFileAssociationRegistered())
            {
                FileAssociationHelper.RegisterFileAssociation();
            }
            // CES 3 LIGNES SONT OBLIGATOIRES :
            this.Icon = Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location);
            this.ShowIcon = true;
            this.ShowInTaskbar = true;

            // Forcer le refresh
            this.Load += (s, e) => { this.Refresh(); };
            this.IsMdiContainer = true;
        }
        private void ForceTaskbarIcon()
        {
            try
            {
                string exePath = Assembly.GetExecutingAssembly().Location;

                // Méthode 1: Icône normale
                this.Icon = Icon.ExtractAssociatedIcon(exePath);

                // Méthode 2: Forcer via API Windows
                IntPtr hIcon = this.Icon.Handle;
                SendMessage(this.Handle, WM_SETICON, (IntPtr)ICON_SMALL, hIcon);
                SendMessage(this.Handle, WM_SETICON, (IntPtr)ICON_BIG, hIcon);

                // Méthode 3: Propriétés obligatoires
                this.ShowIcon = true;
                this.ShowInTaskbar = true;
                this.ControlBox = true;
                this.MinimizeBox = true;
                this.MaximizeBox = true;

                Console.WriteLine("Icône forcée pour la barre des tâches");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Erreur icône: " + ex.Message);
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            // Reforcer l'icône après l'affichage
            ForceTaskbarIcon();

            // Petit hack pour forcer le refresh
            this.WindowState = FormWindowState.Normal;
            this.TopMost = true;
            this.TopMost = false;
        }
    
    private bool IsFileAssociationRegistered()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Classes\.agc"))
                {
                    return key != null;
                }
            }
            catch
            {
                return false;
            }
        }
        private void OpenProject(string filePath)
        {
            // Ton code pour ouvrir le projet .agc
            MessageBox.Show($"Ouverture du projet: {filePath}");
        }
        private void Initialize()
        {
            // ... plein de code d'initialisation des composants ...

            // 🔥 CHERCHEZ LA SECTION DES MENUS ÉDITION
            this.copierLigneCtrlCToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.couperLigneCtrlXToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.collerLigneCtrlVToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.selctionnerToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();

            // ... d'autres initialisations ...

            // 🔥 AJOUTEZ LES RACCOURCIS ICI, APRÈS L'INITIALISATION DES TEXTES
            // Cherchez où les propriétés Text sont définies, et ajoutez après :

            // 
            // copierLigneCtrlCToolStripMenuItem
            // 
            this.copierLigneCtrlCToolStripMenuItem.Name = "copierLigneCtrlCToolStripMenuItem";
            this.copierLigneCtrlCToolStripMenuItem.Size = new System.Drawing.Size(200, 22);
            this.copierLigneCtrlCToolStripMenuItem.Text = "Copier ligne";
            this.copierLigneCtrlCToolStripMenuItem.ShortcutKeys = ((System.Windows.Forms.Keys)((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.C))); // 🔥 AJOUTEZ CETTE LIGNE
            this.copierLigneCtrlCToolStripMenuItem.Click += new System.EventHandler(this.copierLigneCtrlCToolStripMenuItem_Click);

            // 
            // couperLigneCtrlXToolStripMenuItem
            // 
            this.couperLigneCtrlXToolStripMenuItem.Name = "couperLigneCtrlXToolStripMenuItem";
            this.couperLigneCtrlXToolStripMenuItem.Size = new System.Drawing.Size(200, 22);
            this.couperLigneCtrlXToolStripMenuItem.Text = "Couper ligne";
            this.couperLigneCtrlXToolStripMenuItem.ShortcutKeys = ((System.Windows.Forms.Keys)((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.X))); // 🔥 AJOUTEZ CETTE LIGNE
            this.couperLigneCtrlXToolStripMenuItem.Click += new System.EventHandler(this.couperLigneCtrlXToolStripMenuItem_Click);

            // 
            // collerLigneCtrlVToolStripMenuItem
            // 
            this.collerLigneCtrlVToolStripMenuItem.Name = "collerLigneCtrlVToolStripMenuItem";
            this.collerLigneCtrlVToolStripMenuItem.Size = new System.Drawing.Size(200, 22);
            this.collerLigneCtrlVToolStripMenuItem.Text = "Coller ligne";
            this.collerLigneCtrlVToolStripMenuItem.ShortcutKeys = ((System.Windows.Forms.Keys)((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.V))); // 🔥 AJOUTEZ CETTE LIGNE
            this.collerLigneCtrlVToolStripMenuItem.Click += new System.EventHandler(this.collerLigneCtrlVToolStripMenuItem_Click);

            // 
            // selctionnerToolStripMenuItem
            // 
            this.selctionnerToolStripMenuItem.Name = "selctionnerToolStripMenuItem";
            this.selctionnerToolStripMenuItem.Size = new System.Drawing.Size(200, 22);
            this.selctionnerToolStripMenuItem.Text = "Sélectionner tout";
            this.selctionnerToolStripMenuItem.ShortcutKeys = ((System.Windows.Forms.Keys)((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.A))); // 🔥 AJOUTEZ CETTE LIGNE
            this.selctionnerToolStripMenuItem.Click += new System.EventHandler(this.selctionnerToolStripMenuItem_Click);
        }

        private void DebuguerClésManquantes()
        {
            var clés = new string[]
            {
        "fichierToolStripMenuItem", "editionToolStripMenuItem", "traductionToolStripMenuItem",
        "activerLeModeSombreToolStripMenuItem", "aideToolStripMenuItem", "optionToolStripMenuItem",
        "btnTester", "btnProjets", "nouveauToolStripMenuItem", "ouvrirToolStripMenuItem",
        "enregistrerToolStripMenuItem", "enregistrerSousToolStripMenuItem", "quitterToolStripMenuItem"
            };

            foreach (string cle in clés)
            {
                string traduction = _rm.GetString(cle, CultureInfo.GetCultureInfo("fr"));
                if (string.IsNullOrEmpty(traduction))
                {
                    System.Diagnostics.Debug.WriteLine($"CLÉ MANQUANTE: {cle}");
                }
            }
        }

        // 🔥 IMPLÉMENTATION DE L'INTERFACE
        public List<string> GetNomsVariables()
        {
            return _variablesDeclarees;
        }

        public List<string> GetNomsStructures()
        {
            return _structuresDeclarees;
        }

        public Dictionary<string, List<string>> GetChampsStructures()
        {
            return _champsStructures;
        }

        private void InitializeApplication()
        {

            //ThemeDefaut
            AppliquerThemeWhite();

            _gestionnaireTraduction = new GestionnaireTraductionHybride();
            this.CenterToScreen();
            this.MinimumSize = new Size(1200, 705);

            _rm = new ResourceManager("AlgoCraft_version_2._0.Properties.Resources", typeof(MainForm).Assembly);

            _suggestionBLL = new SuggestionBLL();
            _interpreteur = new Interpreteur(rtbConsole, rtbErreur, _estEnAnglais);
            // S'abonner à l'événement de ligne en erreur pour surligner
            _interpreteur.LigneEnErreur += (ligneIndex, message) =>
            {
                int lineNumber = ligneIndex;
                if (!_lignesErreurs.Contains(lineNumber))
                    _lignesErreurs.Add(lineNumber);
                _lignesErreursMessages[lineNumber] = message;
                // Afficher la correction/message dans la zone d'erreur (juste en bas)
                try
                {
                    rtbErreur.AppendText($"Ligne {lineNumber + 1} : {message}" + Environment.NewLine);
                }
                catch (Exception exRtb)
                {
                    System.Diagnostics.Debug.WriteLine($"[MainForm] Affichage erreur rtbErreur: {exRtb.Message}");
                }

                // Mettre en évidence la ligne dans l'éditeur
                try
                {
                    MarkErrorLine(lineNumber, message);
                }
                catch (Exception exMark)
                {
                    System.Diagnostics.Debug.WriteLine($"[MainForm] MarkErrorLine: {exMark.Message}");
                }

                pnlNbLignes.Invalidate();
            };

            _autoCompletionService = new AutoCompletionService(rtbCode, lstSuggestion);

            AppliquerLangueImmediatement();
            DebuguerClésManquantes();

            rtbCode.VScroll += (s, e) => pnlNbLignes.Invalidate();
            rtbCode.TextChanged += (s, e) =>
            {
                // Si l'utilisateur modifie le code, supprimer les surlignages d'erreurs précédents
                try
                {
                    ClearErrorHighlights();
                    _lignesErreurs.Clear();
                    _lignesErreursMessages.Clear();
                    rtbErreur.Clear();
                }
                catch (Exception exClear)
                {
                    System.Diagnostics.Debug.WriteLine($"[MainForm] ClearErrorHighlights: {exClear.Message}");
                }

                pnlNbLignes.Invalidate();
            };
            rtbCode.FontChanged += (s, e) => pnlNbLignes.Invalidate();

            // Méthodes utilitaires pour marquer et nettoyer les lignes d'erreur
            // Elles sont définies ici pour garder la logique proche de l'initialisation

            // ── Aide contextuelle au survol des mots-clés ─────────────────────
            InitialiserAideContextuelle();

            // ── Ajout dynamique des menus complémentaires ──────────────────────
            AjouterMenusComplementaires();
        }

        /// <summary>
        /// Ajoute dynamiquement les éléments de menu qui ne figurent pas dans le Designer :
        /// exécution pas-à-pas, exports LaTeX/HTML, et exemples intégrés.
        /// </summary>
        private void AjouterMenusComplementaires()
        {
            try
            {
                // ── Menu "Option" : Exécution pas-à-pas ───────────────────────
                var mnuPasAPas = new ToolStripMenuItem
                {
                    Name  = "pasAPasToolStripMenuItem",
                    Text  = "Exécution pas-à-pas (F10)",
                    ShortcutKeys = Keys.F10,
                    ShowShortcutKeys = true
                };
                mnuPasAPas.Click += PasAPasToolStripMenuItem_Click;
                optionToolStripMenuItem.DropDownItems.Insert(0, mnuPasAPas);
                optionToolStripMenuItem.DropDownItems.Insert(1, new ToolStripSeparator());

                // ── Menu "Fichier" : Ouvrir un exemple ───────────────────────
                var mnuExemples = new ToolStripMenuItem
                {
                    Name = "ouvrirUnExempleToolStripMenuItem",
                    Text = "Ouvrir un exemple"
                };
                // Exemples élèves
                var cat1 = new ToolStripMenuItem("── Niveau lycée ──") { Enabled = false };
                mnuExemples.DropDownItems.Add(cat1);
                foreach (var ex in ObtenirExemplesIntegres())
                {
                    var item = new ToolStripMenuItem(ex.Key);
                    string codeEx = ex.Value;
                    item.Click += (s, e) =>
                    {
                        if (string.IsNullOrWhiteSpace(rtbCode.Text) ||
                            MessageBox.Show("Remplacer le code actuel par l'exemple ?", "Ouvrir un exemple",
                                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                        {
                            rtbCode.Text = codeEx;
                        }
                    };
                    mnuExemples.DropDownItems.Add(item);
                }
                // Insérer avant le séparateur qui précède "Quitter"
                int sepIdx = -1;
                for (int i = 0; i < fichierToolStripMenuItem.DropDownItems.Count; i++)
                {
                    if (fichierToolStripMenuItem.DropDownItems[i] is ToolStripSeparator)
                    { sepIdx = i; break; }
                }
                if (sepIdx >= 0) fichierToolStripMenuItem.DropDownItems.Insert(sepIdx, mnuExemples);
                else fichierToolStripMenuItem.DropDownItems.Add(mnuExemples);

                // ── Menu "Fichier" : Exports LaTeX et HTML ───────────────────
                var mnuLatex = new ToolStripMenuItem { Name = "exportLatexToolStripMenuItem", Text = "Exporter en LaTeX (.tex)" };
                mnuLatex.Click += ExporterLatex_Click;
                var mnuHtml = new ToolStripMenuItem { Name = "exportHtmlToolStripMenuItem", Text = "Exporter en HTML autonome (.html)" };
                mnuHtml.Click += ExporterHtml_Click;

                // Insérer après l'export PDF existant
                int pdfIdx = -1;
                for (int i = 0; i < fichierToolStripMenuItem.DropDownItems.Count; i++)
                {
                    if (fichierToolStripMenuItem.DropDownItems[i].Name == "exporterEnFichierPDFToolStripMenuItem")
                    { pdfIdx = i; break; }
                }
                if (pdfIdx >= 0)
                {
                    fichierToolStripMenuItem.DropDownItems.Insert(pdfIdx + 1, mnuHtml);
                    fichierToolStripMenuItem.DropDownItems.Insert(pdfIdx + 1, mnuLatex);
                }
                else
                {
                    fichierToolStripMenuItem.DropDownItems.Add(mnuLatex);
                    fichierToolStripMenuItem.DropDownItems.Add(mnuHtml);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[MainForm] AjouterMenusComplementaires: {ex.Message}");
            }
        }

        private void AppliquerLangueImmediatement()
        {
            try
            {
                // 🔥 FORCER L'APPLICATION DE LA LANGUE SANS ATTENDRE LES ÉVÉNEMENTS
                _estEnAnglais = false; // Français par défaut au démarrage
                AppliquerLangue();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erreur application langue immédiate: {ex.Message}");
            }
        }
        #region methode ajouter variables et structure
        public void AjouterVariable(string nomVariable)
        {
            if (!_variablesDeclarees.Contains(nomVariable))
            {
                _variablesDeclarees.Add(nomVariable);
            }
        }

        public void AjouterStructure(string nomStructure, Dictionary<string, string> champs)
        {
            if (!_structuresDeclarees.Contains(nomStructure))
            {
                _structuresDeclarees.Add(nomStructure);
                _champsStructures[nomStructure] = champs.Keys.ToList();
            }
        }

        public void ViderElementsDeclares()
        {
            _variablesDeclarees.Clear();
            _structuresDeclarees.Clear();
            _champsStructures.Clear();
        }

        // Met en évidence une ligne avec une erreur et affiche la correction juste en dessous
        private void MarkErrorLine(int lineIndex, string message)
        {
            if (lineIndex < 0) return;

            try
            {
                // Si déjà marquée, mettre à jour le message
                if (_labelsCorrections.ContainsKey(lineIndex))
                {
                    _labelsCorrections[lineIndex].Text = message;
                    return;
                }

                int start = rtbCode.GetFirstCharIndexFromLine(lineIndex);
                if (start < 0) return;

                string[] lines = rtbCode.Lines;
                if (lineIndex >= lines.Length) return;

                int length = lines[lineIndex].Length;

                // Sauvegarder sélection actuelle
                int selStart = rtbCode.SelectionStart;
                int selLength = rtbCode.SelectionLength;

                // Appliquer le surlignage et la couleur
                rtbCode.SelectionStart = start;
                rtbCode.SelectionLength = length;
                rtbCode.SelectionBackColor = Color.LightPink;
                rtbCode.SelectionColor = Color.DarkRed;
                rtbCode.SelectionFont = new Font(rtbCode.Font, FontStyle.Underline);

                // Restaurer la sélection utilisateur
                rtbCode.SelectionStart = selStart;
                rtbCode.SelectionLength = selLength;

                // Calculer la position pour placer la label de correction
                var pos = rtbCode.GetPositionFromCharIndex(start);
                int x = rtbCode.Left + pos.X;
                int y = rtbCode.Top + pos.Y + (int)rtbCode.Font.GetHeight() + 2;

                var lbl = new Label();
                lbl.AutoSize = true;
                lbl.Text = message;
                lbl.BackColor = Color.FromArgb(255, 250, 210); // light golden
                lbl.ForeColor = Color.DarkRed;
                lbl.BorderStyle = BorderStyle.FixedSingle;
                lbl.Font = new Font(rtbCode.Font.FontFamily, rtbCode.Font.Size - 1, FontStyle.Regular);
                lbl.Location = new Point(x, y);
                lbl.Padding = new Padding(3);

                // Ajouter au même parent que rtbCode pour s'aligner correctement
                rtbCode.Parent.Controls.Add(lbl);
                lbl.BringToFront();

                _labelsCorrections[lineIndex] = lbl;
            }
            catch
            {
                // Ne pas empêcher l'exécution en cas d'erreur d'affichage
            }
        }

        // Supprime tous les surlignages et labels de correction
        private void ClearErrorHighlights()
        {
            try
            {
                // Réinitialiser le format des lignes marquées
                foreach (var kv in _labelsCorrections.ToList())
                {
                    int lineIndex = kv.Key;
                    if (lineIndex < 0) continue;
                    int start = rtbCode.GetFirstCharIndexFromLine(lineIndex);
                    if (start < 0) continue;
                    string[] lines = rtbCode.Lines;
                    if (lineIndex >= lines.Length) continue;
                    int length = lines[lineIndex].Length;

                    int selStart = rtbCode.SelectionStart;
                    int selLength = rtbCode.SelectionLength;

                    rtbCode.SelectionStart = start;
                    rtbCode.SelectionLength = length;
                    rtbCode.SelectionBackColor = rtbCode.BackColor;
                    rtbCode.SelectionColor = rtbCode.ForeColor;
                    rtbCode.SelectionFont = rtbCode.Font;

                    rtbCode.SelectionStart = selStart;
                    rtbCode.SelectionLength = selLength;

                    // Retirer le label
                    var lbl = kv.Value;
                    if (lbl != null && lbl.Parent != null)
                    {
                        lbl.Parent.Controls.Remove(lbl);
                        lbl.Dispose();
                    }
                }

                _labelsCorrections.Clear();
            }
            catch
            {
            }
        }
        #endregion

        #region Gestion des Thèmes
        private void AppliquerTheme(Color backColor, Color textColor)
        {
            Control[] allControls = { rtbConsole,  panelNomProjet, pnlBoucles, menuStrip_onglets_1, pnlProcedFonction, pnlFontionMath, gpbBoucles, gpbiteration, pnl_Boucle_Prod_Fonc, pnlAll1, pnlAll2 };

            foreach (var ctrl in allControls)
            {
                ctrl.BackColor = backColor;
                ctrl.ForeColor = textColor;
            }

            // MenuStrip DropDown
            ToolStripMenuItem[] menus = { fichierToolStripMenuItem, editionToolStripMenuItem, traductionToolStripMenuItem, activerLeModeSombreToolStripMenuItem,
                                 aideToolStripMenuItem,optionToolStripMenuItem,langueToolStripMenuItem };

            foreach (var menu in menus)
            {
                menu.DropDown.BackColor = backColor;
                menu.DropDown.ForeColor = textColor;
            }

            // Mettre à jour le fond du panel de numérotation
            pnlNbLignes.BackColor = rtbCode.BackColor;
        }

        private void button(Color backColor, Color textColor)
        {
            Control[] allControls = { btnTester, btnEcrire, btnLire, btnAffectation, btnSi, btnSi_Sinon, btnCommentaire, btnTanque, btnRepeter, btnPour, btnAbsolu, btnCaree, btnCos, btnSin, btnTan, btnMAx, btnMin, btnFonction, btnProcedure, btnPow };

            foreach (var ctrl in allControls)
            {
                ctrl.BackColor = backColor;
                ctrl.ForeColor = textColor;
            }
        }

        private void blueNightToolStripMenuItem_Click(object sender, EventArgs e)
        {
            rtbCode.ForeColor = Color.White;
            AppliquerTheme(Color.FromArgb(3, 9, 39), Color.White);
            button(Color.FromArgb(13, 19, 49), Color.White);

            // 🔥 METTRE À JOUR LE THÈME GLOBAL
            ThemeManager.AppliquerThemeBlueNight();
        }

        private void BlackToolStripMenuItem_Click(object sender, EventArgs e)
        {
            rtbCode.ForeColor = Color.White;
            AppliquerTheme(Color.FromArgb(36, 41, 46), Color.White);
            button(Color.FromArgb(46, 51, 56), Color.White);

            // 🔥 METTRE À JOUR LE THÈME GLOBAL
            ThemeManager.AppliquerThemeDark();
        }

        private void whiteToolStripMenuItem_Click(object sender, EventArgs e)
        {
            rtbCode.BackColor = Color.White;
            rtbCode.ForeColor = Color.Black;

            rtbConsole.BackColor = Color.White;
            rtbConsole.ForeColor = Color.Black;

            rtbErreur.BackColor = Color.White;
            rtbErreur.ForeColor = Color.Red;

            ThemeDefaut(Color.FromArgb(153, 180, 209), Color.Black);
            button(Color.FromArgb(153, 180, 209), Color.Black);

            // 🔥 METTRE À JOUR LE THÈME GLOBAL
            ThemeManager.AppliquerThemeWhite();
        }

        private void AppliquerThemeWhite()
        {
            rtbCode.BackColor = Color.White;
            rtbCode.ForeColor = Color.Black;

            rtbConsole.BackColor = Color.White;
            rtbConsole.ForeColor = Color.Black;

            rtbErreur.BackColor = Color.White;
            rtbErreur.ForeColor = Color.Red;

            ThemeDefaut(Color.FromArgb(153, 180, 209), Color.Black);
            button(Color.FromArgb(153, 180, 209), Color.Black);

            // 🔥 METTRE À JOUR LE THÈME GLOBAL
            ThemeManager.AppliquerThemeWhite();
        }

        private void ThemeDefaut(Color backColor, Color textColor)
        {
            rtbConsole.BackColor = Color.White;
            panelNomProjet.BackColor = Color.White;
            pnlProcedFonction.BackColor = Color.White;
            pnlFontionMath.BackColor = Color.White;
            gpbBoucles.BackColor = Color.White;
            gpbiteration.BackColor = Color.White;
            pnlBoucles.BackColor = Color.White;
            pnl_Boucle_Prod_Fonc.BackColor = Color.White;
            menuStrip_onglets_1.BackColor = Color.White;
            menuStrip_onglets_1.ForeColor = Color.Black;
            Control[] allControls = { pnlBoucles,  pnlAll1, pnlAll2 };

            foreach (var ctrl in allControls)
            {
                ctrl.BackColor = backColor;
                ctrl.ForeColor = textColor;
            }

            ToolStripMenuItem[] menus = { fichierToolStripMenuItem, editionToolStripMenuItem,
                                 traductionToolStripMenuItem, activerLeModeSombreToolStripMenuItem,
                                 aideToolStripMenuItem,optionToolStripMenuItem,langueToolStripMenuItem };

            foreach (var menu in menus)
            {
                menu.DropDown.BackColor = backColor;
                menu.DropDown.ForeColor = textColor;
            }

            pnlNbLignes.BackColor = rtbCode.BackColor;
        }
        #endregion

        #region Barre de contrôle fenêtre
        private void btnReduire_Click(object sender, EventArgs e) => this.WindowState = FormWindowState.Minimized;

        private void btnAgrandir_Click(object sender, EventArgs e)
        {
            if (!estAgrandie)
            {
                this.Size = new Size(1920, 1200);
                this.Location = Screen.PrimaryScreen.WorkingArea.Location;
                this.CenterToScreen();
                estAgrandie = true;
            }
            else
            {
                this.Size = new Size(1200, 705);
                this.CenterToScreen();
                estAgrandie = false;
            }
        }

        private void btnFermer_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Voulez-vous vraiment quitter l'application ?", "Quitter",
                                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                Application.Exit();
            }
        }
        #endregion

        #region Menu Fichier
        private void ouvrirToolStripMenuItem_Click(object sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.Filter = "Fichiers AlgoCraft (*.agc)|*.agc";
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    string code = File.ReadAllText(ofd.FileName);
                    string nomFichier = Path.GetFileName(ofd.FileName); // 🔥 RÉCUPÉRER LE NOM DU FICHIER

                    // 🔥 AJOUTER LE FICHIER AU PROJET
                    AjouterFichierProjet(nomFichier, code);

                    // 🔥 METTRE À JOUR LE CHEMIN DU PROJET
                    CurrentProjectPath = Path.GetDirectoryName(ofd.FileName);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Erreur lors du chargement du fichier : " + ex.Message);
                }
            }
        }

        private void enregistrerToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(_fichierActif))
            {
                // 🔥 SAUVEGARDER LE FICHIER ACTUEL
                _fichiersProjet[_fichierActif] = rtbCode.Text;
                SauvegarderFichier(_fichierActif, rtbCode.Text);
                MessageBox.Show("Fichier enregistré !");
            }
            else
            {
                EnregistrerSous();
            }
        }

        private void SauvegarderFichier(string nomFichier, string contenu)
        {
            try
            {
                if (!string.IsNullOrEmpty(CurrentProjectPath))
                {
                    string cheminComplet = Path.Combine(CurrentProjectPath, nomFichier);
                    File.WriteAllText(cheminComplet, contenu, Encoding.UTF8);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erreur lors de la sauvegarde du fichier {nomFichier} : {ex.Message}",
                    "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void enregistrerSousToolStripMenuItem_Click(object sender, EventArgs e)
        {
            EnregistrerSous();
        }

        private void quitterToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Voulez-vous vraiment quitter l'application ?", "Quitter",
                              MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                Application.Exit();
            }
        }

        private void exporterEnFichierPDFToolStripMenuItem_Click(object sender, EventArgs e)
        {

            try
            {
                if (string.IsNullOrWhiteSpace(rtbCode.Text))
                {
                    MessageBox.Show(
                        _estEnAnglais ? "No code to export!" : "Aucun code à exporter !",
                        _estEnAnglais ? "Export PDF" : "Export PDF",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning
                    );
                    return;
                }

                using (SaveFileDialog sfd = new SaveFileDialog())
                {
                    sfd.Filter = _estEnAnglais ? "PDF Files (*.pdf)|*.pdf" : "Fichiers PDF (*.pdf)|*.pdf";
                    sfd.Title = _estEnAnglais ? "Export to PDF" : "Exporter en PDF";
                    sfd.FileName = $"AlgoCraft_Export_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";

                    if (sfd.ShowDialog() == DialogResult.OK)
                    {
                        ExporterVersPDF(rtbCode.Text, sfd.FileName);

                        MessageBox.Show(
                            _estEnAnglais ? $"PDF successfully exported to:\n{sfd.FileName}" : $"PDF exporté avec succès vers :\n{sfd.FileName}",
                            _estEnAnglais ? "Success" : "Succès",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information
                        );
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    _estEnAnglais ? $"Error exporting PDF: {ex.Message}" : $"Erreur lors de l'export PDF : {ex.Message}",
                    _estEnAnglais ? "Error" : "Erreur",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // EXPORT PDF — implémentation réelle avec iTextSharp
        // ══════════════════════════════════════════════════════════════════════
        private void ExporterVersPDF(string code, string filePath)
        {
            using (var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write))
            {
                var doc = new iTextSharp.text.Document(iTextSharp.text.PageSize.A4, 40f, 40f, 50f, 50f);
                var writer = iTextSharp.text.pdf.PdfWriter.GetInstance(doc, fs);
                doc.Open();

                // ── En-tête ───────────────────────────────────────────────────
                var fontTitre  = iTextSharp.text.FontFactory.GetFont(iTextSharp.text.FontFactory.HELVETICA_BOLD, 16f, iTextSharp.text.BaseColor.DARK_GRAY);
                var fontMeta   = iTextSharp.text.FontFactory.GetFont(iTextSharp.text.FontFactory.HELVETICA, 9f,  iTextSharp.text.BaseColor.GRAY);
                var fontCode   = iTextSharp.text.FontFactory.GetFont(iTextSharp.text.FontFactory.COURIER, 9.5f, iTextSharp.text.BaseColor.BLACK);
                var fontNumero = iTextSharp.text.FontFactory.GetFont(iTextSharp.text.FontFactory.COURIER, 8f,   iTextSharp.text.BaseColor.GRAY);

                doc.Add(new iTextSharp.text.Paragraph("AlgoCraft — Algorithme", fontTitre));
                doc.Add(new iTextSharp.text.Paragraph(
                    $"Exporté le {DateTime.Now:dddd dd MMMM yyyy à HH:mm}",
                    fontMeta));
                doc.Add(new iTextSharp.text.Chunk(iTextSharp.text.Chunk.NEWLINE));

                // ── Table : numéros de ligne + code ───────────────────────────
                var table = new iTextSharp.text.pdf.PdfPTable(2);
                table.WidthPercentage = 100f;
                table.SetWidths(new float[] { 5f, 95f });
                table.DefaultCell.Border = iTextSharp.text.Rectangle.NO_BORDER;

                string[] lignes = code.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');
                for (int i = 0; i < lignes.Length; i++)
                {
                    var cellNum  = new iTextSharp.text.pdf.PdfPCell(new iTextSharp.text.Phrase((i + 1).ToString(), fontNumero));
                    cellNum.Border = iTextSharp.text.Rectangle.NO_BORDER;
                    cellNum.HorizontalAlignment = iTextSharp.text.Element.ALIGN_RIGHT;
                    cellNum.PaddingRight = 6f;
                    cellNum.BackgroundColor = new iTextSharp.text.BaseColor(245, 245, 245);

                    var cellCode = new iTextSharp.text.pdf.PdfPCell(new iTextSharp.text.Phrase(lignes[i], fontCode));
                    cellCode.Border = iTextSharp.text.Rectangle.NO_BORDER;
                    cellCode.BackgroundColor = (i % 2 == 0)
                        ? iTextSharp.text.BaseColor.WHITE
                        : new iTextSharp.text.BaseColor(250, 250, 255);

                    table.AddCell(cellNum);
                    table.AddCell(cellCode);
                }
                doc.Add(table);

                // ── Résultats de la console (si disponibles) ──────────────────
                string resultat = rtbConsole.Text.Trim();
                if (!string.IsNullOrEmpty(resultat))
                {
                    doc.Add(new iTextSharp.text.Chunk(iTextSharp.text.Chunk.NEWLINE));
                    var fontSec = iTextSharp.text.FontFactory.GetFont(iTextSharp.text.FontFactory.HELVETICA_BOLD, 11f, iTextSharp.text.BaseColor.DARK_GRAY);
                    doc.Add(new iTextSharp.text.Paragraph("Résultats d'exécution :", fontSec));
                    doc.Add(new iTextSharp.text.Paragraph(resultat, fontCode));
                }

                doc.Close();
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // EXPORT LaTeX
        // ══════════════════════════════════════════════════════════════════════
        private void ExporterLatex_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(rtbCode.Text))
            {
                MessageBox.Show("Aucun code à exporter !", "Export LaTeX", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            using (var sfd = new SaveFileDialog())
            {
                sfd.Filter   = "Fichiers LaTeX (*.tex)|*.tex|Tous les fichiers (*.*)|*.*";
                sfd.Title    = "Exporter en LaTeX";
                sfd.FileName = $"AlgoCraft_{DateTime.Now:yyyyMMdd_HHmmss}.tex";
                if (sfd.ShowDialog() != DialogResult.OK) return;
                try
                {
                    File.WriteAllText(sfd.FileName, GenererLatex(rtbCode.Text), System.Text.Encoding.UTF8);
                    MessageBox.Show($"LaTeX exporté avec succès :\n{sfd.FileName}", "Succès",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Erreur lors de l'export LaTeX : {ex.Message}", "Erreur",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private string GenererLatex(string code)
        {
            var sb = new StringBuilder();
            sb.AppendLine(@"\documentclass[a4paper,11pt]{article}");
            sb.AppendLine(@"\usepackage[utf8]{inputenc}");
            sb.AppendLine(@"\usepackage[T1]{fontenc}");
            sb.AppendLine(@"\usepackage[french]{babel}");
            sb.AppendLine(@"\usepackage{listings}");
            sb.AppendLine(@"\usepackage{xcolor}");
            sb.AppendLine(@"\usepackage{geometry}");
            sb.AppendLine(@"\geometry{margin=2.5cm}");
            sb.AppendLine();
            sb.AppendLine(@"\lstdefinelanguage{AlgoCraft}{");
            sb.AppendLine(@"  morekeywords={Algorithme,Variables,Debut,Fin,Si,Alors,Sinon,FinSi,");
            sb.AppendLine(@"    TantQue,Faire,FinTantQue,Pour,Pas,FinPour,Repeter,Jusqua,");
            sb.AppendLine(@"    Ecrire,Lire,Fonction,Procedure,Retourner,entier,reel,chaine,booleen,");
            sb.AppendLine(@"    Vrai,Faux,et,ou,non,mod,div},");
            sb.AppendLine(@"  sensitive=false,");
            sb.AppendLine(@"  morecomment=[l]{//},");
            sb.AppendLine(@"  morestring=[b]"",");
            sb.AppendLine(@"}");
            sb.AppendLine(@"\lstset{");
            sb.AppendLine(@"  language=AlgoCraft,");
            sb.AppendLine(@"  basicstyle=\ttfamily\small,");
            sb.AppendLine(@"  keywordstyle=\bfseries\color{blue!70!black},");
            sb.AppendLine(@"  commentstyle=\itshape\color{gray},");
            sb.AppendLine(@"  stringstyle=\color{orange!80!black},");
            sb.AppendLine(@"  numbers=left, numberstyle=\tiny\color{gray},");
            sb.AppendLine(@"  frame=single, breaklines=true, showstringspaces=false,");
            sb.AppendLine(@"  literate={é}{\'e}1 {è}{\`e}1 {ê}{\^e}1 {à}{\`a}1 {â}{\^a}1");
            sb.AppendLine(@"           {ù}{\`u}1 {û}{\^u}1 {î}{\^i}1 {ô}{\^o}1 {ç}{\c{c}}1");
            sb.AppendLine(@"           {É}{\'E}1 {È}{\`E}1 {À}{\`A}1,");
            sb.AppendLine(@"}");
            sb.AppendLine();
            sb.AppendLine(@"\begin{document}");
            sb.AppendLine(@"\begin{center}");
            sb.AppendLine(@"  {\Large\bfseries AlgoCraft --- Algorithme}\\[0.5em]");
            sb.AppendLine($@"  \textit{{Exporté le {DateTime.Now:dd/MM/yyyy à HH:mm}}}");
            sb.AppendLine(@"\end{center}");
            sb.AppendLine(@"\vspace{1em}");
            sb.AppendLine(@"\begin{lstlisting}");
            sb.AppendLine(code);
            sb.AppendLine(@"\end{lstlisting}");

            string resultat = rtbConsole.Text.Trim();
            if (!string.IsNullOrEmpty(resultat))
            {
                sb.AppendLine();
                sb.AppendLine(@"\subsection*{Résultats d'exécution}");
                sb.AppendLine(@"\begin{lstlisting}[language={},basicstyle=\ttfamily\small,frame=single]");
                sb.AppendLine(resultat);
                sb.AppendLine(@"\end{lstlisting}");
            }

            sb.AppendLine(@"\end{document}");
            return sb.ToString();
        }

        // ══════════════════════════════════════════════════════════════════════
        // EXPORT HTML autonome
        // ══════════════════════════════════════════════════════════════════════
        private void ExporterHtml_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(rtbCode.Text))
            {
                MessageBox.Show("Aucun code à exporter !", "Export HTML", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            using (var sfd = new SaveFileDialog())
            {
                sfd.Filter   = "Fichiers HTML (*.html)|*.html|Tous les fichiers (*.*)|*.*";
                sfd.Title    = "Exporter en HTML autonome";
                sfd.FileName = $"AlgoCraft_{DateTime.Now:yyyyMMdd_HHmmss}.html";
                if (sfd.ShowDialog() != DialogResult.OK) return;
                try
                {
                    File.WriteAllText(sfd.FileName, GenererHtml(rtbCode.Text), System.Text.Encoding.UTF8);
                    MessageBox.Show($"HTML exporté avec succès :\n{sfd.FileName}", "Succès",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Erreur lors de l'export HTML : {ex.Message}", "Erreur",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private string GenererHtml(string code)
        {
            string EscHtml(string s) => s
                .Replace("&", "&amp;")
                .Replace("<", "&lt;")
                .Replace(">", "&gt;")
                .Replace("\"", "&quot;");

            // Coloration syntaxique simple côté HTML
            string ColoreCode(string ligne)
            {
                var mots_cles = new[]
                {
                    "Algorithme","Variables","Debut","Fin","Si","Alors","Sinon","FinSi",
                    "TantQue","Tant que","Faire","FinTantQue","Pour","Pas","FinPour",
                    "Repeter","Jusqua","Ecrire","Lire","Fonction","Procedure","Retourner",
                    "entier","reel","chaine","booleen","Vrai","Faux","et","ou","non","mod","div"
                };
                string result = EscHtml(ligne);
                foreach (var mot in mots_cles)
                {
                    result = Regex.Replace(result,
                        $@"\b{Regex.Escape(EscHtml(mot))}\b",
                        $@"<span class=""kw"">{EscHtml(mot)}</span>",
                        RegexOptions.IgnoreCase);
                }
                // Commentaires //
                int slashIdx = result.IndexOf("//");
                if (slashIdx >= 0)
                    result = result.Substring(0, slashIdx) +
                             $@"<span class=""comment"">{result.Substring(slashIdx)}</span>";
                return result;
            }

            string resultat = rtbConsole.Text.Trim();
            var sbLines = new StringBuilder();
            int lineNum = 1;
            foreach (var ligne in code.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n'))
            {
                sbLines.AppendLine(
                    $@"<tr><td class=""ln"">{lineNum++}</td><td>{ColoreCode(ligne)}</td></tr>");
            }

            return $@"<!DOCTYPE html>
<html lang=""fr"">
<head>
<meta charset=""UTF-8""/>
<meta name=""viewport"" content=""width=device-width, initial-scale=1.0""/>
<title>AlgoCraft — Algorithme</title>
<style>
  body {{ font-family: 'Segoe UI', sans-serif; background:#1e2030; color:#cdd6f4; margin:0; padding:20px; }}
  h1   {{ color:#89b4fa; border-bottom:2px solid #313244; padding-bottom:8px; }}
  .meta{{ color:#6c7086; font-size:.85em; margin-bottom:16px; }}
  .code-block {{ background:#181825; border-radius:8px; overflow:auto; border:1px solid #313244; }}
  table {{ border-collapse:collapse; width:100%; font-family:'Courier New',monospace; font-size:13px; }}
  td   {{ padding:2px 8px; vertical-align:top; white-space:pre; }}
  .ln  {{ color:#45475a; text-align:right; user-select:none; min-width:36px; border-right:1px solid #313244; }}
  tr:hover td {{ background:#1e2030; }}
  .kw  {{ color:#89b4fa; font-weight:bold; }}
  .comment {{ color:#6c7086; font-style:italic; }}
  .result-block {{ background:#181825; border-radius:8px; padding:12px 16px; margin-top:20px;
                   border:1px solid #313244; font-family:'Courier New',monospace; white-space:pre-wrap; font-size:13px; }}
  h2   {{ color:#a6e3a1; }}
</style>
</head>
<body>
<h1>&#x1F4CB; AlgoCraft — Algorithme</h1>
<p class=""meta"">Exporté le {DateTime.Now:dddd dd MMMM yyyy à HH:mm}</p>
<div class=""code-block"">
<table>
{sbLines}
</table>
</div>
{(string.IsNullOrEmpty(resultat) ? "" : $@"<h2>Résultats d'exécution</h2><div class=""result-block"">{EscHtml(resultat)}</div>")}
<p class=""meta"" style=""margin-top:32px"">Généré par <strong>AlgoCraft</strong> — éditeur pédagogique de pseudocode</p>
</body>
</html>";
        }

        // ══════════════════════════════════════════════════════════════════════
        // AIDE CONTEXTUELLE PAR MOT-CLÉ
        // ══════════════════════════════════════════════════════════════════════
        private ToolTip _tooltipAide;
        private string  _dernierMotSurvole = null;

        private static readonly Dictionary<string, string> _aideContextuelle =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Algorithme"]  = "Algorithme <nom>\nDéclare le début de l'algorithme et lui donne son nom.",
            ["Variables"]   = "Variables\nBloc de déclaration des variables.\nSyntaxe : <nom> : <type>",
            ["Debut"]       = "Debut\nMarque le début du corps exécutable de l'algorithme.",
            ["Fin"]         = "Fin\nMarque la fin du corps de l'algorithme.",
            ["Si"]          = "Si <condition> Alors\n  ...\nSinon\n  ...\nFinSi\n\nStructure conditionnelle. Sinon est facultatif.",
            ["Alors"]       = "Mot-clé de la structure Si ... Alors ... FinSi.",
            ["Sinon"]       = "Branche alternative de la structure Si ... Alors ... Sinon ... FinSi.",
            ["FinSi"]       = "Ferme la structure conditionnelle Si ... Alors ... FinSi.",
            ["TantQue"]     = "TantQue <condition> Faire\n  ...\nFinTantQue\n\nBoucle tant que la condition est vraie (peut ne pas s'exécuter).",
            ["Faire"]       = "Mot-clé des boucles TantQue et Pour.",
            ["FinTantQue"]  = "Ferme la boucle TantQue.",
            ["Pour"]        = "Pour <var> allant de <début> à <fin> [Pas <pas>] Faire\n  ...\nFinPour\n\nBoucle à nombre d'itérations connu.",
            ["FinPour"]     = "Ferme la boucle Pour.",
            ["Repeter"]     = "Repeter\n  ...\nJusqua <condition>\n\nBoucle répétée jusqu'à ce que la condition soit vraie (s'exécute au moins une fois).",
            ["Jusqua"]      = "Mot-clé final de la boucle Repeter ... Jusqua <condition>.",
            ["Ecrire"]      = "Ecrire(<valeur>)\nAffiche une valeur à l'écran (sortie standard).",
            ["Lire"]        = "Lire(<variable>)\nLit une valeur saisie par l'utilisateur et la stocke dans la variable.",
            ["Fonction"]    = "Fonction <nom>(<param> : <type>) : <typeRetour>\nDébutFonction\n  ...\nFinFonction\n\nDéclare une fonction qui retourne une valeur.",
            ["Procedure"]   = "Procedure <nom>(<param> : <type>)\nDebutProcedure\n  ...\nFinProcedure\n\nDéclare une procédure (pas de valeur de retour).",
            ["Retourner"]   = "Retourner(<expression>)\nRetourne une valeur depuis une fonction.",
            ["entier"]      = "Type entier — nombres entiers relatifs (ex : -3, 0, 42).",
            ["reel"]        = "Type reel — nombres décimaux (ex : 3.14, -2.7).",
            ["chaine"]      = "Type chaine — texte entre guillemets (ex : \"Bonjour\").",
            ["booleen"]     = "Type booleen — valeur logique : Vrai ou Faux.",
            ["tableau"]     = "tableau[<n>] de <type>\nDéclare un tableau de taille n et de type donné.",
            ["Vrai"]        = "Constante booléenne — vrai (équivalent à true).",
            ["Faux"]        = "Constante booléenne — faux (équivalent à false).",
            ["et"]          = "Opérateur logique ET (les deux conditions doivent être vraies).",
            ["ou"]          = "Opérateur logique OU (au moins une condition doit être vraie).",
            ["non"]         = "Opérateur logique NON (négation d'une condition).",
            ["mod"]         = "Opérateur modulo — reste de la division entière.\nEx : 10 mod 3 = 1",
            ["div"]         = "Opérateur division entière.\nEx : 10 div 3 = 3",
        };

        private void InitialiserAideContextuelle()
        {
            _tooltipAide = new ToolTip
            {
                AutoPopDelay = 8000,
                InitialDelay = 600,
                ReshowDelay  = 300,
                ShowAlways   = true,
                ToolTipTitle = "Aide AlgoCraft",
                ToolTipIcon  = ToolTipIcon.Info
            };

            rtbCode.MouseMove += (s, e) =>
            {
                try
                {
                    int charIdx = rtbCode.GetCharIndexFromPosition(e.Location);
                    if (charIdx < 0 || charIdx >= rtbCode.Text.Length) return;

                    // Extraire le mot sous le curseur
                    string texte = rtbCode.Text;
                    int debut = charIdx;
                    while (debut > 0 && (char.IsLetterOrDigit(texte[debut - 1]) || texte[debut - 1] == '_'))
                        debut--;
                    int fin = charIdx;
                    while (fin < texte.Length && (char.IsLetterOrDigit(texte[fin]) || texte[fin] == '_'))
                        fin++;

                    string mot = texte.Substring(debut, fin - debut);
                    if (string.IsNullOrWhiteSpace(mot) || mot == _dernierMotSurvole) return;
                    _dernierMotSurvole = mot;

                    if (_aideContextuelle.TryGetValue(mot, out string aide))
                        _tooltipAide.SetToolTip(rtbCode, aide);
                    else
                        _tooltipAide.SetToolTip(rtbCode, string.Empty);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[MainForm] Tooltip aide: {ex.Message}");
                }
            };
        }

        // ══════════════════════════════════════════════════════════════════════
        // EXÉCUTION PAS-À-PAS
        // ══════════════════════════════════════════════════════════════════════
        private void PasAPasToolStripMenuItem_Click(object sender, EventArgs e)
        {
            string code = rtbCode.Text;
            if (string.IsNullOrWhiteSpace(code))
            {
                MessageBox.Show(
                    "Le code est vide. Écrivez un algorithme avant de lancer l'exécution pas-à-pas.",
                    "Pas-à-pas", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                // FormPasAPas crée son propre interpréteur — pas de partage d'état
                var frm = new FormPasAPas(_interpreteur.EstEnAnglais, code, rtbConsole);
                frm.Show(this);
                frm.DemarrerExecution();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Impossible d'ouvrir la fenêtre pas-à-pas :\n{ex.Message}",
                    "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // EXEMPLES INTÉGRÉS
        // ══════════════════════════════════════════════════════════════════════
        private static Dictionary<string, string> ObtenirExemplesIntegres()
        {
            return new Dictionary<string, string>
            {
                ["eleve_01 — Hello World"] =
@"Algorithme BonjourMonde
Variables
  message : chaine
Debut
  message <- ""Bonjour, monde !""
  Ecrire(message)
Fin",

                ["eleve_02 — Calcul d'une moyenne"] =
@"Algorithme MoyenneTroisNotes
Variables
  note1, note2, note3, moyenne : reel
Debut
  Ecrire(""Entrez la note 1 : "")
  Lire(note1)
  Ecrire(""Entrez la note 2 : "")
  Lire(note2)
  Ecrire(""Entrez la note 3 : "")
  Lire(note3)
  moyenne <- (note1 + note2 + note3) / 3
  Ecrire(""Moyenne : "")
  Ecrire(moyenne)
Fin",

                ["eleve_03 — Maximum de deux nombres"] =
@"Algorithme MaxDeuxNombres
Variables
  a, b : entier
Debut
  Ecrire(""Entrez a : "")
  Lire(a)
  Ecrire(""Entrez b : "")
  Lire(b)
  Si a > b Alors
    Ecrire(""Le maximum est a = "")
    Ecrire(a)
  Sinon
    Ecrire(""Le maximum est b = "")
    Ecrire(b)
  FinSi
Fin",

                ["eleve_04 — Table de multiplication"] =
@"Algorithme TableMultiplication
Variables
  n, i : entier
Debut
  Ecrire(""Entrez un entier n : "")
  Lire(n)
  Pour i allant de 1 à 10 Faire
    Ecrire(n)
    Ecrire("" x "")
    Ecrire(i)
    Ecrire("" = "")
    Ecrire(n * i)
  FinPour
Fin",

                ["eleve_05 — Somme avec TantQue"] =
@"Algorithme SommeEntiers
Variables
  i, n, somme : entier
Debut
  Ecrire(""Entrez n : "")
  Lire(n)
  somme <- 0
  i <- 1
  TantQue i <= n Faire
    somme <- somme + i
    i <- i + 1
  FinTantQue
  Ecrire(""Somme de 1 à "")
  Ecrire(n)
  Ecrire("" = "")
  Ecrire(somme)
Fin",

                ["eleve_06 — Factorielle (récursivité)"] =
@"Algorithme FactorielleRecursive
Variables
  n : entier

Fonction factorielle(x : entier) : entier
DebutFonction
  Si x <= 1 Alors
    Retourner(1)
  Sinon
    Retourner(x * factorielle(x - 1))
  FinSi
FinFonction

Debut
  Ecrire(""Entrez n : "")
  Lire(n)
  Ecrire(""Factorielle("")
  Ecrire(n)
  Ecrire("") = "")
  Ecrire(factorielle(n))
Fin",

                ["eleve_07 — Tri à bulles"] =
@"Algorithme TriBulles
Variables
  t : tableau[10] d'entier
  i, j, temp, n : entier
Debut
  n <- 10
  Ecrire(""Entrez 10 entiers :"")
  Pour i allant de 0 à n-1 Faire
    Lire(t[i])
  FinPour
  Pour i allant de 0 à n-2 Faire
    Pour j allant de 0 à n-i-2 Faire
      Si t[j] > t[j+1] Alors
        temp <- t[j]
        t[j] <- t[j+1]
        t[j+1] <- temp
      FinSi
    FinPour
  FinPour
  Ecrire(""Tableau trié :"")
  Pour i allant de 0 à n-1 Faire
    Ecrire(t[i])
  FinPour
Fin",

                ["prof_01 — Dichotomie"] =
@"Algorithme Dichotomie
Variables
  a, b, milieu : reel
  precision : reel
Debut
  a <- 0
  b <- 2
  precision <- 0.0001
  TantQue (b - a) > precision Faire
    milieu <- (a + b) / 2
    Si milieu * milieu < 2 Alors
      a <- milieu
    Sinon
      b <- milieu
    FinSi
  FinTantQue
  Ecrire(""Racine carrée de 2 ≈ "")
  Ecrire((a + b) / 2)
Fin",

                ["prof_02 — Suite de Fibonacci"] =
@"Algorithme Fibonacci
Variables
  n, i, a, b, c : entier
Debut
  Ecrire(""Nombre de termes : "")
  Lire(n)
  a <- 0
  b <- 1
  Ecrire(a)
  Ecrire(b)
  Pour i allant de 3 à n Faire
    c <- a + b
    Ecrire(c)
    a <- b
    b <- c
  FinPour
Fin",
            };
        }

        private void exporterLeCodeVersUnFichierTexteToolStripMenuItem_Click(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(rtbCode.Text))
                {
                    MessageBox.Show(
                        _estEnAnglais ? "No code to export!" : "Aucun code à exporter !",
                        _estEnAnglais ? "Export Text" : "Export Texte",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning
                    );
                    return;
                }

                using (SaveFileDialog sfd = new SaveFileDialog())
                {
                    sfd.Filter = _estEnAnglais ? "Text Files (*.txt)|*.txt|All Files (*.*)|*.*" : "Fichiers texte (*.txt)|*.txt|Tous les fichiers (*.*)|*.*";
                    sfd.Title = _estEnAnglais ? "Export to Text File" : "Exporter vers fichier texte";
                    sfd.FileName = $"AlgoCraft_Code_{DateTime.Now:yyyyMMdd_HHmmss}.txt";

                    if (sfd.ShowDialog() == DialogResult.OK)
                    {
                        ExporterVersFichierTexte(rtbCode.Text, sfd.FileName);

                        MessageBox.Show(
                            _estEnAnglais ? $"Code successfully exported to:\n{sfd.FileName}" : $"Code exporté avec succès vers :\n{sfd.FileName}",
                            _estEnAnglais ? "Success" : "Succès",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information
                        );
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    _estEnAnglais ? $"Error exporting text file: {ex.Message}" : $"Erreur lors de l'export texte : {ex.Message}",
                    _estEnAnglais ? "Error" : "Erreur",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }

        private void ExporterVersFichierTexte(string code, string filePath)
        {
            // En-tête du fichier
            var contenu = new StringBuilder();

            contenu.AppendLine("=".PadRight(60, '='));
            contenu.AppendLine(_estEnAnglais ? "ALGOCRAFT CODE EXPORT" : "EXPORT CODE ALGOCRAFT");
            contenu.AppendLine(_estEnAnglais ? $"Export Date: {DateTime.Now:yyyy-MM-dd HH:mm:ss}" : $"Date d'export : {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            contenu.AppendLine("=".PadRight(60, '='));
            contenu.AppendLine();

            // Ajouter le code
            contenu.AppendLine(_estEnAnglais ? "SOURCE CODE:" : "CODE SOURCE :");
            contenu.AppendLine("-".PadRight(60, '-'));
            contenu.AppendLine(code);
            contenu.AppendLine("-".PadRight(60, '-'));
            contenu.AppendLine();

            // Informations supplémentaires
            contenu.AppendLine(_estEnAnglais ? "FILE INFORMATION:" : "INFORMATIONS FICHIER :");
            contenu.AppendLine(_estEnAnglais ? $"Lines: {rtbCode.Lines.Length}" : $"Lignes : {rtbCode.Lines.Length}");
            contenu.AppendLine(_estEnAnglais ? $"Characters: {code.Length}" : $"Caractères : {code.Length}");
            contenu.AppendLine(_estEnAnglais ? $"Language: {(_estEnAnglais ? "English" : "French")}" : $"Langue : {(_estEnAnglais ? "Anglais" : "Français")}");

            File.WriteAllText(filePath, contenu.ToString(), Encoding.UTF8);
        }


        #endregion


        #region Copier / Couper / Coller / selectll
        // Dans MainForm.cs - Vérifiez que vous avez ces méthodes :
        private void copierLigneCtrlCToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // Votre code pour copier une ligne
            int lineIndex = rtbCode.GetLineFromCharIndex(rtbCode.SelectionStart);
            Clipboard.SetText(rtbCode.Lines[lineIndex]);
        }

        private void couperLigneCtrlXToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // Votre code pour couper une ligne
            int lineIndex = rtbCode.GetLineFromCharIndex(rtbCode.SelectionStart);
            Clipboard.SetText(rtbCode.Lines[lineIndex]);
            var lines = rtbCode.Lines.ToList();
            lines.RemoveAt(lineIndex);
            rtbCode.Lines = lines.ToArray();
        }

        private void collerLigneCtrlVToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // Votre code pour coller une ligne
            int lineIndex = rtbCode.GetLineFromCharIndex(rtbCode.SelectionStart);
            var lines = rtbCode.Lines.ToList();
            if (Clipboard.ContainsText())
            {
                string[] clipboardLines = Clipboard.GetText().Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
                lines.InsertRange(lineIndex, clipboardLines);
                rtbCode.Lines = lines.ToArray();
            }
        }

        private void selctionnerToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // Votre code pour sélectionner tout
            rtbCode.SelectAll();
        }
        #endregion

        #region Gestion des fichiers .agc
        private void EnregistrerSous()
        {
            SaveFileDialog sfd = new SaveFileDialog();
            sfd.Filter = "Fichiers AlgoCraft (*.agc)|*.agc";
            sfd.DefaultExt = "agc";
            sfd.AddExtension = true;

            if (sfd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    string nomFichier = Path.GetFileName(sfd.FileName);
                    string cheminComplet = sfd.FileName;

                    // 🔥 ÉCRIRE LE FICHIER SUR LE DISQUE
                    File.WriteAllText(cheminComplet, rtbCode.Text, Encoding.UTF8);

                    // 🔥 AJOUTER LE FICHIER AU PROJET
                    AjouterFichierProjet(nomFichier, rtbCode.Text);

                    // 🔥 METTRE À JOUR LE CHEMIN DU PROJET
                    CurrentProjectPath = Path.GetDirectoryName(cheminComplet);
                    currentFilePath = cheminComplet;

                    MessageBox.Show("Fichier enregistré sous : " + nomFichier, "Enregistrement réussi",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Erreur lors de l'enregistrement : " + ex.Message,
                        "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private string OpenAgc()
        {
            using (OpenFileDialog ofd = new OpenFileDialog()
            {
                Filter = "Fichiers AlgoCraft (*.agc)|*.agc|Tous les fichiers (*.*)|*.*"
            })
            {
                if (ofd.ShowDialog() == DialogResult.OK)
                    return File.ReadAllText(ofd.FileName);
            }
            return null;
        }

        public void OpenFile(string path) => rtbCode.Text = File.ReadAllText(path);
        #endregion

        #region Aide
        private void aideToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "https://algo-craft-ten.vercel.app/",
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erreur : " + ex.Message);
            }
        }
        #endregion

        #region Panels dynamiques (Boucles / Procédures / Maths)
        private void btnBoucles_Click(object sender, EventArgs e) => ActiverPanel(pnlBoucles, btnBoucles);
        private void btnProcedFonction_Click(object sender, EventArgs e) => ActiverPanel(pnlProcedFonction, btnProcedFonction);
        private void btnFontionMath_Click(object sender, EventArgs e) => ActiverPanel(pnlFontionMath, btnFontionMath);

        private void ActiverPanel(Panel panelActif, Button boutonActif)
        {
            pnlBoucles.Visible = pnlProcedFonction.Visible = pnlFontionMath.Visible = false;
            pnlBoucles.Visible = (panelActif == pnlBoucles);
            pnlProcedFonction.Visible = (panelActif == pnlProcedFonction);
            pnlFontionMath.Visible = (panelActif == pnlFontionMath);

            btnBoucles.BackColor = btnProcedFonction.BackColor = btnFontionMath.BackColor = Color.LightGray;
            boutonActif.BackColor = Color.White;
        }
        #endregion

        private void aProposAlgoCraftToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using (var form = new FormCredits())
                form.ShowDialog(this);
        }

        #region Methode Form_Load
        private void Form1_Load(object sender, EventArgs e)
        {
            // thème par défaut
            AppliquerThemeWhite();

            // 🔥 RÉAPPLIQUER LA LANGUE AU CAS OÙ
            AppliquerLangue();

            // Squelette Algorithme
            // Exemple d'algorithme démontrant Fonctions et Procédures
            rtbCode.Text =
        @"Algorithme ExempleFonctionsProcedures
Variables
    a : entier
    b : entier
    res : entier

Debut
    // Initialisation
    a <- 2
    b <- 3

    // Appel d'une fonction (retourne une valeur)
    res <- Somme(a, b)
    Ecrire(""Somme = "", res)    // attend : Somme = 5

    // Appel d'une procédure (modifie la variable passée)
    Incrementer(a)
    Ecrire(""a après Incrementer = "", a)   // attend : a après Incrementer = 3

Fin

Fonction Somme(x : entier, y : entier) : entier
DebutFonction
    c : entier
    c <- x + y
    Retour <- c
FinFonction

Procedure Incrementer(var1 : entier)
DebutProcedure
    var1 <- var1 + 1
FinProcedure";

            // Placer le curseur
            int debutIndex = rtbCode.Text.IndexOf("Debut") + "Debut".Length + 1;
            rtbCode.SelectionStart = debutIndex;
            rtbCode.SelectionLength = 0;
            rtbCode.Focus();
        }
        #endregion

        #region Methode InsererTexte
        private void InsererTexte(string texte)
        {
            if (string.IsNullOrEmpty(texte)) return;

            // Normaliser les fins de ligne
            string normalized = texte.Replace("\r\n", "\n");

            // Cas 1: texte mono-ligne (pas de saut de ligne) -> ajouter ';' si manquant
            if (!normalized.Contains('\n'))
            {
                string t = normalized.TrimEnd();
                if (!t.EndsWith(";"))
                    t += ";";
                // ajouter un espace pour ne pas coller le curseur
                texte = t + " ";
            }
            else
            {
                // Cas 2: texte se termine par un saut de ligne et ne contient qu'une seule ligne utile
                // Exemple: "Ecrire(\"msg\")\n" -> on veut "Ecrire(\"msg\");\n"
                // Detecter si le texte ne contient qu'un saut final (ou des espaces) après la ligne
                int firstNewline = normalized.IndexOf('\n');
                string firstLine = normalized.Substring(0, firstNewline).TrimEnd();

                // S'il n'y a qu'un seul saut (la première occurence est la dernière non vide),
                // et la partie après le saut ne contient pas d'autres instructions, on traite comme mono-ligne
                string after = normalized.Substring(firstNewline + 1);
                bool afterIsEmptyOrWhitespace = string.IsNullOrWhiteSpace(after.Replace("\n", "").Replace("\r", ""));

                if (!firstLine.Contains("\n") && afterIsEmptyOrWhitespace)
                {
                    string t = firstLine;
                    if (!t.EndsWith(";")) t += ";";
                    // Reconstruire avec le même type de saut de ligne que l'éditeur
                    texte = t + "\n";
                }
                // else: conserver tel quel (textes multi-lignes complexes)
            }

            int pos = rtbCode.SelectionStart;
            rtbCode.Text = rtbCode.Text.Insert(pos, texte);
            rtbCode.SelectionStart = pos + texte.Length;
            rtbCode.Focus();
        }
        #endregion

        #region tous les boutons
        private void btnTester_Click(object sender, EventArgs e)
        {
            try
            {
                string code = rtbCode.Text;

                if (string.IsNullOrWhiteSpace(code))
                {
                    MessageBox.Show(
                        _estEnAnglais ? "The code is empty!" : "Le code est vide !",
                        _estEnAnglais ? "Warning" : "Attention",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning
                    );
                    return;
                }

                // 🔥 VIDER LES ANCIENNES DÉCLARATIONS AVANT CHAQUE EXÉCUTION
                ViderElementsDeclares();

                // L'interpréteur gère automatiquement la traduction
                _interpreteur.Executer(code);
            }
            catch (OperationCanceledException)
            {
                rtbErreur.AppendText(GetTraduction("MessageLectureAnnulee") + "\n");
            }
            catch (Exception ex)
            {
                rtbErreur.AppendText(string.Format(GetTraduction("MessageErreurGenerale"), ex.Message) + "\n");
            }
        }
        #endregion

        #region boutons pour faciliter la saisie Ecrire/Lire...  
        private void btnEcrire_Click(object sender, EventArgs e)
        {
            string texte = GetTraduction("EcrireText");
            System.Diagnostics.Debug.WriteLine($"btnEcrire: '{texte}';"); // Debug
            InsererTexte(texte);
        }

        private void btnLire_Click(object sender, EventArgs e)
        {
            string texte = GetTraduction("LireText");
            System.Diagnostics.Debug.WriteLine($"btnLire: '{texte}'"); // Debug
            InsererTexte(texte);
        }

        private void btnAffectation_Click(object sender, EventArgs e)
        {
            string texte = GetTraduction("AffectationText");
            System.Diagnostics.Debug.WriteLine($"btnAffectation: '{texte}'"); // Debug
            InsererTexte(texte);
        }

        private void btnSi_Click(object sender, EventArgs e)
        {
            string texte = GetTraduction("SiText");
            System.Diagnostics.Debug.WriteLine($"btnSi: '{texte}'"); // Debug
            InsererTexte(texte);
        }

        private void btnSiSinon_Click(object sender, EventArgs e)
        {
            string texte = GetTraduction("SiSinonText");
            System.Diagnostics.Debug.WriteLine($"btnSiSinon: '{texte}'"); // Debug
            InsererTexte(texte);
        }
        //COMMENTER LES LIGNES
        private void btnComment_Click(object sender, EventArgs e)
        {
            try
            {
                int selStart = rtbCode.SelectionStart;
                int selLength = rtbCode.SelectionLength;

                int startLine = rtbCode.GetLineFromCharIndex(selStart);
                int endCharIndex = selStart + Math.Max(0, selLength - 1);
                int endLine = rtbCode.GetLineFromCharIndex(endCharIndex);

                var lines = rtbCode.Lines.ToList();

                // Définit si toutes les lignes sélectionnées sont déjà commentées
                bool toutesCommentees = true;
                for (int i = startLine; i <= endLine && i < lines.Count; i++)
                {
                    if (!lines[i].TrimStart().StartsWith("//"))
                    {
                        toutesCommentees = false;
                        break;
                    }
                }

                // Appliquer commentaire ou décommenter (toggle)
                for (int i = startLine; i <= endLine && i < lines.Count; i++)
                {
                    if (toutesCommentees)
                    {
                        int idx = lines[i].IndexOf("//");
                        if (idx >= 0)
                            lines[i] = lines[i].Remove(idx, 2);
                    }
                    else
                    {
                        lines[i] = "//" + lines[i];
                    }
                }

                rtbCode.Lines = lines.ToArray();

                // Restaurer la sélection sur les mêmes lignes
                int newSelStart = rtbCode.GetFirstCharIndexFromLine(startLine);
                int lastLineFirstChar = rtbCode.GetFirstCharIndexFromLine(Math.Min(endLine, rtbCode.Lines.Length - 1));
                int newSelLength = (lastLineFirstChar + rtbCode.Lines[Math.Min(endLine, rtbCode.Lines.Length - 1)].Length) - newSelStart;

                rtbCode.SelectionStart = Math.Max(0, newSelStart);
                rtbCode.SelectionLength = Math.Max(0, newSelLength);
                rtbCode.Focus();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erreur lors du commentaire de la ligne : " + ex.Message, "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnTantQue_Click(object sender, EventArgs e)
        {
            string texte = GetTraduction("TantQueText");
            System.Diagnostics.Debug.WriteLine($"btnTantQue: '{texte}'"); // Debug
            InsererTexte(texte);
        }

        private void btnRepeter_Click(object sender, EventArgs e)
        {
            string texte = GetTraduction("RepeterText");
            System.Diagnostics.Debug.WriteLine($"btnRepeter: '{texte}'"); // Debug
            InsererTexte(texte);
        }

        private void btnPour_Click(object sender, EventArgs e)
        {
            // Insérer un modèle de boucle "Pour" en utilisant la syntaxe "allant de"
            string texte = GetTraduction("PourText");
            if (string.IsNullOrWhiteSpace(texte))
                texte = "Pour i allant de 1 à N Faire\n\nFinPour\n";

            // Remplacer l'opérateur d'affectation "<-" par la forme "allant de" si présent
            try
            {
                // remplacer les variantes "<-" ou "< -" par "allant de"
                texte = Regex.Replace(texte, @"<\s*-\s*", "allant de ", RegexOptions.IgnoreCase);
            }
            catch
            {
                // en cas d'erreur de regex, conserver le texte d'origine
            }

            System.Diagnostics.Debug.WriteLine($"btnPour: '{texte}'"); // Debug
            InsererTexte(texte);
        }

        private void btnAbsolu_Click(object sender, EventArgs e)
        {
            string texte = GetTraduction("AbsoluText");
            System.Diagnostics.Debug.WriteLine($"btnAbsolu: '{texte}'"); // Debug
            InsererTexte(texte);
        }

        private void btnRacine_Click(object sender, EventArgs e)
        {
            string texte = GetTraduction("RacineText");
            System.Diagnostics.Debug.WriteLine($"btnRacine: '{texte}'"); // Debug
            InsererTexte(texte);
        }
        private void btnCos_Click(object sender, EventArgs e) => InsererTexte("Cos()");
        private void btnSin_Click(object sender, EventArgs e) => InsererTexte("Sin()");
        private void btnTan_Click(object sender, EventArgs e) => InsererTexte("Tan()");
        private void btnMaximum_Click(object sender, EventArgs e) => InsererTexte("Maximum(, )");
        private void btnMinimum_Click(object sender, EventArgs e) => InsererTexte("Minimum(, )");
        private void btnPuissance_Click(object sender, EventArgs e) => InsererTexte("Puissance(, )");
        #endregion

        #region coloration des mots clés
        private bool isColoring = false;

        private void rtbCode_TextChanged(object sender, EventArgs e)
        {
            if (isColoring) return;
            isColoring = true;

            if (!modificationAutomatique)
            {
                historiqueUndo.Push(rtbCode.Text);
                historiqueRedo.Clear();
            }

            int selectionStart = rtbCode.SelectionStart;
            int selectionLength = rtbCode.SelectionLength;

            Point scrollPos = GetScrollPos(rtbCode);

            rtbCode.Select(0, rtbCode.TextLength);
            rtbCode.SelectionColor = Color.Black;
            try
            {
                rtbCode.SelectionFont = new Font(rtbCode.Font, FontStyle.Regular);
                rtbCode.SelectionBackColor = rtbCode.BackColor; // clear previous error highlights
            }
            catch (Exception exSel)
            {
                System.Diagnostics.Debug.WriteLine($"[MainForm] Réinitialisation style: {exSel.Message}");
            }

            ColoriserTexteComplet();

            rtbCode.SelectionStart = selectionStart;
            rtbCode.SelectionLength = selectionLength;
            rtbCode.SelectionColor = rtbCode.ForeColor;

            SetScrollPos(rtbCode, scrollPos);

            isColoring = false;

            //Appeler le service d'autocomplétion
            _autoCompletionService.AfficherSuggestions();

            // Réinitialiser marques d'erreur visuelles quand le texte change
            _lignesErreurs.Clear();
            pnlNbLignes.Invalidate();

        }

        private void ColoriserTexteComplet()
        {
            // Utilisez _estEnAnglais au lieu de estEnAnglais
            if (_estEnAnglais)
            {
                ColoriserTexteAnglais();
            }
            else
            {
                ColoriserTexteFrancais();
            }
        }

        private void ColoriserTexteFrancais()
        {
            // 1️⃣ Fonctions mathématiques (français)
            ColoriserMotCle(@"(?<!\w)(Absolu|Racine|Cos|Sin|Tan|Maximum|Minimum|Puissance|Arrondi|Logarithme|Exponentielle|Alea|Modulo)(?!\w)", Color.DarkOrange);

            // 2️⃣ Mots-clés standards (français)
            ColoriserMotCle(@"(?<!\w)(Ecrire|Lire)(?!\w)", Color.Blue);
            ColoriserMotCle(@"(?<!\w)(Si|Alors|Sinon|FinSi)(?!\w)", Color.DarkCyan);
            ColoriserMotCle(@"(?<!\w)(Pour|FinPour|Tant|Faire|FinTantQue|Repeter|Jusqu'a)(?!\w)", Color.MediumVioletRed);
            ColoriserMotCle(@"(?<!\w)(Algorithme|Variables|Debut|Fin)(?!\w)", Color.DarkBlue);

            // 3️⃣ Procédures et Fonctions (français)
            ColoriserMotCle(@"(?<!\w)(Procedure|DebutProcedure|FinProcedure|Fonction|DebutFonction|FinFonction|Retourne)(?!\w)", Color.MediumSlateBlue);

            // 4️⃣ Déclaration de variable (français)
            ColoriserMotCle(@"(?<!\w)(Variable)(?!\w)", Color.DodgerBlue);

            // 5️⃣ Types de variables (français)
            ColoriserMotCle(@"(?<!\w)(entier|reel|chaine|booleen)(?!\w)", Color.DarkOrange);

            // 6️⃣ Chaînes de caractères
            ColoriserMotCle("\"[^\"]*\"", Color.ForestGreen);

            // 7️⃣ Commentaires
            ColoriserMotCle("//.*$", Color.Gray);
        }

        private void ColoriserTexteAnglais()
        {
            // 1️⃣ Fonctions mathématiques (anglais)
            ColoriserMotCle(@"(?<!\w)(Abs|Sqrt|Cos|Sin|Tan|Max|Min|Pow|Round|Log|Exp|Random|Mod)(?!\w)", Color.DarkOrange);

            // 2️⃣ Mots-clés standards (anglais)
            ColoriserMotCle(@"(?<!\w)(Print|Read)(?!\w)", Color.Blue);
            ColoriserMotCle(@"(?<!\w)(If|Then|Else|EndIf)(?!\w)", Color.DarkCyan);
            ColoriserMotCle(@"(?<!\w)(For|EndFor|While|Do|EndWhile|Repeat|Until)(?!\w)", Color.MediumVioletRed);
            ColoriserMotCle(@"(?<!\w)(Algorithm|Variables|Begin|End)(?!\w)", Color.DarkBlue);

            // 3️⃣ Procédures et Fonctions (anglais)
            ColoriserMotCle(@"(?<!\w)(Procedure|BeginProcedure|EndProcedure|Function|BeginFunction|EndFunction|Return)(?!\w)", Color.MediumSlateBlue);

            // 4️⃣ Déclaration de variable (anglais)
            ColoriserMotCle(@"(?<!\w)(Variable)(?!\w)", Color.DodgerBlue);

            // 5️⃣ Types de variables (anglais)
            ColoriserMotCle(@"(?<!\w)(integer|real|string|boolean)(?!\w)", Color.DarkOrange);

            // 6️⃣ Chaînes de caractères
            ColoriserMotCle("\"[^\"]*\"", Color.ForestGreen);

            // 7️⃣ Commentaires
            ColoriserMotCle("//.*$", Color.Gray);
        }


        // Méthode de coloration
        private void ColoriserMotCle(string motif, Color couleur)
        {
            try
            {
                var regex = new Regex(motif, RegexOptions.Multiline | RegexOptions.IgnoreCase);
                foreach (Match match in regex.Matches(rtbCode.Text))
                {
                    // Vérifier que le match n'est pas déjà coloré (dans une chaîne ou commentaire)
                    if (!EstDejaColore(match.Index, match.Length))
                    {
                        rtbCode.Select(match.Index, match.Length);
                        rtbCode.SelectionColor = couleur;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erreur coloration motif {motif}: {ex.Message}");
            }
        }

        private bool EstDejaColore(int index, int longueur)
        {
            string texteAvant = rtbCode.Text.Substring(0, index);

            // Compter les guillemets avant la position
            int guillemetsAvant = texteAvant.Count(c => c == '"');
            bool dansChaine = guillemetsAvant % 2 == 1;

            // 🔥 CORRECTION : Vérifier les commentaires correctement
            int dernierCommentaire = texteAvant.LastIndexOf("//");
            bool dansCommentaire = dernierCommentaire != -1;

            if (dansCommentaire)
            {
                // Vérifier s'il y a un saut de ligne après le commentaire
                int dernierSautLigne = texteAvant.LastIndexOf('\n');
                dansCommentaire = dernierCommentaire > dernierSautLigne;
            }

            return dansChaine || dansCommentaire;
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern int GetScrollPos(IntPtr hWnd, int nBar);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern int SetScrollPos(IntPtr hWnd, int nBar, int nPos, bool bRedraw);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern int SendMessage(IntPtr hWnd, int wMsg, int wParam, int lParam);

        private const int SB_VERT = 1;
        private const int WM_VSCROLL = 0x115;
        private const int SB_THUMBPOSITION = 4;

        private Point GetScrollPos(RichTextBox box) => new Point(0, GetScrollPos(box.Handle, SB_VERT));

        private void SetScrollPos(RichTextBox box, Point pos)
        {
            SetScrollPos(box.Handle, SB_VERT, pos.Y, true);
            SendMessage(box.Handle, WM_VSCROLL, SB_THUMBPOSITION + 0x10000 * pos.Y, 0);
        }
        #endregion

        #region Numérotation des lignes
        private void pnlNbLignes_Paint(object sender, PaintEventArgs e)
        {
            e.Graphics.Clear(rtbCode.BackColor);

            using (SolidBrush brush = new SolidBrush(Color.DimGray))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Far;

                int firstCharIndex = rtbCode.GetCharIndexFromPosition(new Point(0, 0));
                int firstLine = rtbCode.GetLineFromCharIndex(firstCharIndex);

                for (int i = firstLine; i < rtbCode.Lines.Length; i++)
                {
                    Point p = rtbCode.GetPositionFromCharIndex(rtbCode.GetFirstCharIndexFromLine(i));
                    int y = p.Y;

                    if (y > pnlNbLignes.Height) break;

                    // Si la ligne est en erreur, dessiner le numéro en rouge
                    if (_lignesErreurs.Contains(i))
                    {
                        using (SolidBrush errBrush = new SolidBrush(Color.Red))
                        {
                            e.Graphics.DrawString((i + 1).ToString(), rtbCode.Font, errBrush,
                                                  pnlNbLignes.Width - 5, y, sf);
                        }
                    }
                    else
                    {
                        e.Graphics.DrawString((i + 1).ToString(), rtbCode.Font, brush,
                                              pnlNbLignes.Width - 5, y, sf);
                    }
                }
            }
        }


        private int GetFirstVisibleLineIndex()
        {
            int charIndex = rtbCode.GetCharIndexFromPosition(new Point(0, 0));
            return rtbCode.GetLineFromCharIndex(charIndex);
        }

        private int GetVisibleLineCount()
        {
            int charIndex = rtbCode.GetCharIndexFromPosition(new Point(0, rtbCode.ClientRectangle.Height));
            int lastVisibleLine = rtbCode.GetLineFromCharIndex(charIndex);
            int firstVisibleLine = GetFirstVisibleLineIndex();
            return Math.Max(1, lastVisibleLine - firstVisibleLine + 1);
        }
        #endregion

        #region Evenement nouveauToolStripMenuItem
        private void nouveauToolStripMenuItem_Click(object sender, EventArgs e)
        {
            FormNouveauProjet form = new FormNouveauProjet();
            form.Owner = this; // 👈 important : permet d'accéder à rtbCode depuis CreateProjectForm
            form.ShowDialog();

        }

        #endregion

        #region Evenement btnNouveau
        private void btnNouveau_Click(object sender, EventArgs e)
        {
            FormNouveauProjet form = new FormNouveauProjet();
            form.Owner = this; // 👈 important : permet d'accéder à rtbCode depuis CreateProjectForm
            form.ShowDialog();
        }
        #endregion

        #region Partager le code
        private void partageToolStripMenuItem_Click(object sender, EventArgs e)
        {
            FormPartage frm = new FormPartage(rtbCode.Text); // 'this' comme parent MDI
            frm.Show();
        }
        #endregion

        #region bouton retour avancer et reculer
        private Stack<string> historiqueUndo = new Stack<string>();
        private Stack<string> historiqueRedo = new Stack<string>();
        private bool modificationAutomatique = false;
        private void Undo()
        {
            if (historiqueUndo.Count > 1)
            {
                modificationAutomatique = true;

                string etatActuel = historiqueUndo.Pop();
                historiqueRedo.Push(etatActuel);

                rtbCode.Text = historiqueUndo.Peek();
                rtbCode.SelectionStart = rtbCode.Text.Length;

                modificationAutomatique = false;
            }
        }
        private void Redo()
        {
            if (historiqueRedo.Count > 0)
            {
                modificationAutomatique = true;

                string prochain = historiqueRedo.Pop();
                historiqueUndo.Push(prochain);

                rtbCode.Text = prochain;
                rtbCode.SelectionStart = rtbCode.Text.Length;

                modificationAutomatique = false;
            }
        }

        private void btnUndo_Click(object sender, EventArgs e)
        {
            Undo();
        }

        private void btnRedo_Click(object sender, EventArgs e)
        {
            Redo();
        }

        #endregion

        #region symbole button nouveau, ouvrir fichier ,enregistrer
        private void btnEnregistrer_Click(object sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(_fichierActif))
            {
                // 🔥 SAUVEGARDER LE FICHIER ACTUEL DANS LE DICTIONNAIRE
                _fichiersProjet[_fichierActif] = rtbCode.Text;

                // 🔥 SAUVEGARDER SUR LE DISQUE
                SauvegarderFichier(_fichierActif, rtbCode.Text);
                MessageBox.Show("Fichier enregistré !");
            }
            else
            {
                EnregistrerSous();
            }
        }
        private void btnOuvrirFichier_Click(object sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.Filter = "Fichiers AlgoCraft (*.agc)|*.agc";
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    string code = File.ReadAllText(ofd.FileName);
                    string nomFichier = Path.GetFileName(ofd.FileName); // 🔥 RÉCUPÉRER LE NOM DU FICHIER

                    // 🔥 AJOUTER LE FICHIER AU PROJET
                    AjouterFichierProjet(nomFichier, code);

                    // 🔥 METTRE À JOUR LE CHEMIN DU PROJET
                    CurrentProjectPath = Path.GetDirectoryName(ofd.FileName);

                    // Le chargement se fait automatiquement dans AjouterFichierProjet
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Erreur lors du chargement du fichier : " + ex.Message);
                }
            }
        }
        #endregion

        private void btnProcedure_Click(object sender, EventArgs e)
        {
            InsererTexte(
        @"Procedure Nom_Procedure(param1 : entier, param2 : chaine)
DebutProcedure
    
FinProcedure

");
        }

        private void btnFonction_Click(object sender, EventArgs e)
        {
            InsererTexte(
        @"Fonction Nom_Fonction(param1 : entier, param2 : chaine) Retourne entier
DebutFonction
    
FinFonction

");
        }

        #region gestion du langage
        private void ChangerLangue(string codeLangue)
        {
            //  CORRECTION : Déterminez _estEnAnglais basé sur le codeLangue
            _estEnAnglais = (codeLangue == "en");

            // 1. Mettre à jour l'interpréteur
            _interpreteur.ChangerLangue(_estEnAnglais); //  Utilisez _estEnAnglais

            // 2. Mettre à jour l'interface
            AppliquerLangue();

            // 3. Mettre à jour les suggestions d'auto-complétion
            MettreAJourSuggestionsLangue();

            //  4. FORCER LE RAFRAÎCHISSEMENT DE LA COLORATION
            RafraichirColorationSyntaxique();

            // 5. Demander la traduction du code existant
            DemanderTraductionCode();

            // 6. Afficher un message de confirmation
            AfficherMessageConfirmation();
        }

        private void RafraichirColorationSyntaxique()
        {
            if (isColoring) return;

            isColoring = true;
            try
            {
                int selectionStart = rtbCode.SelectionStart;
                int selectionLength = rtbCode.SelectionLength;

                // Réinitialiser toute la coloration
                rtbCode.Select(0, rtbCode.TextLength);
                rtbCode.SelectionColor = Color.Black;

                // Re-appliquer la coloration
                ColoriserTexteComplet();

                // Restaurer la sélection
                rtbCode.SelectionStart = selectionStart;
                rtbCode.SelectionLength = selectionLength;
                rtbCode.SelectionColor = rtbCode.ForeColor;
            }
            finally
            {
                isColoring = false;
            }
        }

        private void AppliquerTraduction(string codeLangue)
        {
            try
            {

                CultureInfo culture = new CultureInfo(codeLangue);

                // Menu Fichier
                fichierToolStripMenuItem.Text = rm.GetString("fichierToolStripMenuItem", culture);
                nouveauToolStripMenuItem.Text = rm.GetString("nouveauToolStripMenuItem", culture);
                ouvrirToolStripMenuItem.Text = rm.GetString("ouvrirToolStripMenuItem", culture);
                enregistrerToolStripMenuItem.Text = rm.GetString("enregistrerToolStripMenuItem", culture);
                enregistrerSousToolStripMenuItem.Text = rm.GetString("enregistrerSousToolStripMenuItem", culture);
                exporterLeCodeVersUnFichierTexteToolStripMenuItem.Text = rm.GetString("exporterLeCodeVersUnFichierTexteToolStripMenuItem", culture);
                exporterEnFichierPDFToolStripMenuItem.Text = rm.GetString("exporterEnFichierPDFToolStripMenuItem", culture);
                quitterToolStripMenuItem.Text = rm.GetString("quitterToolStripMenuItem", culture);

                //  Menu Edition
                editionToolStripMenuItem.Text = rm.GetString("editionToolStripMenuItem", culture);
                copierLigneCtrlCToolStripMenuItem.Text = rm.GetString("copierLigneCtrlCToolStripMenuItem", culture);
                couperLigneCtrlXToolStripMenuItem.Text = rm.GetString("couperLigneCtrlXToolStripMenuItem", culture);
                collerLigneCtrlVToolStripMenuItem.Text = rm.GetString("collerLigneCtrlVToolStripMenuItem", culture);
                selctionnerToolStripMenuItem.Text = rm.GetString("selctionnerToolStripMenuItem", culture);

                //// Menu Affichage
                //affichageToolStripMenuItem.Text = rm.GetString("affichageToolStripMenuItem", culture);
                //barreDoutilToolStripMenuItem.Text = rm.GetString("barreDoutilToolStripMenuItem", culture);
                //cadreDePresentationToolStripMenuItem.Text = rm.GetString("cadreDePresentationToolStripMenuItem", culture);

                ////  Menu Exécuter
                //executerToolStripMenuItem.Text = rm.GetString("executerToolStripMenuItem", culture);
                //compilerToolStripMenuItem.Text = rm.GetString("compilerToolStripMenuItem", culture);
                //tToolStripMenuItem.Text = rm.GetString("tToolStripMenuItem", culture);

                //  Menu Traduction
                traductionToolStripMenuItem.Text = rm.GetString("traductionToolStripMenuItem", culture);
                langageCToolStripMenuItem.Text = rm.GetString("langageCToolStripMenuItem", culture);
                langageCCToolStripMenuItem1.Text = rm.GetString("langageCCToolStripMenuItem1", culture);
                langagePythonToolStripMenuItem.Text = rm.GetString("langagePythonToolStripMenuItem", culture);

                // 🧾 Menu Thème
                activerLeModeSombreToolStripMenuItem.Text = rm.GetString("activerLeModeSombreToolStripMenuItem", culture);
                BlackToolStripMenuItem.Text = rm.GetString("BlackToolStripMenuItem", culture);
                whiteToolStripMenuItem.Text = rm.GetString("whiteToolStripMenuItem", culture);
                blueNightToolStripMenuItem.Text = rm.GetString("blueNightToolStripMenuItem", culture);

                // 🧾 Menu Aide
                aideToolStripMenuItem.Text = rm.GetString("aideToolStripMenuItem", culture);
                aideBToolStripMenuItem1.Text = rm.GetString("aideBToolStripMenuItem1", culture);
                aProposAlgoCraftToolStripMenuItem.Text = rm.GetString("aProposAlgoCraftToolStripMenuItem", culture);

                // 🧾 Menu Option
                optionToolStripMenuItem.Text = rm.GetString("optionToolStripMenuItem", culture);
                partageToolStripMenuItem.Text = rm.GetString("partageToolStripMenuItem", culture);

                // 🔖 Autres contrôles du formulaire
                lblApropos.Text = rm.GetString("lblApropos", culture);
                btnProjets.Text = rm.GetString("btnProjets", culture);
                btnBoucles.Text = rm.GetString("btnBoucles", culture);
                gpbBoucles.Text = rm.GetString("gpbBoucles", culture);
                btnEcrire.Text = rm.GetString("btnEcrire", culture);
                btnLire.Text = rm.GetString("btnLire", culture);
                btnAffectation.Text = rm.GetString("btnAffectation", culture);
                btnSi.Text = rm.GetString("btnSi", culture);
                btnSi_Sinon.Text = rm.GetString("btnSi_Sinon", culture);
                btnCommentaire.Text = rm.GetString("btnCommentaire", culture);

                // 🌀 Itérations
                gpbiteration.Text = rm.GetString("gpbiteration", culture);
                btnTanque.Text = rm.GetString("btnTanque", culture);
                btnRepeter.Text = rm.GetString("btnRepeter", culture);
                btnPour.Text = rm.GetString("btnPour", culture);

                // 🧩 Procédures / Fonctions
                btnProcedFonction.Text = rm.GetString("btnProcedFonction", culture);
                btnProcedure.Text = rm.GetString("btnProcedure", culture);
                btnFonction.Text = rm.GetString("btnFonction", culture);

                // 🔢 Fonctions mathématiques
                btnFontionMath.Text = rm.GetString("btnFontionMath", culture);
                btnAbsolu.Text = rm.GetString("btnAbsolu", culture);
                btnCaree.Text = rm.GetString("btnCaree", culture);
                btnCos.Text = rm.GetString("btnCos", culture);
                btnSin.Text = rm.GetString("btnSin", culture);
                btnTan.Text = rm.GetString("btnTan", culture);
                btnMAx.Text = rm.GetString("btnMAx", culture);
                btnMin.Text = rm.GetString("btnMin", culture);
                btnPow.Text = rm.GetString("btnPow", culture);
                btnTester.Text = rm.GetString("btnTester", culture);

                MessageBox.Show("Langue appliquée : " + codeLangue.ToUpper());
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erreur lors du chargement des ressources : " + ex.Message);
            }
        }
        private void françaisToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ChangerLangue(false);
        }

        private void anglaisToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ChangerLangue(true);
        }

        private void ChangerLangue(bool estEnAnglais)
        {
            _estEnAnglais = estEnAnglais;

            // 1. Mettre à jour l'interpréteur
            _interpreteur.ChangerLangue(estEnAnglais);

            // 2. Mettre à jour l'interface
            AppliquerLangue();

            // 3. Mettre à jour les suggestions d'auto-complétion
            MettreAJourSuggestionsLangue();

            // 4. Demander la traduction du code existant
            DemanderTraductionCode();

            // 5. Afficher un message de confirmation
            AfficherMessageConfirmation();
        }

        private void AppliquerLangue()
        {
            try
            {
                // 🔥 CORRECTION : Vérifier que les contrôles existent avant de les modifier
                if (fichierToolStripMenuItem != null)
                {
                    // Menu Fichier
                    fichierToolStripMenuItem.Text = GetTraduction("fichierToolStripMenuItem");
                    nouveauToolStripMenuItem.Text = GetTraduction("nouveauToolStripMenuItem");
                    ouvrirToolStripMenuItem.Text = GetTraduction("ouvrirToolStripMenuItem");
                    enregistrerToolStripMenuItem.Text = GetTraduction("enregistrerToolStripMenuItem");
                    enregistrerSousToolStripMenuItem.Text = GetTraduction("enregistrerSousToolStripMenuItem");
                    exporterLeCodeVersUnFichierTexteToolStripMenuItem.Text = GetTraduction("exporterLeCodeVersUnFichierTexteToolStripMenuItem");
                    exporterEnFichierPDFToolStripMenuItem.Text = GetTraduction("exporterEnFichierPDFToolStripMenuItem");
                    quitterToolStripMenuItem.Text = GetTraduction("quitterToolStripMenuItem");
                }

                if (editionToolStripMenuItem != null)
                {
                    // Menu Edition
                    editionToolStripMenuItem.Text = GetTraduction("editionToolStripMenuItem");
                    copierLigneCtrlCToolStripMenuItem.Text = GetTraduction("copierLigneCtrlCToolStripMenuItem");
                    couperLigneCtrlXToolStripMenuItem.Text = GetTraduction("couperLigneCtrlXToolStripMenuItem");
                    collerLigneCtrlVToolStripMenuItem.Text = GetTraduction("collerLigneCtrlVToolStripMenuItem");
                    selctionnerToolStripMenuItem.Text = GetTraduction("selctionnerToolStripMenuItem");
                }

                if (traductionToolStripMenuItem != null)
                {
                    // Menu Traduction
                    traductionToolStripMenuItem.Text = GetTraduction("traductionToolStripMenuItem");
                    langageCToolStripMenuItem.Text = GetTraduction("langageCToolStripMenuItem");
                    langageCCToolStripMenuItem1.Text = GetTraduction("langageCCToolStripMenuItem1");
                    langagePythonToolStripMenuItem.Text = GetTraduction("langagePythonToolStripMenuItem");
                }
                if (aideBToolStripMenuItem1 != null)
                    aideBToolStripMenuItem1.Text = GetTraduction("aideBToolStripMenuItem1");

                if (aProposAlgoCraftToolStripMenuItem != null)
                    aProposAlgoCraftToolStripMenuItem.Text = GetTraduction("aProposAlgoCraftToolStripMenuItem");

                if (partageToolStripMenuItem != null)
                    partageToolStripMenuItem.Text = GetTraduction("partageToolStripMenuItem");

                if (françaisToolStripMenuItem != null)
                    françaisToolStripMenuItem.Text = GetTraduction("françaisToolStripMenuItem");

                if (anglaisToolStripMenuItem != null)
                    anglaisToolStripMenuItem.Text = GetTraduction("anglaisToolStripMenuItem");

                // ... continuez avec les autres contrôles de la même manière

                // Contrôles de l'interface
                if (lblApropos != null) lblApropos.Text = GetTraduction("lblApropos");
                if (btnProjets != null) btnProjets.Text = GetTraduction("btnProjets");
                if (btnBoucles != null) btnBoucles.Text = GetTraduction("btnBoucles");
                if (gpbBoucles != null) gpbBoucles.Text = GetTraduction("gpbBoucles");
                if (btnEcrire != null) btnEcrire.Text = GetTraduction("btnEcrire");
                if (btnLire != null) btnLire.Text = GetTraduction("btnLire");
                if (btnAffectation != null) btnAffectation.Text = GetTraduction("btnAffectation");
                if (btnSi != null) btnSi.Text = GetTraduction("btnSi");
                if (btnSi_Sinon != null) btnSi_Sinon.Text = GetTraduction("btnSi_Sinon");
                if (btnCommentaire != null) btnCommentaire.Text = GetTraduction("btnCommentaire");

                // Itérations
                if (gpbiteration != null) gpbiteration.Text = GetTraduction("gpbiteration");
                if (btnTanque != null) btnTanque.Text = GetTraduction("btnTanque");
                if (btnRepeter != null) btnRepeter.Text = GetTraduction("btnRepeter");
                if (btnPour != null) btnPour.Text = GetTraduction("btnPour");

                // Procédures/Fonctions
                if (btnProcedFonction != null) btnProcedFonction.Text = GetTraduction("btnProcedFonction");
                if (btnProcedure != null) btnProcedure.Text = GetTraduction("btnProcedure");
                if (btnFonction != null) btnFonction.Text = GetTraduction("btnFonction");

                // Fonctions mathématiques
                if (btnFontionMath != null) btnFontionMath.Text = GetTraduction("btnFontionMath");
                if (btnAbsolu != null) btnAbsolu.Text = GetTraduction("btnAbsolu");
                if (btnCaree != null) btnCaree.Text = GetTraduction("btnCaree");
                if (btnCos != null) btnCos.Text = GetTraduction("btnCos");
                if (btnSin != null) btnSin.Text = GetTraduction("btnSin");
                if (btnTan != null) btnTan.Text = GetTraduction("btnTan");
                if (btnMAx != null) btnMAx.Text = GetTraduction("btnMAx");
                if (btnMin != null) btnMin.Text = GetTraduction("btnMin");
                if (btnPow != null) btnPow.Text = GetTraduction("btnPow");
                if (btnTester != null) btnTester.Text = GetTraduction("btnTester");

                exporterLeCodeVersUnFichierTexteToolStripMenuItem.Text = GetTraduction("exporterLeCodeVersUnFichierTexteToolStripMenuItem");
                exporterEnFichierPDFToolStripMenuItem.Text = GetTraduction("exporterEnFichierPDFToolStripMenuItem");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erreur lors de l'application de la langue: {ex.Message}");
            }
        }

        private string GetTraduction(string cle)
        {
            // 🔥 VERSION AVEC FALLBACK COMPLET POUR TOUS LES BOUTONS
            try
            {
                CultureInfo culture = _estEnAnglais ? CultureInfo.GetCultureInfo("en") : CultureInfo.GetCultureInfo("fr");
                string traduction = _rm.GetString(cle, culture);

                if (!string.IsNullOrEmpty(traduction))
                {
                    return traduction;
                }
            }
            catch
            {
                // Continuer avec le fallback
            }

            // 🔥 FALLBACK POUR TOUS LES BOUTONS PROBLÉMATIQUES
            return GetFallbackPourBoutons(cle);
        }

        private string GetFallbackPourBoutons(string cle)
        {
            var fallbackTexts = new Dictionary<string, string>
    {
        // ========== LABELS ==========
        { "lblApropos", _estEnAnglais ? "About the Algorithm" : "A propos de l'Algorithme" },
        
        // ========== BOUTONS PRINCIPAUX ==========
        { "btnBoucles", _estEnAnglais ? "Loops" : "Boucles" },
        { "btnProcedFonction", _estEnAnglais ? "Proc/Func" : "Proc/Fonc" },
        { "btnFontionMath", _estEnAnglais ? "Functions" : "Fonctions" },
        { "btnProjets", _estEnAnglais ? "Projects" : "Projets" },
        { "btnTester", _estEnAnglais ? "Test" : "Tester" },
        
        // ========== INSTRUCTIONS ==========
        { "btnEcrire", _estEnAnglais ? "Print" : "Ecrire" },
        { "btnLire", _estEnAnglais ? "Read" : "Lire" },
        { "btnAffectation", _estEnAnglais ? "Assignment" : "Affectation" },
        { "btnSi", _estEnAnglais ? "If...EndIf" : "Si...FinSi" },
        { "btnSi_Sinon", _estEnAnglais ? "If...Else...EndIf" : "Si...Sinon...FinSi" },
        { "btnCommentaire", _estEnAnglais ? "Comment" : "Commentaire" },
        
        // ========== ITÉRATIONS ==========
        { "btnTanque", _estEnAnglais ? "While...EndWhile" : "Tant que...Fin Tant que" },
        { "btnRepeter", _estEnAnglais ? "Repeat...Until" : "Répéter...jusqu'à" },
        { "btnPour", _estEnAnglais ? "For...EndFor" : "Pour...FinPour" },
        
        // ========== PROCÉDURES/FONCTIONS ==========
        { "btnProcedure", _estEnAnglais ? "Procedure" : "Procedure" },
        { "btnFonction", _estEnAnglais ? "Function" : "Fonction" },
        
        // ========== FONCTIONS MATHÉMATIQUES ==========
        { "btnCaree", _estEnAnglais ? "Square Root" : "Racine carrée" },
        { "btnAbsolu", _estEnAnglais ? "Abs" : "Absolu" },
        { "btnCos", _estEnAnglais ? "Cos" : "Cos" },
        { "btnSin", _estEnAnglais ? "Sin" : "Sin" },
        { "btnTan", _estEnAnglais ? "Tan" : "Tan" },
        { "btnMAx", _estEnAnglais ? "Maximum" : "Maximum" },
        { "btnMin", _estEnAnglais ? "Minimum" : "Minimum" },
        { "btnPow", _estEnAnglais ? "Power" : "Puissance" },
        
        // ========== MENUS PRINCIPAUX ==========
        { "fichierToolStripMenuItem", _estEnAnglais ? "File" : "Fichier" },
        { "editionToolStripMenuItem", _estEnAnglais ? "Edit" : "Édition" },
        { "traductionToolStripMenuItem", _estEnAnglais ? "Translation" : "Traduction" },
        { "activerLeModeSombreToolStripMenuItem", _estEnAnglais ? "Theme" : "Thème" },
        { "aideToolStripMenuItem", _estEnAnglais ? "Help" : "Aide" },
        { "optionToolStripMenuItem", _estEnAnglais ? "Option" : "Option" },
        { "partageToolStripMenuItem", _estEnAnglais ? "Share" : "Partage" },
        
        // ========== SOUS-MENUS FICHIER ==========
        { "nouveauToolStripMenuItem", _estEnAnglais ? "New" : "Nouveau" },
        { "ouvrirToolStripMenuItem", _estEnAnglais ? "Open" : "Ouvrir" },
        { "enregistrerToolStripMenuItem", _estEnAnglais ? "Save" : "Enregistrer" },
        { "enregistrerSousToolStripMenuItem", _estEnAnglais ? "Save As" : "Enregistrer sous" },
        { "exporterLeCodeVersUnFichierTexteToolStripMenuItem", _estEnAnglais ? "Export code to text file" : "Exporter le code vers un fichier texte" },
        { "exporterEnFichierPDFToolStripMenuItem", _estEnAnglais ? "Export to PDF file" : "Exporter en fichier PDF" },
        { "quitterToolStripMenuItem", _estEnAnglais ? "Exit" : "Quitter" },
        
        // ========== SOUS-MENUS ÉDITION AVEC RACCOURCIS ==========
        { "copierLigneCtrlCToolStripMenuItem", _estEnAnglais ? "Copy line           Ctrl+C" : "Copier ligne           Ctrl+C" },
        { "couperLigneCtrlXToolStripMenuItem", _estEnAnglais ? "Cut line           Ctrl+X" : "Couper ligne           Ctrl+X" },
        { "collerLigneCtrlVToolStripMenuItem", _estEnAnglais ? "Paste line           Ctrl+V" : "Coller ligne           Ctrl+V" },
        { "selctionnerToolStripMenuItem", _estEnAnglais ? "Select all     Ctrl+A" : "Sélectionner tout     Ctrl+A" },
        
        // ========== SOUS-MENUS TRADUCTION ==========
        { "langageCToolStripMenuItem", _estEnAnglais ? "C Language" : "Langage C" },
        { "langageCCToolStripMenuItem1", _estEnAnglais ? "C# Language" : "Langage C#" },
        { "langagePythonToolStripMenuItem", _estEnAnglais ? "Python Language" : "Langage Python" },
        
        // ========== SOUS-MENUS THÈME ==========
        { "BlackToolStripMenuItem", _estEnAnglais ? "Black" : "Black" },
        { "whiteToolStripMenuItem", _estEnAnglais ? "White" : "White" },
        { "blueNightToolStripMenuItem", _estEnAnglais ? "Blue Night" : "Blue Night" },
        
        // ========== SOUS-MENUS AIDE ==========
        { "aideBToolStripMenuItem1", _estEnAnglais ? "Help" : "Aide" },
        { "aProposAlgoCraftToolStripMenuItem", _estEnAnglais ? "About AlgoCraft" : "À propos d'AlgoCraft" },
        { "françaisToolStripMenuItem", _estEnAnglais ? "French" : "Français" },
        { "anglaisToolStripMenuItem", _estEnAnglais ? "English" : "Anglais" },

        // ========== TEXTES DE BOUTONS ==========
        { "AffectationText", _estEnAnglais ? "variable <- value\n" : "variable <- valeur\n" },
        { "CommentaireText", _estEnAnglais ? "// comment\n" : "// commentaire\n" },
        { "SiSinonText", _estEnAnglais ? "If condition Then\n    \nElse\n    \nEndIf\n" : "Si condition Alors\n    \nSinon\n    \nFinSi\n" },
        { "LireText", _estEnAnglais ? "Read(variable)\n" : "Lire(variable)\n" },
        { "EcrireText", _estEnAnglais ? "Print(\"message\")\n" : "Ecrire(\"message\")\n" },
        { "SiText", _estEnAnglais ? "If condition Then\n    \nEndIf\n" : "Si condition Alors\n    \nFinSi\n" },
        { "TantQueText", _estEnAnglais ? "While condition Do\n    \nEndWhile\n" : "Tant que condition Faire\n    \nFinTantQue\n" },
        { "RepeterText", _estEnAnglais ? "Repeat\n    \nUntil condition\n" : "Repeter\n    \nJusqu'a condition\n" },
        { "PourText", _estEnAnglais ? "For i from 1 to N Do\n    \nEndFor\n" : "Pour i allant de 1 à N Faire\n    \nFinPour\n" },
        { "AbsoluText", _estEnAnglais ? "Abs()" : "Absolu()" },
        { "RacineText", _estEnAnglais ? "Sqrt()" : "Racine()" }
    };

            return fallbackTexts.ContainsKey(cle) ? fallbackTexts[cle] : cle;
        }

        private void MettreAJourToolTips()
        {
            // Si vous n'avez pas de ToolTip, supprimez simplement cette méthode
            // ou commentez ces lignes :

            // toolTip1.SetToolTip(btnEcrire, GetTraduction("EcrireText"));
            // toolTip1.SetToolTip(btnLire, GetTraduction("LireText"));
            // toolTip1.SetToolTip(btnAffectation, GetTraduction("AffectationText"));

            // Si vous voulez ajouter un ToolTip, dans le designer :
            // 1. Glissez un "ToolTip" depuis la boîte à outils vers votre formulaire
            // 2. Il s'appellera automatiquement "toolTip1"
        }

        private void MettreAJourSuggestionsLangue()
        {
            // Recharger les suggestions dans la bonne langue
            _suggestionBLL.ChangerLangue(_estEnAnglais);
        }

        // Dans ta classe Interpreteur
        // Dans ta classe Interpreteur (ou dans MainForm si tu préfères la garder ici)
        public bool DetectorLangueCode(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return true; // Code vide, considéré comme valide

            // Mots-clés français
            var motsClesFrancais = new[] { "Algorithme", "Variables", "Debut", "Fin", "Ecrire", "Lire",
                          "Si", "Alors", "Sinon", "FinSi", "Pour", "Faire", "FinPour",
                          "Tant", "FinTantQue", "Repeter", "Jusqua", "Procedure",
                          "Fonction", "Retourne", "Absolu", "Racine", "Cos", "Sin", "Tan" };

            // Mots-clés anglais
            var motsClesAnglais = new[] { "Algorithm", "Variables", "Begin", "End", "Print", "Read",
                         "If", "Then", "Else", "EndIf", "For", "Do", "EndFor",
                         "While", "EndWhile", "Repeat", "Until", "Procedure",
                         "Function", "Return", "Abs", "Sqrt", "Cos", "Sin", "Tan" };

            int scoreFrancais = 0;
            int scoreAnglais = 0;

            foreach (var mot in motsClesFrancais)
            {
                if (code.IndexOf(mot, StringComparison.OrdinalIgnoreCase) >= 0)
                    scoreFrancais++;
            }

            foreach (var mot in motsClesAnglais)
            {
                if (code.IndexOf(mot, StringComparison.OrdinalIgnoreCase) >= 0)
                    scoreAnglais++;
            }

            // Détection basée sur le score
            if (scoreFrancais > scoreAnglais)
                return !_estEnAnglais; // Code français, interpréteur devrait être en français
            else if (scoreAnglais > scoreFrancais)
                return _estEnAnglais; // Code anglais, interpréteur devrait être en anglais
            else
                return true; // Ambigu ou aucun mot-clé détecté
        }
        private void DemanderTraductionCode()
        {
            if (!string.IsNullOrWhiteSpace(rtbCode.Text))
            {
                var result = MessageBox.Show(
                    GetTraduction("Voulez vous traduire le Code ?"),
                    _estEnAnglais ? "Translation" : "Traduction",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question
                );

                if (result == DialogResult.Yes)
                {
                    string codeTraduit = _estEnAnglais ?
                        _interpreteur.TraduireVersAnglais(rtbCode.Text) :
                        _interpreteur.TraduireVersFrancais(rtbCode.Text);

                    rtbCode.Text = codeTraduit;
                }
            }
        }

        private void AfficherMessageConfirmation()
        {
            MessageBox.Show(
                GetTraduction("Langue Changé avec succes"),
                _estEnAnglais ? "Language" : "Langue",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            );
        }

        private void ProposerTraductionAutomatique(string code)
        {
            var result = MessageBox.Show(
       _estEnAnglais
           ? "Do you want to automatically translate the code to English?"
           : "Voulez-vous traduire automatiquement le code en français?",
       _estEnAnglais ? "Automatic Translation" : "Traduction Automatique",
       MessageBoxButtons.YesNo,
       MessageBoxIcon.Question
   );

            if (result == DialogResult.Yes)
            {
                string codeTraduit = _estEnAnglais
                    ? _interpreteur.TraduireVersAnglais(code)
                    : _interpreteur.TraduireVersFrancais(code);

                rtbCode.Text = codeTraduit;

                // Afficher un message de confirmation
                string messageConfirmation = _estEnAnglais
                    ? " Code automatically translated to English. You can now test it."
                    : " Code automatiquement traduit en français. Vous pouvez maintenant le tester.";

                rtbErreur.AppendText(messageConfirmation + Environment.NewLine);
            }
            else
            {
                // Proposer de changer la langue
                ProposerChangementLangue();
            }
        }

        private void ProposerChangementLangue()
        {
            var result = MessageBox.Show(
                _estEnAnglais
                    ? "Do you want to switch to French language?"
                    : "Voulez-vous passer en langue anglaise?",
                _estEnAnglais ? "Change Language" : "Changer de Langue",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );

            if (result == DialogResult.Yes)
            {
                // Changer la langue
                _estEnAnglais = !_estEnAnglais;
                _interpreteur.ChangerLangue(_estEnAnglais);
                AppliquerLangue();

                string messageConfirmation = _estEnAnglais
                    ? "✅ Language switched to English."
                    : "✅ Langue changée en français.";

                rtbErreur.AppendText(messageConfirmation + Environment.NewLine);
            }
        }


        #endregion

        #region Traduction en d'autres langages

        private void langageCToolStripMenuItem_Click(object sender, EventArgs e)
        {
            TraduireEtAfficher("C");
        }
        private void langageCCToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            TraduireEtAfficher("C#");
        }

        private void langagePythonToolStripMenuItem_Click(object sender, EventArgs e)
        {
            TraduireEtAfficher("Python");
        }

        private void langageJavaToolStripMenuItem_Click(object sender, EventArgs e)
        {
            TraduireEtAfficher("Java");
        }

        #endregion

        private void rtbCode_Click(object sender, EventArgs e)
        {
            lstSuggestion.Visible = false;
        }

        private void TestDirectCTraducteur()
        {
            try
            {
                // Algorithme de test SIMPLE
                string algorithmeTest =
                    "Algorithme Test\n" +
                    "Variables\n" +
                    "    i : entier\n" +
                    "Debut\n" +
                    "    Pour i <- 1 à 3 Faire\n" +
                    "        Ecrire(\"Test\")\n" +
                    "    FinPour\n" +
                    "Fin";

                MessageBox.Show("ALGORITHME ENVOYÉ:\n" + algorithmeTest, "TEST DIRECT - Entrée");

                // Utiliser le traducteur C directement
                var traducteurC = new Compilation.CTraducteur();
                string resultat = traducteurC.Traduire(algorithmeTest);

                MessageBox.Show("RÉSULTAT OBTENU:\n" + resultat, "TEST DIRECT - Résultat");

                // Afficher dans une fenêtre
                var formCode = new FormCodeTraduit("C", resultat);
                formCode.Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show("ERREUR TEST DIRECT: " + ex.Message, "ERREUR");
            }
        }

        private void btnTesterDEbug_Click(object sender, EventArgs e)
        {
            TestDirectCTraducteur();
        }

        // Afficher l'algorigramme (flowchart) du code présent dans l'éditeur
        private void btnAlgorigramme_Click(object sender, EventArgs e)
        {
            try
            {
                string code = rtbCode.Text;
                if (string.IsNullOrWhiteSpace(code))
                {
                    MessageBox.Show("Aucun algorithme à afficher !", "Algorigramme", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var frm = new FormAlgorigramme(code, 0.7f);
                // Si le form principal est un conteneur MDI, ouvrir comme MDI child
                if (this.IsMdiContainer)
                {
                    frm.MdiParent = this;
                    frm.WindowState = FormWindowState.Maximized;
                    frm.Show();
                }
                else
                {
                    frm.Show(this);
                }

                // Assurer que la fenêtre soit affichée et au premier plan
                try
                {
                    frm.Visible = true;
                    frm.BringToFront();
                    frm.Activate();

                    // Si la fenêtre n'est toujours pas visible (cas étrange), afficher en modal comme secours
                    if (!frm.Visible)
                    {
                        frm.ShowDialog(this);
                    }
                }
                catch
                {
                    try { if (!frm.Visible) frm.ShowDialog(this); } catch { }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erreur lors de l'affichage de l'algorigramme : " + ex.Message, "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void rtbCode_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control)
            {
                switch (e.KeyCode)
                {
                    case Keys.Z:
                        Undo();
                        e.Handled = true;
                        e.SuppressKeyPress = true;
                        break;
                    case Keys.Y:
                        Redo();
                        e.Handled = true;
                        e.SuppressKeyPress = true;
                        break;
                }
            }
        }

        private void langageCToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            TraduireEtAfficher("C++");
        }

        // Simple C-style reindenter: adjusts indentation based on braces
        private void langageJavaScriptToolStripMenuItem_Click(object sender, EventArgs e)
        {
            TraduireEtAfficher("JavaScript"); // Commented out for future use
        }

        private void algorigrammeToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // Ouvrir la fenêtre d'algorigramme depuis le menu Option -> Algorigramme
            try
            {
                string code = rtbCode.Text;
                if (string.IsNullOrWhiteSpace(code))
                {
                    MessageBox.Show("Aucun algorithme à afficher !", "Algorigramme", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var frm = new FormAlgorigramme(code, 0.7f);
                // Ouvrir en modal pour garantir l'affichage
                frm.StartPosition = FormStartPosition.CenterParent;
                frm.ShowDialog(this);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erreur lors de l'affichage de l'algorigramme : " + ex.Message, "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

		private void aideToolStripMenuItem_Click(object sender, EventArgs e)
		{

		}
	}
}
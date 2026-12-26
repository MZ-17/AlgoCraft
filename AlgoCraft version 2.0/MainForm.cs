using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Resources;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using BLL;
using Microsoft.Win32;
using Models;
using Services;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Fenêtre principale d'AlgoCraft (version 3).
    /// Disposition : menu et barre d'outils en haut ; à gauche le projet et la palette d'insertion ;
    /// au centre l'éditeur (onglets de fichiers, recherche) et le panneau de traduction ;
    /// en bas la console d'exécution et la liste des problèmes ; barre d'état.
    ///
    /// La classe est découpée en fichiers partiels :
    /// - MainForm.cs : démarrage, fichiers du projet, édition, thèmes, panneaux ;
    /// - MainForm.Execution.cs : exécution en arrière-plan, analyse pendant la frappe, traductions, outils ;
    /// - MainForm.Langue.cs : interface en français / anglais et traduction des mots-clés du code.
    /// Les traitements sans interface (exports, exemples, préférences, journal) sont dans le dossier Metier.
    /// </summary>
    public partial class MainForm : Form, IAutoCompletionProvider
    {
        private readonly Preferences _prefs;
        private readonly string _fileToOpen;

        // ── Fichiers du projet (nom affiché → contenu en mémoire) ────────
        private readonly Dictionary<string, string> _fichiersProjet = new Dictionary<string, string>();
        private readonly Dictionary<string, string> _cheminsFichiers = new Dictionary<string, string>();
        private readonly HashSet<string> _fichiersModifies = new HashSet<string>();
        private readonly Dictionary<BarreOnglets.Onglet, string> _ongletsVersFichiers = new Dictionary<BarreOnglets.Onglet, string>();
        private string _fichierActif = "";
        private string currentFilePath = "";
        private bool _chargementTexte;

        /// <summary>Dossier du projet courant (fixé à l'ouverture d'un fichier ou par la fenêtre Nouveau projet).</summary>
        public string CurrentProjectPath { get; set; }

        // ── Services ─────────────────────────────────────────────────────
        private SuggestionBLL _suggestionBLL;
        private List<Suggestion> _suggestions = new List<Suggestion>();
        private ResourceManager _rm;

        // ── Déclarations du dernier programme exécuté (IAutoCompletionProvider) ─
        private readonly List<string> _variablesDeclarees = new List<string>();
        private readonly List<string> _structuresDeclarees = new List<string>();
        private readonly Dictionary<string, List<string>> _champsStructures = new Dictionary<string, List<string>>();

        // ── Panneaux ─────────────────────────────────────────────────────
        private BarreOnglets.Onglet _ongletConsole, _ongletProblemes;
        private BoutonModerne _btnEffacerConsole;
        private Panel _separateurActionsBas;
        private const string NomSansTitre = "Sans titre.agc";
        private int _numeroSansTitre = 1;

        public MainForm(string fileToOpen = null)
        {
            _fileToOpen = fileToOpen;
            _prefs = Preferences.Charger();
            // La langue est connue avant la création des contrôles : leurs textes et info-bulles naissent dans la bonne langue
            Libelles.Anglais = _prefs.Anglais;
            AlgoCraft.Core.Diagnostics.Diagnostic.Anglais = _prefs.Anglais;   // messages d'erreur du langage dans la même langue
            InitializeComponent();
            InitializeApplication();
        }

        #region Démarrage

        private void InitializeApplication()
        {
            IconManager.SetFormIcon(this);
            IconManager.FixTaskbarIcon();

            _rm = new ResourceManager("AlgoCraft_version_2._0.Properties.Resources", typeof(MainForm).Assembly);
            _estEnAnglais = _prefs.Anglais;
            Libelles.Anglais = _estEnAnglais;

            InitialiserInterpreteur();
            ChargerSuggestionsEnArrierePlan();

            // Éditeur
            editeur.TaillePolice = _prefs.TaillePolice;
            editeur.Anglais = _estEnAnglais;
            editeur.AnnotationsErreurs = true;
            editeur.FournisseurSuggestions = FournirSuggestions;
            editeur.TextChanged += SurTexteModifie;
            editeur.UpdateUI += (s, e) => MettreAJourPosition();
            editeur.SavePointLeft += (s, e) => MarquerModifie(true);
            editeur.SavePointReached += (s, e) => MarquerModifie(false);
            editeur.ZoomChanged += (s, e) => MettreAJourZoom();
            editeur.ContextMenuStrip = CreerMenuContextuel();
            barreRecherche.Editeur = editeur;

            // Panneau du bas : Console | Problèmes
            _ongletConsole = ongletsBas.Ajouter("Console", Icones.Console, consoleExecution);
            _ongletProblemes = ongletsBas.Ajouter("Problèmes", Icones.Avertissement, panneauProblemes);
            // « Effacer » : bouton libellé, bien séparé du bouton qui replie le panneau (chevron)
            _btnEffacerConsole = new BoutonModerne { Glyphe = Icones.Effacer, Text = L("bouton.effacer"), FondVisible = true, Height = 24, Rayon = 5, Padding = new Padding(8, 2, 10, 2), Margin = new Padding(0, 0, 18, 0) };
            _btnEffacerConsole.Width = _btnEffacerConsole.GetPreferredSize(Size.Empty).Width;
            _btnEffacerConsole.Click += effacerConsoleToolStripMenuItem_Click;

            var separateurActions = new Panel { Width = 1, Height = 20, Margin = new Padding(0, 2, 10, 0), Tag = "theme:ignorer" };
            _separateurActionsBas = separateurActions;
            var btnMasquerBas = new BoutonIcone { Glyphe = Icones.Bas };
            _btnMasquerBas = btnMasquerBas;
            btnMasquerBas.Click += panneauBasToolStripMenuItem_Click;
            ongletsBas.ZoneActions.Controls.Add(_btnEffacerConsole);
            ongletsBas.ZoneActions.Controls.Add(separateurActions);
            ongletsBas.ZoneActions.Controls.Add(btnMasquerBas);
            ongletsBas.OngletChange += (s, e) => _btnEffacerConsole.Visible = ongletsBas.Actif == _ongletConsole;

            pnlPalette.Resize += (s, e) => DisposerPalette();
            ongletsFichiers.Fermables = true;
            ongletsFichiers.FermetureDemandee += (s, o) => { if (_ongletsVersFichiers.TryGetValue(o, out var nom)) FermerFichier(nom, true); };

            panneauProblemes.ProblemeActive += (s, p) => { if (p.Ligne > 0) editeur.AllerA(p.Ligne, p.Colonne); };
            panneauProblemes.NombreChange += (s, e) => MettreAJourCompteurs();
            consoleExecution.SaisieDemandee += (s, e) => { ongletsBas.Selectionner(_ongletConsole); AfficherEtat(L("etat.saisie"), true); AfficherPanneauBas(true); };
            consoleExecution.SaisieTerminee += (s, e) => { if (_executionEnCours) AfficherEtat(L("etat.execution"), true); };

            // Projet (explorateur)
            _btnNouveauExplorateur = enTeteExplorateur.AjouterAction(Icones.Insertion, "", nouveauFichierToolStripMenuItem_Click, bulles);
            _btnOuvrirExplorateur = enTeteExplorateur.AjouterAction(Icones.Ouvrir, "", ouvrirToolStripMenuItem_Click, bulles);
            AppliquerInfoBullesPanneaux();

            // Traduction
            foreach (var l in PanneauTraduction.Langages) cmbLangage.Items.Add(l);
            panneauTraduction.Langage = _prefs.LangageTraduction;
            cmbLangage.SelectedItem = panneauTraduction.Langage;
            panneauTraduction.LangageChange += (s, e) =>
            {
                if (!Equals(cmbLangage.SelectedItem, panneauTraduction.Langage)) cmbLangage.SelectedItem = panneauTraduction.Langage;
                _prefs.LangageTraduction = panneauTraduction.Langage;
                CocherLangageTraduction();
            };
            panneauTraduction.OuvrirDansFenetre += (langage, code) => OuvrirTraductionDansFenetre(langage, code);
            panneauTraduction.FermetureDemandee += panneauTraductionToolStripMenuItem_Click;

            // Menus construits à partir des données
            ConstruireMenuExemples();
            MettreAJourMenuRecents();
            annotationsToolStripMenuItem.Checked = true;
            analyseDirectToolStripMenuItem.Checked = _prefs.AnalyseEnDirect;
            CocherLangageTraduction();

            _minuterieAnalyse.Tick += (s, e) => { _minuterieAnalyse.Stop(); AnalyserEnDirect(); };
            _minuterieMessage.Tick += (s, e) => { _minuterieMessage.Stop(); lblMessage.Text = ""; };
            AjouterMenuOnglets();

            // Thème (applique les couleurs à toute la fenêtre et aux icônes)
            ThemeManager.ThemeChanged += SurThemeChange;
            ThemeManager.AppliquerTheme(ThemeManager.ParNom(_prefs.Theme));

            AppliquerLangue();

            try
            {
                // Version 5 : réécrite aussi si elle désigne un autre exécutable (l'ancienne pointait vers le .dll)
                FileAssociationHelper.MettreAJourSiNecessaire();
            }
            catch (Exception ex) { Journal.Avertir("Association des fichiers .agc", ex); }
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            // Taille de la fenêtre de la dernière session (jamais plus grande que l'écran)
            PreparerAdaptatif();
            var ecran = Screen.FromControl(this).WorkingArea;
            Size = new Size(Math.Min(_prefs.LargeurFenetre, ecran.Width), Math.Min(_prefs.HauteurFenetre, ecran.Height));
            CenterToScreen();
            if (_prefs.FenetreAgrandie) WindowState = FormWindowState.Maximized;

            if (!string.IsNullOrEmpty(_fileToOpen) && File.Exists(_fileToOpen))
                OpenProject(_fileToOpen);
            else if (!RestaurerSession())
            {
                _demarrageVide = true;
                // Algorithme d'accueil (fonctions et procédures), comme dans la version 2
                AjouterFichierProjet(NomSansTitre, ExemplesIntegres.Demarrage);
                MarquerModifie(false);
                // Curseur placé juste après « Debut », comme dans la version 2
                int debutIndex = editeur.Text.IndexOf("\nDebut", StringComparison.Ordinal);
                if (debutIndex >= 0)
                {
                    int ligne = editeur.LineFromPosition(debutIndex + 1) + 1;
                    if (ligne < editeur.Lines.Count) editeur.GotoPosition(editeur.Lines[ligne].IndentPosition);
                }
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            TerminerDemarrage();   // sans effet si la fenêtre a été construite derrière l'écran de démarrage
        }

        /// <summary>
        /// Fin de la construction de l'interface, une fois les tailles réelles connues. Appelé par
        /// <see cref="AfficherMasquee"/> avant que la fenêtre soit montrée (voir MainForm.Demarrage.cs).
        /// </summary>
        private void TerminerDemarrage()
        {
            if (_demarrageTermine) return;
            _demarrageTermine = true;
            // Proportions des panneaux (les tailles réelles ne sont connues qu'après affichage)
            try
            {
                splitPrincipal.SplitterDistance = LogicalToDeviceUnits(270);
                splitVertical.SplitterDistance = Math.Max(200, splitVertical.Height - LogicalToDeviceUnits(240));
                splitEditeur.SplitterDistance = Math.Max(300, (int)(splitEditeur.Width * 0.58));
            }
            catch (Exception ex) { Journal.Avertir("Disposition des panneaux", ex); }
            if (!_prefs.PanneauLateralVisible) splitPrincipal.Panel1Collapsed = true;
            if (!_prefs.PanneauTraductionVisible) splitEditeur.Panel2Collapsed = true;
            AdapterDisposition();   // petit écran : replie les panneaux qui ne tiennent pas
            MettreAJourCochesPanneaux();
            editeur.Focus();
            InitialiserAmeliorations();
            ThemeManager.AccorderBarresDefilement(this, ThemeManager.Courant);   // y compris les contrôles ajoutés ci-dessus
            AnalyserEnDirect();
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!ConfirmerFermeture()) { e.Cancel = true; return; }
            _minuterieRecuperation.Stop();
            EffacerRecuperation();
            if (EnPresentation) BasculerPresentation();
            ArreterExecution();
            _prefs.FenetreAgrandie = WindowState == FormWindowState.Maximized;
            if (WindowState == FormWindowState.Normal)
            {
                _prefs.LargeurFenetre = Width;
                _prefs.HauteurFenetre = Height;
            }
            _prefs.PanneauLateralVisible = LateralVoulu;
            _prefs.PanneauTraductionVisible = TraductionVoulue;
            _prefs.TaillePolice = editeur.TaillePolice;
            _prefs.Anglais = _estEnAnglais;
            _prefs.Theme = ThemeManager.Courant.Nom;
            EnregistrerSession();
            _prefs.Enregistrer();
            ThemeManager.ThemeChanged -= SurThemeChange;
            LancerInstallateurEnAttente();
        }

        /// <summary>Propose d'enregistrer les fichiers modifiés ; faux si l'utilisateur annule.</summary>
        private bool ConfirmerFermeture()
        {
            SauverTexteActif();
            foreach (var nom in _fichiersModifies.ToList())
            {
                if (!_fichiersProjet.TryGetValue(nom, out var contenu)) continue;
                if (nom.StartsWith("Sans titre", StringComparison.OrdinalIgnoreCase) && ExemplesIntegres.EstDemarrage(contenu)) continue;
                var r = MessageBox.Show(this, string.Format(L("msg.enregistrerModifs"), nom), "AlgoCraft",
                    MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (r == DialogResult.Cancel) return false;
                if (r == DialogResult.Yes)
                {
                    ChargerFichier(nom);
                    if (!EnregistrerFichierActif(false)) return false;
                }
            }
            return true;
        }

        private bool IsFileAssociationRegistered()
        {
            try
            {
                return FileAssociationHelper.EstAJour();
            }
            catch (Exception ex)
            {
                Journal.Avertir("Lecture du registre", ex);
                return false;
            }
        }

        /// <summary>Ouvre le fichier .agc passé en argument (double-clic dans l'Explorateur Windows).</summary>
        private void OpenProject(string filePath) => OuvrirFichier(filePath);

        private void ChargerSuggestionsEnArrierePlan()
        {
            // La base LocalDB peut mettre plusieurs secondes à démarrer : on ne bloque pas l'ouverture de la fenêtre
            bool anglais = _estEnAnglais;
            Task.Run(() =>
            {
                try
                {
                    var bll = new SuggestionBLL();
                    bll.ChangerLangue(anglais);
                    var liste = bll.GetSuggestionsFiltrees("") ?? new List<Suggestion>();
                    return (bll, liste);
                }
                catch (Exception ex)
                {
                    Journal.Avertir("Base de suggestions indisponible (autocomplétion réduite aux mots-clés)", ex);
                    return ((SuggestionBLL)null, new List<Suggestion>());
                }
            }).ContinueWith(t =>
            {
                if (IsDisposed) return;
                _suggestionBLL = t.Result.Item1;
                _suggestions = t.Result.Item2;
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        /// <summary>Suggestions de la base (mot → modèle de code) pour l'autocomplétion de l'éditeur.</summary>
        private IEnumerable<KeyValuePair<string, string>> FournirSuggestions(string prefixe)
        {
            foreach (var s in _suggestions)
            {
                if (string.IsNullOrEmpty(s?.Mot) || !s.Mot.StartsWith(prefixe, StringComparison.OrdinalIgnoreCase)) continue;
                yield return new KeyValuePair<string, string>(s.Mot, ConvertirSquelette(s));
            }
        }

        /// <summary>Squelette de la base (« Si {0} Alors\n    \nFinSi ») → modèle de l'éditeur (« | » = curseur).</summary>
        private static string ConvertirSquelette(Suggestion s)
        {
            string modele = s.SqueletteCode;
            if (string.IsNullOrWhiteSpace(modele) || modele == s.Mot) return null;
            modele = modele.Replace("\\n", "\n");
            var noms = (s.Parametres ?? "").Split(',').Select(x => x.Trim()).ToArray();
            for (int i = 9; i >= 0; i--)
            {
                string marque = "{" + i + "}";
                if (!modele.Contains(marque)) continue;
                modele = modele.Replace(marque, i == 0 ? "|" : (i < noms.Length && noms[i].Length > 0 ? noms[i] : "x"));
            }
            return modele;
        }

        #endregion

        #region Thème

        private void SurThemeChange()
        {
            var t = ThemeManager.Courant;
            SuspendLayout();
            ThemeManager.Appliquer(this, t);
            ThemeManager.AccorderBarresDefilement(this, t);

            // Séparateurs des panneaux : fines lignes de la couleur des bordures
            foreach (var s in new[] { splitPrincipal, splitVertical, splitEditeur })
            {
                s.BackColor = t.Bordure;
                s.Panel1.BackColor = t.Fond;
                s.Panel2.BackColor = t.Fond;
            }
            pnlLateral.CouleurBordure = t.Bordure;
            pnlLateral.BackColor = t.FondPanneau;
            separateurLateral.BackColor = t.Bordure;
            lstFichiers.BackColor = t.FondPanneau;
            pnlEditeur.BackColor = t.EditeurFond;
            if (_separateurActionsBas != null) _separateurActionsBas.BackColor = t.Bordure;
            AppliquerThemeAmeliorations(t);
            ColorerPalette(t);
            barreEtat.BackColor = _executionEnCours ? t.BarreEtatExecution : t.FondBarre;
            AppliquerIcones(t);
            whiteToolStripMenuItem.Checked = t == Theme.Clair;
            BlackToolStripMenuItem.Checked = t == Theme.Sombre;
            blueNightToolStripMenuItem.Checked = t == Theme.NuitBleue;
            MettreAJourCompteurs();
            ResumeLayout(true);
            _prefs.Theme = t.Nom;
        }

        /// <summary>Pastille de couleur par catégorie sur les boutons de la palette (mêmes couleurs que la coloration du code).</summary>
        private void ColorerPalette(Theme t)
        {
            foreach (var (flow, couleur) in new[] { (flowInstructions, t.SyntaxeFonction), (flowBoucles, t.SyntaxeControle),
                                                    (flowRoutines, t.SyntaxeStructure), (flowMaths, t.SyntaxeNombre) })
                foreach (Control c in flow.Controls)
                    if (c is BoutonModerne b) { b.Pastille = couleur; b.AlignerAGauche = true; }
        }

        /// <summary>Boutons de la palette sur deux colonnes de même largeur.</summary>
        private void DisposerPalette()
        {
            // Largeur de la barre de défilement toujours réservée : deux colonnes, qu'elle soit visible ou non
            int disponible = pnlPalette.Width - SystemInformation.VerticalScrollBarWidth - 2;
            foreach (var flow in new[] { flowInstructions, flowBoucles, flowRoutines, flowMaths })
            {
                int largeur = Math.Max(80, (disponible - flow.Padding.Horizontal - 2 * 6 - 2) / 2);
                flow.SuspendLayout();
                foreach (Control c in flow.Controls) { c.Width = largeur; c.Height = LogicalToDeviceUnits(30); }
                flow.ResumeLayout();
            }
        }

        private void AppliquerIcones(Theme t)
        {
            Color c = t.Texte;
            // Taille logique (à 100 %) convertie selon l'écran : 18 px pour la barre d'outils, 16 px pour les menus
            Bitmap Barre(string glyphe, Color couleur) => Icones.ImageEchelle(glyphe, couleur, 18, DeviceDpi);
            Bitmap Menu(string glyphe, Color couleur) => Icones.ImageEchelle(glyphe, couleur, 16, DeviceDpi);
            btnNouveau.Image = Barre(Icones.Nouveau, c);
            btnOuvrirFichier.Image = Barre(Icones.Ouvrir, c);
            btnEnregistrer.Image = Barre(Icones.Enregistrer, c);
            btnUndo.Image = Barre(Icones.Annuler, c);
            btnRedo.Image = Barre(Icones.Retablir, c);
            btnTester.Image = Barre(Icones.Executer, t.TexteSurAccent);
            btnArreter.Image = Barre(Icones.Arreter, _executionEnCours ? t.Erreur : t.TexteSecondaire);
            btnPasAPas.Image = Barre(Icones.PasAPas, c);
            btnVerifier.Image = Barre(Icones.Info, c);
            btnTraduction.Image = Barre(Icones.Code, c);
            btnAlgorigramme.Image = Barre(Icones.Algorigramme, c);
            btnTableaux.Image = Barre(Icones.Tableaux, c);
            btnTheme.Image = Barre(Icones.Theme, c);
            btnLangue.Image = Barre(Icones.Langue, c);

            nouveauFichierToolStripMenuItem.Image = Menu(Icones.Fichier, c);
            ouvrirToolStripMenuItem.Image = Menu(Icones.Ouvrir, c);
            enregistrerToolStripMenuItem.Image = Menu(Icones.Enregistrer, c);
            ouvrirUnExempleToolStripMenuItem.Image = Menu(Icones.Exemple, c);
            executerToolStripMenuItem.Image = Menu(Icones.Executer, t.Succes);
            arreterToolStripMenuItem.Image = Menu(Icones.Arreter, t.Erreur);
            pasAPasToolStripMenuItem.Image = Menu(Icones.PasAPas, c);
            rechercherToolStripMenuItem.Image = Menu(Icones.Rechercher, c);
            copierToolStripMenuItem.Image = Menu(Icones.Copier, c);
            algorigrammeToolStripMenuItem.Image = Menu(Icones.Algorigramme, c);
            visualisationDesTableauxToolStripMenuItem.Image = Menu(Icones.Tableaux, c);
            partageToolStripMenuItem.Image = Menu(Icones.Partager, c);
            aideBToolStripMenuItem1.Image = Menu(Icones.Aide, c);
            lblEtat.Image = PastilleEtat(_executionEnCours ? Color.White : t.Succes);
        }

        /// <summary>Changement d'écran ou de mise à l'échelle : les icônes sont redessinées à la bonne taille.</summary>
        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            base.OnDpiChanged(e);
            if (ThemeManager.Courant != null) { AppliquerIcones(ThemeManager.Courant); AppliquerIconesVersion4(ThemeManager.Courant); }
        }

        private static Bitmap PastilleEtat(Color c)
        {
            var bmp = new Bitmap(10, 10);
            using var g = Graphics.FromImage(bmp);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var b = new SolidBrush(c);
            g.FillEllipse(b, 1, 1, 8, 8);
            return bmp;
        }

        private void whiteToolStripMenuItem_Click(object sender, EventArgs e) => ThemeManager.AppliquerThemeWhite();
        private void BlackToolStripMenuItem_Click(object sender, EventArgs e) => ThemeManager.AppliquerThemeDark();
        private void blueNightToolStripMenuItem_Click(object sender, EventArgs e) => ThemeManager.AppliquerThemeBlueNight();

        /// <summary>Bouton de la barre d'outils : passe au thème suivant (Clair → Sombre → Nuit bleue).</summary>
        private void btnTheme_Click(object sender, EventArgs e)
        {
            // Version 5.1 : l'utilisateur choisit son thème dans une fenêtre (aperçu de chaque thème)
            ChoisirTheme();
        }

        #endregion

        #region Fichiers du projet

        /// <summary>Ajoute un fichier au projet et l'affiche (utilisé aussi par FormNouveauProjet).</summary>
        public void AjouterFichierProjet(string nomFichier, string contenu)
        {
            if (!_fichiersProjet.ContainsKey(nomFichier))
            {
                SauverTexteActif();
                _fichiersProjet[nomFichier] = contenu ?? "";
                var onglet = ongletsFichiers.Ajouter(nomFichier, Icones.Fichier, null);
                _ongletsVersFichiers[onglet] = nomFichier;
                MettreAJourAffichageFichiers();
                ChargerFichier(nomFichier);
            }
            else
            {
                var result = MessageBox.Show(this, string.Format(L("msg.fichierExiste"), nomFichier), L("titre.fichierExiste"),
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (result == DialogResult.Yes)
                {
                    _fichiersProjet[nomFichier] = contenu ?? "";
                    if (_fichierActif == nomFichier) _fichierActif = "";   // forcer le rechargement
                    ChargerFichier(nomFichier);
                }
            }
        }

        /// <summary>Affiche un fichier du projet dans l'éditeur (le texte du fichier actif est conservé en mémoire).</summary>
        public void ChargerFichier(string nomFichier)
        {
            if (!_fichiersProjet.ContainsKey(nomFichier)) return;
            if (nomFichier == _fichierActif) { AfficherAccueil(false); return; }
            MemoriserPointsArret();
            SauverTexteActif();

            bool modifie = _fichiersModifies.Contains(nomFichier);
            _chargementTexte = true;
            try
            {
                editeur.Text = _fichiersProjet[nomFichier];
                editeur.EmptyUndoBuffer();
                editeur.SetSavePoint();
                editeur.EffacerDiagnostics();
            }
            finally { _chargementTexte = false; }
            _fichierActif = nomFichier;
            RestaurerPointsArret();
            currentFilePath = _cheminsFichiers.TryGetValue(nomFichier, out var chemin) ? chemin : "";
            if (modifie) _fichiersModifies.Add(nomFichier); else _fichiersModifies.Remove(nomFichier);

            var onglet = _ongletsVersFichiers.FirstOrDefault(kv => kv.Value == nomFichier).Key;
            if (onglet != null) ongletsFichiers.Selectionner(onglet);
            MettreAJourAffichageFichiers();
            MettreAJourTitre();
            panneauProblemes.Vider();
            DemanderAnalyse(0);
            AfficherAccueil(false);
        }

        private void SauverTexteActif()
        {
            if (!string.IsNullOrEmpty(_fichierActif) && _fichiersProjet.ContainsKey(_fichierActif))
                _fichiersProjet[_fichierActif] = editeur.Text;
        }

        private void MettreAJourAffichageFichiers()
        {
            lstFichiers.BeginUpdate();
            lstFichiers.Items.Clear();
            foreach (var nom in _fichiersProjet.Keys) lstFichiers.Items.Add(nom);
            lstFichiers.SelectedItem = _fichierActif;
            lstFichiers.EndUpdate();
            lstFichiers.Height = Math.Min(LogicalToDeviceUnits(180), Math.Max(1, lstFichiers.Items.Count) * lstFichiers.ItemHeight + 6);
            RepartirSections();   // version 5.1 : hauteur selon la place disponible (sans effet avant l'initialisation)

            foreach (var kv in _ongletsVersFichiers)
            {
                ongletsFichiers.DefinirTexte(kv.Key, kv.Value);
                kv.Key.ImageIcone = IconesFichiers.Pour(kv.Value, 16);   // icône .agc / .agcexo, comme dans l'Explorateur
                ongletsFichiers.DefinirModifie(kv.Key, _fichiersModifies.Contains(kv.Value));
                kv.Key.InfoBulle = _cheminsFichiers.TryGetValue(kv.Value, out var chemin) ? chemin : L("info.nonEnregistre");
            }
            // Version 5.1 : « Éditeurs ouverts » ; le nom du dossier ou du projet est sur la section Dossier
            enTeteExplorateur.Titre = L("panneau.projet");
            ActualiserRacineDossier();
            MajFilAriane(true);
        }

        private void lstFichiers_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (lstFichiers.SelectedItem is string nom && nom != _fichierActif) ChargerFichier(nom);
        }

        private void ongletsFichiers_OngletChange(object sender, EventArgs e)
        {
            var o = ongletsFichiers.Actif;
            if (o != null && _ongletsVersFichiers.TryGetValue(o, out var nom) && nom != _fichierActif) ChargerFichier(nom);
        }

        private void lstFichiers_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            var t = ThemeManager.Courant;
            string nom = (string)lstFichiers.Items[e.Index];
            bool actif = nom == _fichierActif;
            var r = new Rectangle(e.Bounds.X + 6, e.Bounds.Y + 2, e.Bounds.Width - 12, e.Bounds.Height - 4);
            using (var fond = new SolidBrush(t.FondPanneau)) e.Graphics.FillRectangle(fond, e.Bounds);
            if (actif) RenduModerne.RemplirArrondi(e.Graphics, r, t.FondSelection, 5);
            int ti = Math.Min(LogicalToDeviceUnits(16), r.Height - 4);
            var icone = IconesFichiers.Pour(nom, ti);
            if (icone != null) e.Graphics.DrawImage(icone, new Rectangle(r.X + 6, r.Y + (r.Height - ti) / 2, ti, ti));
            else e.Graphics.DrawImage(Icones.Image(Icones.Fichier, actif ? t.Accent : t.TexteSecondaire, 16), r.X + 6, r.Y + (r.Height - 16) / 2);
            string texte = nom + (_fichiersModifies.Contains(nom) ? "  ●" : "");
            TextRenderer.DrawText(e.Graphics, texte, Font, new Rectangle(r.X + 28, r.Y, r.Width - 30, r.Height),
                actif ? t.Texte : t.TexteSecondaire, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        private void MarquerModifie(bool modifie)
        {
            if (_chargementTexte || string.IsNullOrEmpty(_fichierActif)) return;
            bool avant = _fichiersModifies.Contains(_fichierActif);
            if (modifie) _fichiersModifies.Add(_fichierActif); else _fichiersModifies.Remove(_fichierActif);
            if (avant != modifie) { MettreAJourAffichageFichiers(); lstFichiers.Invalidate(); MettreAJourTitre(); }
        }

        private void MettreAJourTitre()
        {
            string marque = _fichiersModifies.Contains(_fichierActif) ? "● " : "";
            Text = string.IsNullOrEmpty(_fichierActif) ? "AlgoCraft" : $"{marque}{_fichierActif} — AlgoCraft";
        }

        // ── Ouvrir / enregistrer ─────────────────────────────────────────

        private static string FiltreAgc => Libelles.Tr("Fichiers AlgoCraft (*.agc;*.agcproj;*.agcexo)|*.agc;*.agcproj;*.agcexo|Fichiers texte (*.txt;*.algo)|*.txt;*.algo|Tous les fichiers (*.*)|*.*",
                                                       "AlgoCraft files (*.agc;*.agcproj;*.agcexo)|*.agc;*.agcproj;*.agcexo|Text files (*.txt;*.algo)|*.txt;*.algo|All files (*.*)|*.*");

        private Control _btnMasquerBas, _btnNouveauExplorateur, _btnOuvrirExplorateur;

        /// <summary>Info-bulles des boutons des panneaux, dans la langue de l'interface (appelé aussi au changement de langue).</summary>
        private void AppliquerInfoBullesPanneaux()
        {
            if (_btnEffacerConsole != null) bulles.SetToolTip(_btnEffacerConsole, Libelles.Tr("Effacer le contenu de la console", "Clear the console"));
            if (_btnMasquerBas != null) bulles.SetToolTip(_btnMasquerBas, Libelles.Tr("Replier le panneau (Ctrl+J)", "Collapse the panel (Ctrl+J)"));
            if (_btnNouveauExplorateur != null) bulles.SetToolTip(_btnNouveauExplorateur, Libelles.Tr("Nouveau fichier (Ctrl+N)", "New file (Ctrl+N)"));
            if (_btnOuvrirExplorateur != null) bulles.SetToolTip(_btnOuvrirExplorateur, Libelles.Tr("Ouvrir (Ctrl+O)", "Open (Ctrl+O)"));
        }

        private void ouvrirToolStripMenuItem_Click(object sender, EventArgs e) => DemanderOuverture();
        private void btnOuvrirFichier_Click(object sender, EventArgs e) => DemanderOuverture();

        private void DemanderOuverture()
        {
            using var ofd = new OpenFileDialog { Filter = FiltreAgc, Multiselect = true, Title = L("titre.ouvrir") };
            if (!string.IsNullOrEmpty(CurrentProjectPath) && Directory.Exists(CurrentProjectPath)) ofd.InitialDirectory = CurrentProjectPath;
            if (ofd.ShowDialog(this) != DialogResult.OK) return;
            foreach (var f in ofd.FileNames) OuvrirFichier(f);
        }

        /// <summary>Ouvre un fichier .agc dans le projet (ou l'active s'il est déjà ouvert).</summary>
        public void OuvrirFichier(string chemin)
        {
            // Fichier de projet : tous ses algorithmes sont ouverts
            if (string.Equals(Path.GetExtension(chemin), Projet.Extension, StringComparison.OrdinalIgnoreCase)) { OuvrirProjet(chemin); return; }
            // Version 5 : exercice corrigé automatiquement → fenêtre Exercices
            if (string.Equals(Path.GetExtension(chemin), ".agcexo", StringComparison.OrdinalIgnoreCase)) { OuvrirExercice(chemin); return; }
            try
            {
                string nomFichier = Path.GetFileName(chemin);
                var deja = _cheminsFichiers.FirstOrDefault(kv => string.Equals(kv.Value, chemin, StringComparison.OrdinalIgnoreCase)).Key;
                if (deja != null) { ChargerFichier(deja); return; }

                string code = File.ReadAllText(chemin);
                // Le document d'accueil non modifié est remplacé par le fichier ouvert
                RemplacerAccueilSiInutile();
                if (_fichiersProjet.ContainsKey(nomFichier)) nomFichier = NomUnique(nomFichier);
                _cheminsFichiers[nomFichier] = chemin;
                CurrentProjectPath = Path.GetDirectoryName(chemin);
                AjouterFichierProjet(nomFichier, code);
                MarquerModifie(false);
                _prefs.AjouterRecent(chemin);
                MettreAJourMenuRecents();
                Notifier(string.Format(L("msg.ouvert"), nomFichier));
            }
            catch (Exception ex)
            {
                Journal.Signaler(this, string.Format(L("action.ouvrir"), Path.GetFileName(chemin)), ex);
            }
        }

        /// <summary>Compatibilité : remplace le texte de l'éditeur par le contenu du fichier.</summary>
        public void OpenFile(string path) => OuvrirFichier(path);

        private void RemplacerAccueilSiInutile()
        {
            if (_fichiersProjet.Count == 1 && _fichiersProjet.ContainsKey(NomSansTitre) && !_fichiersModifies.Contains(NomSansTitre)
                && !_cheminsFichiers.ContainsKey(NomSansTitre))
            {
                FermerFichier(NomSansTitre, demander: false, remplacerSiVide: false);
            }
        }

        private string NomUnique(string nom)
        {
            string baseNom = Path.GetFileNameWithoutExtension(nom), ext = Path.GetExtension(nom);
            for (int i = 2; ; i++)
            {
                string candidat = $"{baseNom} ({i}){ext}";
                if (!_fichiersProjet.ContainsKey(candidat)) return candidat;
            }
        }

        /// <summary>Retire un fichier du projet (après confirmation s'il est modifié).</summary>
        /// <param name="remplacerSiVide">S'il n'en reste aucun, ouvrir un nouveau fichier vide.</param>
        private void FermerFichier(string nom, bool demander, bool remplacerSiVide = true)
        {
            if (demander && _fichiersModifies.Contains(nom))
            {
                var r = MessageBox.Show(this, string.Format(L("msg.enregistrerModifs"), nom), "AlgoCraft", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (r == DialogResult.Cancel) return;
                if (r == DialogResult.Yes) { ChargerFichier(nom); if (!EnregistrerFichierActif(false)) return; }
            }
            _fichiersProjet.Remove(nom);
            _cheminsFichiers.Remove(nom);
            _fichiersModifies.Remove(nom);
            var onglet = _ongletsVersFichiers.FirstOrDefault(kv => kv.Value == nom).Key;
            if (onglet != null) { _ongletsVersFichiers.Remove(onglet); ongletsFichiers.Retirer(onglet); }
            if (_fichierActif == nom)
            {
                _fichierActif = "";
                if (_fichiersProjet.Count > 0) ChargerFichier(_fichiersProjet.Keys.First());
                else if (remplacerSiVide) nouveauFichierToolStripMenuItem_Click(this, EventArgs.Empty);
            }
            MettreAJourAffichageFichiers();
        }

        private void AjouterMenuOnglets()
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add(L("menu.fermerFichier"), null, (s, e) => { if (!string.IsNullOrEmpty(_fichierActif)) FermerFichier(_fichierActif, true); });
            menu.Items.Add(L("menu.fermerAutres"), null, (s, e) =>
            {
                foreach (var nom in _fichiersProjet.Keys.Where(n => n != _fichierActif).ToList()) FermerFichier(nom, true);
            });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(L("menu.copierChemin"), null, (s, e) =>
            {
                if (_cheminsFichiers.TryGetValue(_fichierActif, out var c)) Clipboard.SetText(c);
            });
            menu.Items.Add(L("menu.ouvrirDossier"), null, (s, e) =>
            {
                if (_cheminsFichiers.TryGetValue(_fichierActif, out var c) && File.Exists(c))
                    System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + c + "\"");
            });
            ThemeManager.Appliquer(menu);
            ongletsFichiers.ContextMenuStrip = menu;
        }

        private void nouveauFichierToolStripMenuItem_Click(object sender, EventArgs e)
        {
            string nom = _fichiersProjet.ContainsKey(NomSansTitre) || _numeroSansTitre > 1 ? $"Sans titre {++_numeroSansTitre}.agc" : NomSansTitre;
            while (_fichiersProjet.ContainsKey(nom)) nom = $"Sans titre {++_numeroSansTitre}.agc";
            AjouterFichierProjet(nom, _estEnAnglais
                ? "Algorithm NewAlgorithm\nVariables\n\nBegin\n    \nEnd\n"
                : "Algorithme NouvelAlgorithme\nVariables\n\nDebut\n    \nFin\n");
            editeur.GotoPosition(editeur.Lines[4].Position + 4);
        }

        private void enregistrerToolStripMenuItem_Click(object sender, EventArgs e) => EnregistrerFichierActif(false);
        private void btnEnregistrer_Click(object sender, EventArgs e) => EnregistrerFichierActif(false);
        private void enregistrerSousToolStripMenuItem_Click(object sender, EventArgs e) => EnregistrerFichierActif(true);

        /// <summary>Compatibilité : « Enregistrer sous » de la version 2.</summary>
        private void EnregistrerSous() => EnregistrerFichierActif(true);

        /// <summary>Enregistre le fichier actif ; demande un emplacement s'il n'en a pas (ou si <paramref name="sous"/>).</summary>
        private bool EnregistrerFichierActif(bool sous)
        {
            SauverTexteActif();
            string chemin = null;
            if (!sous && !string.IsNullOrEmpty(_fichierActif))
            {
                if (_cheminsFichiers.TryGetValue(_fichierActif, out var c)) chemin = c;
                else if (!string.IsNullOrEmpty(CurrentProjectPath) && !_fichierActif.StartsWith("Sans titre", StringComparison.OrdinalIgnoreCase))
                    chemin = Path.Combine(CurrentProjectPath, _fichierActif);   // fichier créé par « Nouveau projet »
            }
            if (chemin == null)
            {
                using var sfd = new SaveFileDialog
                {
                    Filter = Libelles.Tr("Fichiers AlgoCraft (*.agc)|*.agc", "AlgoCraft files (*.agc)|*.agc"), DefaultExt = "agc", AddExtension = true,
                    Title = L("titre.enregistrerSous"),
                    FileName = _fichierActif.StartsWith("Sans titre", StringComparison.OrdinalIgnoreCase) ? NomAlgorithme() + ".agc" : _fichierActif
                };
                if (!string.IsNullOrEmpty(CurrentProjectPath) && Directory.Exists(CurrentProjectPath)) sfd.InitialDirectory = CurrentProjectPath;
                if (sfd.ShowDialog(this) != DialogResult.OK) return false;
                chemin = sfd.FileName;
            }
            try
            {
                // Version 5 : mise en forme à l'enregistrement (Édition › Formater en enregistrant)
                if (_prefs.FormaterEnEnregistrant) editeur.Formater(silencieux: true);
                AlgoCraft.Core.Outils.FichierSur.Ecrire(chemin, editeur.Text, Encoding.UTF8);   // jamais de fichier à moitié écrit
                string nouveauNom = Path.GetFileName(chemin);
                if (nouveauNom != _fichierActif) RenommerFichierActif(nouveauNom);
                _cheminsFichiers[_fichierActif] = chemin;
                currentFilePath = chemin;
                CurrentProjectPath = Path.GetDirectoryName(chemin);
                editeur.SetSavePoint();
                MarquerModifie(false);
                _prefs.AjouterRecent(chemin);
                MettreAJourMenuRecents();
                MettreAJourAffichageFichiers();
                Notifier(string.Format(L("msg.enregistre"), _fichierActif));
                return true;
            }
            catch (Exception ex)
            {
                Journal.Signaler(this, string.Format(L("action.enregistrer"), Path.GetFileName(chemin)), ex);
                return false;
            }
        }

        private void RenommerFichierActif(string nouveauNom)
        {
            if (_fichiersProjet.ContainsKey(nouveauNom) && nouveauNom != _fichierActif)
            {
                // Un autre fichier du projet porte ce nom : il est remplacé
                FermerFichier(nouveauNom, demander: false);
            }
            string ancien = _fichierActif;
            _fichiersProjet[nouveauNom] = _fichiersProjet[ancien];
            _fichiersProjet.Remove(ancien);
            _cheminsFichiers.Remove(ancien);
            if (_fichiersModifies.Remove(ancien)) _fichiersModifies.Add(nouveauNom);
            var onglet = _ongletsVersFichiers.FirstOrDefault(kv => kv.Value == ancien).Key;
            if (onglet != null) _ongletsVersFichiers[onglet] = nouveauNom;
            _fichierActif = nouveauNom;
            MettreAJourTitre();
        }

        private string NomAlgorithme()
        {
            var m = System.Text.RegularExpressions.Regex.Match(editeur.Text, @"^\s*(Algorithme|Algorithm)\s+(\w+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Multiline);
            return m.Success ? m.Groups[2].Value : "algorithme";
        }

        private void MettreAJourMenuRecents()
        {
            fichiersRecentsToolStripMenuItem.DropDownItems.Clear();
            var existants = _prefs.FichiersRecents.Where(File.Exists).ToList();
            if (existants.Count == 0)
            {
                fichiersRecentsToolStripMenuItem.DropDownItems.Add(new ToolStripMenuItem(L("menu.aucunRecent")) { Enabled = false });
            }
            else
            {
                int i = 1;
                foreach (var chemin in existants)
                {
                    var item = new ToolStripMenuItem($"&{i++}  {Path.GetFileName(chemin)}") { ToolTipText = chemin };
                    string c = chemin;
                    item.Click += (s, e) => OuvrirFichier(c);
                    fichiersRecentsToolStripMenuItem.DropDownItems.Add(item);
                }
                fichiersRecentsToolStripMenuItem.DropDownItems.Add(new ToolStripSeparator());
                fichiersRecentsToolStripMenuItem.DropDownItems.Add(L("menu.viderRecents"), null, (s, e) =>
                {
                    _prefs.FichiersRecents.Clear();
                    MettreAJourMenuRecents();
                });
            }
            ThemeManager.Appliquer(menuPrincipal);
        }

        private void ConstruireMenuExemples()
        {
            ouvrirUnExempleToolStripMenuItem.DropDownItems.Clear();
            ouvrirUnExempleToolStripMenuItem.DropDownItems.Add(new ToolStripMenuItem("── " + L("menu.niveauLycee") + " ──") { Enabled = false });
            foreach (var ex in ExemplesIntegres.Obtenir())
            {
                var item = new ToolStripMenuItem(ex.Key);
                string titre = ex.Key, codeEx = ex.Value;
                item.Click += (s, e) => OuvrirExemple(titre, codeEx);
                ouvrirUnExempleToolStripMenuItem.DropDownItems.Add(item);
            }
            // Exemples livrés sous forme de fichiers à côté de l'exécutable (dossier Examples)
            try
            {
                string dossier = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Examples");
                if (Directory.Exists(dossier))
                {
                    var fichiers = Directory.GetFiles(dossier, "*.agc").OrderBy(f => f).ToList();
                    if (fichiers.Count > 0)
                    {
                        ouvrirUnExempleToolStripMenuItem.DropDownItems.Add(new ToolStripSeparator());
                        ouvrirUnExempleToolStripMenuItem.DropDownItems.Add(new ToolStripMenuItem("── " + L("menu.exemplesFichiers") + " ──") { Enabled = false });
                        foreach (var f in fichiers)
                        {
                            string chemin = f;
                            ouvrirUnExempleToolStripMenuItem.DropDownItems.Add(Path.GetFileNameWithoutExtension(f), null,
                                (s, e) => OuvrirExempleFichier(chemin));
                        }
                    }
                }
            }
            catch (Exception ex) { Journal.Avertir("Liste des exemples", ex); }
        }

        /// <summary>Ouvre un exemple dans un nouvel onglet (le code en cours n'est plus écrasé).</summary>
        private void OuvrirExemple(string titre, string code)
        {
            RemplacerAccueilSiInutile();
            string nom = new string(titre.Split('—').Last().Trim().Where(c => char.IsLetterOrDigit(c) || c == ' ' || c == '_' || c == '-').ToArray()).Trim();
            if (nom.Length == 0) nom = "Exemple";
            nom += ".agc";
            if (_fichiersProjet.ContainsKey(nom)) { ChargerFichier(nom); return; }
            AjouterFichierProjet(nom, code);
            MarquerModifie(false);
        }

        private void nouveauToolStripMenuItem_Click(object sender, EventArgs e) => OuvrirNouveauProjet();
        private void btnNouveau_Click(object sender, EventArgs e) => OuvrirNouveauProjet();


        private void MainForm_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
        }

        private void MainForm_DragDrop(object sender, DragEventArgs e)
        {
            if (e.Data.GetData(DataFormats.FileDrop) is string[] fichiers)
                foreach (var f in fichiers.Where(File.Exists)) OuvrirFichier(f);
        }

        private void quitterToolStripMenuItem_Click(object sender, EventArgs e) => Close();

        #endregion

        #region Exports

        private string TexteConsole => consoleExecution.TexteSortie;

        private bool VerifierCodeNonVide(string titre)
        {
            if (!string.IsNullOrWhiteSpace(editeur.Text)) return true;
            Notification.Afficher(this, L("msg.aucunCodeExport"), Notification.Genre.Avertissement);
            return false;
        }

        private void Exporter(string titre, string filtre, string extension, Action<string> ecrire)
        {
            if (!VerifierCodeNonVide(titre)) return;
            using var sfd = new SaveFileDialog
            {
                Filter = filtre, Title = titre,
                FileName = $"{NomAlgorithme()}_{DateTime.Now:yyyyMMdd_HHmmss}{extension}"
            };
            if (sfd.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                ecrire(sfd.FileName);
                Notifier(string.Format(L("msg.exporte"), Path.GetFileName(sfd.FileName)));
                if (MessageBox.Show(this, string.Format(L("msg.exporteOuvrir"), sfd.FileName), titre,
                        MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(sfd.FileName) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Journal.Signaler(this, titre, ex);
            }
        }

        private void exporterEnFichierPDFToolStripMenuItem_Click(object sender, EventArgs e) =>
            Exporter(L("titre.exportPdf"), _estEnAnglais ? "PDF Files (*.pdf)|*.pdf" : "Fichiers PDF (*.pdf)|*.pdf", ".pdf",
                chemin => ServiceExport.ExporterPdf(editeur.Text, TexteConsole, chemin));

        private void ExporterLatex_Click(object sender, EventArgs e) =>
            Exporter(L("titre.exportLatex"), Libelles.Tr("Fichiers LaTeX (*.tex)|*.tex|Tous les fichiers (*.*)|*.*", "LaTeX files (*.tex)|*.tex|All files (*.*)|*.*"), ".tex",
                chemin => File.WriteAllText(chemin, ServiceExport.GenererLatex(editeur.Text, TexteConsole), Encoding.UTF8));

        private void ExporterHtml_Click(object sender, EventArgs e) =>
            Exporter(L("titre.exportHtml"), Libelles.Tr("Fichiers HTML (*.html)|*.html|Tous les fichiers (*.*)|*.*", "HTML files (*.html)|*.html|All files (*.*)|*.*"), ".html",
                chemin => File.WriteAllText(chemin, ServiceExport.GenererHtml(editeur.Text, TexteConsole), Encoding.UTF8));

        private void exporterLeCodeVersUnFichierTexteToolStripMenuItem_Click(object sender, EventArgs e) =>
            Exporter(L("titre.exportTexte"), _estEnAnglais ? "Text Files (*.txt)|*.txt|All Files (*.*)|*.*" : "Fichiers texte (*.txt)|*.txt|Tous les fichiers (*.*)|*.*", ".txt",
                chemin => File.WriteAllText(chemin, ServiceExport.GenererTexte(editeur.Text, _estEnAnglais), Encoding.UTF8));

        #endregion

        #region Édition

        /// <summary>Contrôle de texte qui a le focus (éditeur, console, recherche…) pour les commandes Couper/Copier/Coller.</summary>
        private Control ControleActif()
        {
            Control c = ActiveControl;
            while (c is ContainerControl cc && cc.ActiveControl != null) c = cc.ActiveControl;
            return c;
        }

        private void btnUndo_Click(object sender, EventArgs e) { if (ControleActif() is TextBoxBase tb) tb.Undo(); else editeur.Undo(); }
        private void btnRedo_Click(object sender, EventArgs e) => editeur.Redo();

        private void couperToolStripMenuItem_Click(object sender, EventArgs e) { if (ControleActif() is TextBoxBase tb) tb.Cut(); else editeur.Cut(); }
        private void copierToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var c = ControleActif();
            if (c is TextBoxBase tb) tb.Copy();
            else if (c is VisionneuseCode v) v.Copy();
            else editeur.Copy();
        }
        private void collerToolStripMenuItem_Click(object sender, EventArgs e) { if (ControleActif() is TextBoxBase tb) tb.Paste(); else editeur.Paste(); }
        private void selctionnerToolStripMenuItem_Click(object sender, EventArgs e) { if (ControleActif() is TextBoxBase tb) tb.SelectAll(); else editeur.SelectAll(); }

        // Commandes « ligne » de la version 2 (conservées)
        private void copierLigneCtrlCToolStripMenuItem_Click(object sender, EventArgs e)
        {
            string ligne = editeur.Lines[editeur.CurrentLine].Text.TrimEnd('\r', '\n');
            if (ligne.Length > 0) Clipboard.SetText(ligne);
        }

        private void couperLigneCtrlXToolStripMenuItem_Click(object sender, EventArgs e)
        {
            copierLigneCtrlCToolStripMenuItem_Click(sender, e);
            editeur.SupprimerLigne();
        }

        private void collerLigneCtrlVToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (!Clipboard.ContainsText()) return;
            string texte = Clipboard.GetText().Replace("\r\n", "\n").Replace("\n", "\r\n");
            if (!texte.EndsWith("\r\n")) texte += "\r\n";
            editeur.InsertText(editeur.Lines[editeur.CurrentLine].Position, texte);
        }

        private void dupliquerLigneToolStripMenuItem_Click(object sender, EventArgs e) => editeur.DupliquerLigne();
        private void reindenterToolStripMenuItem_Click(object sender, EventArgs e) { editeur.Focus(); editeur.Formater(); }
        private void btnComment_Click(object sender, EventArgs e) => editeur.BasculerCommentaire();
        private void rechercherToolStripMenuItem_Click(object sender, EventArgs e) => barreRecherche.Ouvrir(false);
        private void remplacerToolStripMenuItem_Click(object sender, EventArgs e) => barreRecherche.Ouvrir(true);

        private void allerALaLigneToolStripMenuItem_Click(object sender, EventArgs e)
        {
            string saisie = Microsoft.VisualBasic.Interaction.InputBox(
                string.Format(L("msg.allerLigne"), editeur.Lines.Count), L("titre.allerLigne"), (editeur.CurrentLine + 1).ToString());
            if (int.TryParse(saisie, out int ligne)) editeur.AllerA(ligne);
        }

        private void zoomAvantToolStripMenuItem_Click(object sender, EventArgs e) => editeur.ZoomIn();
        private void zoomArriereToolStripMenuItem_Click(object sender, EventArgs e) => editeur.ZoomOut();
        private void zoomDefautToolStripMenuItem_Click(object sender, EventArgs e) => editeur.Zoom = 0;

        private void MettreAJourZoom()
        {
            float taille = editeur.TaillePolice + editeur.Zoom;
            lblZoom.Text = $"{Math.Round(taille / editeur.TaillePolice * 100)} %";
        }

        private void MettreAJourPosition()
        {
            int pos = editeur.CurrentPosition;
            int ligne = editeur.LineFromPosition(pos);
            SuivreCurseurStructure();
            int col = editeur.GetColumn(pos) + 1;
            string sel = editeur.SelectionEnd > editeur.SelectionStart ? $"  ({editeur.SelectionEnd - editeur.SelectionStart} {L("etat.selection")})" : "";
            lblPosition.Text = string.Format(L("etat.position"), ligne + 1, col) + sel;
        }

        private ContextMenuStrip CreerMenuContextuel()
        {
            var menu = new ContextMenuStrip();
            // Corrections proposées pour la ligne du curseur (visibles seulement s'il y en a)
            var corriger = new ToolStripMenuItem(L("corrigerToolStripMenuItem")) { ShortcutKeyDisplayString = "Ctrl+." };
            corriger.Click += (s, e) => OuvrirAmpoule();
            var separateurCorriger = new ToolStripSeparator();
            menu.Opening += (s, e) =>
            {
                bool correctifs = editeur.CorrectifsDeLaLigne().Count > 0;
                corriger.Visible = separateurCorriger.Visible = correctifs;
                corriger.Image = Icones.ImageEchelle(Icones.Ampoule, ThemeManager.Courant.Avertissement, 16, DeviceDpi);
            };
            menu.Items.Add(corriger);
            menu.Items.Add(separateurCorriger);
            menu.Items.Add(new ToolStripMenuItem(L("definitionToolStripMenuItem"), null, (s, e) => editeur.AllerALaDefinition()) { ShortcutKeyDisplayString = "F12" });
            menu.Items.Add(new ToolStripMenuItem(L("renommerToolStripMenuItem"), null, (s, e) => editeur.DemanderRenommage()) { ShortcutKeyDisplayString = "F2" });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(L("menu.couper"), null, (s, e) => editeur.Cut());
            menu.Items.Add(L("menu.copier"), null, (s, e) => editeur.Copy());
            menu.Items.Add(L("menu.coller"), null, (s, e) => editeur.Paste());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(L("menu.commenter"), null, (s, e) => editeur.BasculerCommentaire());
            menu.Items.Add(new ToolStripMenuItem(L("menu.reindenter"), null, (s, e) => editeur.Formater()) { ShortcutKeyDisplayString = "Ctrl+Maj+F" });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(L("menu.executer"), null, btnTester_Click);
            menu.Items.Add(new ToolStripMenuItem(L("pointArretToolStripMenuItem"), null, (s, e) => editeur.BasculerPointArret()) { ShortcutKeyDisplayString = "F9" });
            menu.Items.Add(L("menu.selectionTout"), null, (s, e) => editeur.SelectAll());
            return menu;
        }

        /// <summary>
        /// Insère un modèle de code au curseur (boutons de la palette).
        /// Version 3 : l'indentation de la ligne est respectée, le mot à remplacer est sélectionné,
        /// et le « ; » qui était ajouté automatiquement en fin d'instruction n'est plus ajouté.
        /// </summary>
        private void InsererTexte(string texte)
        {
            if (string.IsNullOrEmpty(texte)) return;
            string modele = texte.Replace("\\n", "\n").Replace("\r\n", "\n");
            if (!modele.Contains('|') && modele.TrimEnd().EndsWith("()")) modele = modele.TrimEnd().Insert(modele.TrimEnd().Length - 1, "|");
            bool multiLigne = modele.TrimEnd('\n').Contains('\n');
            if (multiLigne)
            {
                // Les modèles de la version 2 indentent le corps avec 4 espaces : on les convertit en niveaux
                modele = string.Join("\n", modele.TrimEnd('\n').Split('\n').Select(l => l.StartsWith("    ") ? "\t" + l.Substring(4) : l));
                // Bloc inséré sur sa propre ligne
                var ligne = editeur.Lines[editeur.CurrentLine];
                if (ligne.Text.Trim().Length > 0)
                {
                    editeur.GotoPosition(ligne.EndPosition - (ligne.Text.EndsWith("\r\n") ? 2 : ligne.Text.EndsWith("\n") ? 1 : 0));
                    editeur.InsertText(editeur.CurrentPosition, "\r\n");
                    editeur.GotoPosition(editeur.CurrentPosition + 2);
                    editeur.Lines[editeur.CurrentLine].Indentation = ligne.Indentation;
                    editeur.GotoPosition(editeur.Lines[editeur.CurrentLine].IndentPosition);
                }
            }
            else modele = modele.TrimEnd('\n');
            editeur.InsererModele(modele);
        }

        #endregion

        #region Panneaux

        private void panneauLateralToolStripMenuItem_Click(object sender, EventArgs e)
        {
            splitPrincipal.Panel1Collapsed = !splitPrincipal.Panel1Collapsed;
            _lateralReplieAuto = false;   // choix de l'utilisateur : plus de repli / réouverture automatique
            MettreAJourCochesPanneaux();
        }

        private void panneauTraductionToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AfficherPanneauTraduction(splitEditeur.Panel2Collapsed);
        }

        private void AfficherPanneauTraduction(bool afficher)
        {
            splitEditeur.Panel2Collapsed = !afficher;
            _traductionReplieeAuto = false;
            if (afficher) panneauTraduction.Traduire(editeur.Text);
            MettreAJourCochesPanneaux();
        }

        private void panneauBasToolStripMenuItem_Click(object sender, EventArgs e) => AfficherPanneauBas(splitVertical.Panel2Collapsed);

        private void AfficherPanneauBas(bool afficher)
        {
            splitVertical.Panel2Collapsed = !afficher;
            MettreAJourCochesPanneaux();
        }

        private void MettreAJourCochesPanneaux()
        {
            panneauLateralToolStripMenuItem.Checked = !splitPrincipal.Panel1Collapsed;
            panneauTraductionToolStripMenuItem.Checked = !splitEditeur.Panel2Collapsed;
            panneauBasToolStripMenuItem.Checked = !splitVertical.Panel2Collapsed;
            btnTraduction.Checked = !splitEditeur.Panel2Collapsed;
        }

        private void lblProblemes_Click(object sender, EventArgs e)
        {
            AfficherPanneauBas(true);
            ongletsBas.Selectionner(_ongletProblemes);
        }

        private void annotationsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            annotationsToolStripMenuItem.Checked = !annotationsToolStripMenuItem.Checked;
            editeur.AnnotationsErreurs = annotationsToolStripMenuItem.Checked;
            if (!editeur.AnnotationsErreurs) editeur.AnnotationClearAll();
        }

        private void analyseDirectToolStripMenuItem_Click(object sender, EventArgs e)
        {
            _prefs.AnalyseEnDirect = analyseDirectToolStripMenuItem.Checked = !analyseDirectToolStripMenuItem.Checked;
            if (_prefs.AnalyseEnDirect) DemanderAnalyse(0); else { editeur.EffacerDiagnostics(); panneauProblemes.Vider(); }
        }

        /// <summary>Message temporaire dans la barre d'état (remplace les boîtes « Fichier enregistré ! »).</summary>
        private void Notifier(string message)
        {
            lblMessage.Text = message;
            _minuterieMessage.Stop();
            _minuterieMessage.Start();
        }

        private readonly Timer _minuterieMessage = new Timer { Interval = 6000 };

        private void MettreAJourCompteurs()
        {
            var t = ThemeManager.Courant;
            int erreurs = panneauProblemes.NbErreurs, avert = panneauProblemes.NbAvertissements;
            lblProblemes.Text = $"{erreurs} {(erreurs > 1 ? L("etat.erreurs") : L("etat.erreur"))}   {avert} {(avert > 1 ? L("etat.avertissements") : L("etat.avertissement"))}";
            lblProblemes.Image = Icones.Image(erreurs > 0 ? Icones.Erreur : avert > 0 ? Icones.Avertissement : Icones.Info,
                _executionEnCours ? Color.White : erreurs > 0 ? t.Erreur : avert > 0 ? t.Avertissement : t.TexteSecondaire, 14);
            if (_ongletProblemes != null)
                ongletsBas.DefinirBadge(_ongletProblemes, erreurs + avert > 0 ? (erreurs + avert).ToString() : null,
                    erreurs > 0 ? t.Erreur : avert > 0 ? (Color?)t.Avertissement : null);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData != Keys.Escape || !barreRecherche.Visible)
                if (TraiterRaccourci51(keyData)) return true;   // version 5.1 : Ctrl+, Ctrl+\ Ctrl+Maj+E, Échap en mode Zen
            switch (keyData)
            {
                case Keys.Escape when barreRecherche.Visible:
                    barreRecherche.Fermer(); return true;
                case Keys.Escape when EnPresentation:
                    BasculerPresentation(); return true;
                case Keys.Escape when _pageAccueil != null && _pageAccueil.Visible:
                    AfficherAccueil(false); return true;
                case Keys.Control | Keys.Oemplus:
                case Keys.Control | Keys.Add:
                    editeur.ZoomIn(); return true;
                case Keys.Control | Keys.OemMinus:
                case Keys.Control | Keys.Subtract:
                    editeur.ZoomOut(); return true;
                case Keys.Control | Keys.W:
                    if (!string.IsNullOrEmpty(_fichierActif)) FermerFichier(_fichierActif, true);
                    return true;
                case Keys.Control | Keys.Tab:
                    if (_fichiersProjet.Count > 1)
                    {
                        var noms = _fichiersProjet.Keys.ToList();
                        ChargerFichier(noms[(noms.IndexOf(_fichierActif) + 1) % noms.Count]);
                    }
                    return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        #endregion

        #region Variables et structures déclarées (IAutoCompletionProvider)

        public List<string> GetNomsVariables() => _variablesDeclarees;
        public List<string> GetNomsStructures() => _structuresDeclarees;
        public Dictionary<string, List<string>> GetChampsStructures() => _champsStructures;

        public void AjouterVariable(string nomVariable)
        {
            if (!_variablesDeclarees.Contains(nomVariable)) _variablesDeclarees.Add(nomVariable);
        }

        public void AjouterStructure(string nomStructure, Dictionary<string, string> champs)
        {
            if (_structuresDeclarees.Contains(nomStructure)) return;
            _structuresDeclarees.Add(nomStructure);
            _champsStructures[nomStructure] = champs.Keys.ToList();
        }

        public void ViderElementsDeclares()
        {
            _variablesDeclarees.Clear();
            _structuresDeclarees.Clear();
            _champsStructures.Clear();
        }

        #endregion

        #region Aide

        /// <summary>Aide › Voir le site (Maj+F1) : ouvre le site d'AlgoCraft (sa copie locale si l'ordinateur est hors ligne).</summary>
        private void aideToolStripMenuItem1_Click(object sender, EventArgs e) => Liens.OuvrirSite(this);

        private void aProposAlgoCraftToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using var form = new FormCredits();
            form.ShowDialog(this);
        }

        private void raccourcisToolStripMenuItem_Click(object sender, EventArgs e)
        {
            MessageBox.Show(this, L("aide.raccourcis"), L("titre.raccourcis"), MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void grammaireToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AjouterFichierProjet(L("aide.memoNom"), L("aide.memo"));
            MarquerModifie(false);
        }

        #endregion
    }
}

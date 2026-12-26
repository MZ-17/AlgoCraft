using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using AlgoCraft.Core.Diagnostics;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Nouveautés de la version 4 dans la fenêtre principale :
    ///  • correction automatique des erreurs (Problèmes › « Corriger », Ctrl+.) ;
    ///  • points d'arrêt (F9) : l'exécution s'arrête sur la ligne, F5 continue, F10 avance d'une ligne ;
    ///  • Édition › Formater le code, Renommer (F2), Aller à la définition (F12) ;
    ///  • sauvegarde de récupération toutes les 30 s et reprise après un plantage ;
    ///  • page d'accueil ; mode présentation (F11) ; recherche des mises à jour sur GitHub.
    /// </summary>
    public partial class MainForm
    {
        private PageAccueil _pageAccueil;
        private bool _demarrageVide;
        private ToolStripMenuItem _menuRenommer, _menuDefinition, _menuCorriger, _menuPointArret, _menuSupprimerPoints,
                                  _menuPresentation, _menuAccueil, _menuMiseAJour;
        private ToolStripStatusLabel _lblMiseAJour, _lblPointsArret;

        /// <summary>Appelé à la fin de InitialiserAmeliorations (fenêtre affichée).</summary>
        private void InitialiserVersion4()
        {
            // Correctifs
            panneauProblemes.CorrectifDemande += (s, c) => AppliquerCorrectif(c);
            editeur.Notification += (s, message) => Notifier(message);

            // Points d'arrêt et pause pendant l'exécution
            editeur.PointsArretChange += (s, e) => { _interpreteur.DefinirPointsArret(editeur.PointsArret); MettreAJourPointsArret(); };
            _interpreteur.SuivreLignes = true;
            _interpreteur.AvantExecutionLigne += (index, ligne, variables) => SurThreadInterface(() => EntrerPause(index, ligne, variables));

            AjouterMenusVersion4();
            AjouterEtiquettesEtat();
            InitialiserRecuperation();
            InitialiserPageAccueil();
            AppliquerLangueVersion4();
            InitialiserVersion5();

            // Après l'affichage : récupération d'un éventuel plantage, puis vérification des mises à jour
            // Page d'accueil affichée dès maintenant s'il n'y a rien à récupérer : elle n'apparaît pas après coup
            bool accueil = _demarrageVide && _prefs.AccueilAuDemarrage, aRecuperer = File.Exists(IndexRecuperation);
            if (accueil && !aRecuperer) AfficherAccueil(true);
            QuandDemarrageFini(() =>
            {
                if (aRecuperer && !ProposerRecuperation() && accueil) AfficherAccueil(true);
                PlanifierVerificationMiseAJour();
            });
        }

        // ══════════════════════════════════════════════════════════════════
        // Menus
        // ══════════════════════════════════════════════════════════════════

        private static ToolStripMenuItem Item(string nom, string glyphe, string raccourci, EventHandler clic, Keys touches = Keys.None)
        {
            var item = new ToolStripMenuItem(Libelles.T(nom)) { Name = nom, ShortcutKeyDisplayString = raccourci, Tag = glyphe };
            if (touches != Keys.None) item.ShortcutKeys = touches;
            item.Click += clic;
            return item;
        }

        private static void Inserer(ToolStripMenuItem menu, ToolStripItem apres, params ToolStripItem[] items)
        {
            int i = apres != null ? menu.DropDownItems.IndexOf(apres) + 1 : menu.DropDownItems.Count;
            foreach (var it in items) menu.DropDownItems.Insert(i++, it);
        }

        private void AjouterMenusVersion4()
        {
            // Édition
            reindenterToolStripMenuItem.Tag = Icones.Formater;
            _menuRenommer = Item("renommerToolStripMenuItem", Icones.Renommer, "F2", (s, e) => { editeur.Focus(); editeur.DemanderRenommage(); });
            _menuDefinition = Item("definitionToolStripMenuItem", Icones.Definition, "F12", (s, e) => { editeur.Focus(); editeur.AllerALaDefinition(); });
            _menuCorriger = Item("corrigerToolStripMenuItem", Icones.Ampoule, "Ctrl+.", (s, e) => OuvrirAmpoule());
            Inserer(editionToolStripMenuItem, reindenterToolStripMenuItem, _menuRenommer, _menuDefinition, _menuCorriger);

            // Exécution
            _menuPointArret = Item("pointArretToolStripMenuItem", Icones.PointArret, "F9", (s, e) => editeur.BasculerPointArret());
            _menuSupprimerPoints = Item("supprimerPointsArretToolStripMenuItem", null, null, (s, e) => editeur.SupprimerPointsArret(),
                Keys.Control | Keys.Shift | Keys.F9);
            Inserer(executionToolStripMenuItem, pasAPasToolStripMenuItem, new ToolStripSeparator(), _menuPointArret, _menuSupprimerPoints);

            // Affichage
            _menuPresentation = Item("modePresentationToolStripMenuItem", Icones.Presentation, null, (s, e) => BasculerPresentation(), Keys.F11);
            Inserer(affichageToolStripMenuItem, null, new ToolStripSeparator(), _menuPresentation);

            // Fichier
            _menuAccueil = Item("pageAccueilToolStripMenuItem", Icones.Accueil, null, (s, e) => AfficherAccueil(true));
            Inserer(fichierToolStripMenuItem, ouvrirUnExempleToolStripMenuItem, _menuAccueil);

            // Aide
            _menuMiseAJour = Item("miseAJourToolStripMenuItem", Icones.MiseAJour, null, async (s, e) => await VerifierMiseAJourAsync(manuelle: true));
            Inserer(aideToolStripMenuItem, contactToolStripMenuItem, _menuMiseAJour);

            AppliquerIconesVersion4(ThemeManager.Courant);
            ThemeManager.Appliquer(menuPrincipal);
        }

        /// <summary>Icônes des menus ajoutés (glyphe rangé dans Tag), recolorées à chaque changement de thème.</summary>
        private void AppliquerIconesVersion4(Theme t)
        {
            foreach (var item in new[] { reindenterToolStripMenuItem, _menuRenommer, _menuDefinition, _menuCorriger, _menuPointArret, _menuPresentation, _menuAccueil, _menuMiseAJour })
            {
                if (item?.Tag is string glyphe)
                {
                    Color c = glyphe == Icones.PointArret ? Color.FromArgb(209, 52, 56) : glyphe == Icones.Ampoule ? t.Avertissement : t.Texte;
                    item.Image = Icones.ImageEchelle(glyphe, c, 16, DeviceDpi);
                }
            }
        }

        private void AjouterEtiquettesEtat()
        {
            _lblPointsArret = new ToolStripStatusLabel { Visible = false, Margin = new Padding(8, 0, 8, 0) };
            _lblPointsArret.Click += (s, e) => editeur.SupprimerPointsArret();
            _lblMiseAJour = new ToolStripStatusLabel { Visible = false, IsLink = true, Margin = new Padding(8, 0, 8, 0) };
            _lblMiseAJour.Click += async (s, e) => await VerifierMiseAJourAsync(manuelle: true);
            barreEtat.Items.Insert(Math.Min(1, barreEtat.Items.Count), _lblPointsArret);
            barreEtat.Items.Add(_lblMiseAJour);
        }

        /// <summary>Textes des éléments ajoutés (appelé à chaque changement de langue).</summary>
        private void AppliquerLangueVersion4()
        {
            if (_menuRenommer == null) return;
            foreach (var item in new[] { reindenterToolStripMenuItem, _menuRenommer, _menuDefinition, _menuCorriger, _menuPointArret, _menuSupprimerPoints, _menuPresentation, _menuAccueil, _menuMiseAJour })
                item.Text = L(item.Name);
            _lblPointsArret.ToolTipText = L("etat.pointsArret.tip");
            MettreAJourPointsArret();
            if (_pageAccueil != null && _pageAccueil.Visible) RemplirAccueil();
        }

        // ══════════════════════════════════════════════════════════════════
        // Correctifs
        // ══════════════════════════════════════════════════════════════════

        private void AppliquerCorrectif(Correctif c)
        {
            if (!editeur.AppliquerCorrectif(c))
            {
                Notifier(L("msg.correctifPerime"));
                return;
            }
            Notifier(string.Format(L("msg.correctifApplique"), c.Titre));
            editeur.Focus();
            DemanderAnalyse(0);
        }

        // ══════════════════════════════════════════════════════════════════
        // Points d'arrêt et pause
        // ══════════════════════════════════════════════════════════════════

        private readonly Dictionary<string, List<int>> _pointsArretParFichier = new Dictionary<string, List<int>>();
        private bool _enPauseUI;

        private void MettreAJourPointsArret()
        {
            if (_lblPointsArret == null) return;
            int n = editeur.PointsArret.Count;
            _lblPointsArret.Visible = n > 0;
            _lblPointsArret.Text = "● " + string.Format(L("etat.pointsArret"), n);
        }

        /// <summary>Avant de changer de fichier : garde ses points d'arrêt (l'éditeur ne contient qu'un document à la fois).</summary>
        private void MemoriserPointsArret()
        {
            if (!string.IsNullOrEmpty(_fichierActif)) _pointsArretParFichier[_fichierActif] = editeur.PointsArret.ToList();
        }

        private void RestaurerPointsArret()
        {
            editeur.DefinirPointsArret(_pointsArretParFichier.TryGetValue(_fichierActif ?? "", out var lignes) ? lignes : null);
            _interpreteur?.DefinirPointsArret(editeur.PointsArret);
            MettreAJourPointsArret();
        }

        /// <summary>L'exécution s'est arrêtée (point d'arrêt ou « Ligne suivante ») : ligne en surbrillance, variables à jour.</summary>
        private void EntrerPause(int index, string ligne, Dictionary<string, string> variables)
        {
            if (!_executionEnCours || IsDisposed) return;
            _enPauseUI = true;
            editeur.MarquerLigneExecution(index);
            if (index < editeur.FirstVisibleLine || index >= editeur.FirstVisibleLine + editeur.LinesOnScreen - 1)
                editeur.FirstVisibleLine = Math.Max(0, index - editeur.LinesOnScreen / 3);
            RemplirVariables(variables, enDirect: true);
            AfficherPanneauBas(true);
            if (_ongletVariables != null) ongletsBas.Selectionner(_ongletVariables);

            btnTester.Enabled = executerToolStripMenuItem.Enabled = true;
            btnPasAPas.Enabled = pasAPasToolStripMenuItem.Enabled = true;
            btnTester.Text = L("btnTester.continuer");
            btnPasAPas.Text = L("btnPasAPas.suivant");
            btnTester.ToolTipText = L("btnTester.continuer.tip");
            btnPasAPas.ToolTipText = L("btnPasAPas.suivant.tip");
            AfficherEtat(string.Format(L("etat.pause"), index + 1), true);
            consoleExecution.EcrireLigne("⏸ " + string.Format(L("console.pause"), index + 1, ligne), ConsoleExecution.Genre.Info);
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
            editeur.Focus();
        }

        /// <summary>F5 (continuer) ou F10 (ligne suivante) pendant une pause.</summary>
        private void Reprendre(bool uneLigne)
        {
            SortirPauseVisuel();
            btnTester.Enabled = executerToolStripMenuItem.Enabled = false;
            btnPasAPas.Enabled = pasAPasToolStripMenuItem.Enabled = false;
            AfficherEtat(L("etat.execution"), true);
            if (uneLigne) _interpreteur.EtapeSuivante(); else _interpreteur.ContinuerSansPause();
        }

        private void SortirPauseVisuel()
        {
            if (!_enPauseUI) return;
            _enPauseUI = false;
            editeur.MarquerLigneExecution(-1);
            btnTester.Text = L("btnTester");
            btnPasAPas.Text = L("btnPasAPas");
            btnTester.ToolTipText = L("btnTester.tip");
            btnPasAPas.ToolTipText = L("btnPasAPas.tip");
        }

        /// <summary>Affiche des variables dans l'onglet Variables (valeurs actuelles pendant une pause, finales après l'exécution).</summary>
        private void RemplirVariables(Dictionary<string, string> etat, bool enDirect)
        {
            if (etat == null) return;
            if (_listeVariables.Columns.Count == 3) _listeVariables.Columns[2].Text = L(enDirect ? "variables.actuelle" : "variables.valeur");
            var anciennes = _listeVariables.Items.Cast<ListViewItem>().ToDictionary(i => i.Text, i => i.SubItems[2].Text, StringComparer.OrdinalIgnoreCase);
            var t = ThemeManager.Courant;
            _listeVariables.BeginUpdate();
            _listeVariables.Items.Clear();
            foreach (var kv in etat.OrderBy(k => k.Key, StringComparer.OrdinalIgnoreCase))
            {
                string v = kv.Value ?? "";
                int eg = v.IndexOf(" = ", StringComparison.Ordinal);
                string type = eg >= 0 ? v.Substring(0, eg) : "";
                string valeur = eg >= 0 ? v.Substring(eg + 3) : v;
                var item = new ListViewItem(kv.Key) { ToolTipText = valeur, UseItemStyleForSubItems = false };
                item.SubItems.Add(type);
                var sv = item.SubItems.Add(valeur);
                // Valeur modifiée depuis la pause précédente : en couleur d'accent et en gras
                if (enDirect && anciennes.TryGetValue(kv.Key, out var avant) && avant != valeur)
                {
                    sv.ForeColor = t.Accent;
                    sv.Font = new Font(_listeVariables.Font, FontStyle.Bold);
                }
                _listeVariables.Items.Add(item);
            }
            _listeVariables.EndUpdate();
            bool vide = _listeVariables.Items.Count == 0;
            _listeVariables.Visible = !vide;
            _variablesVide.Visible = vide;
            ongletsBas.DefinirBadge(_ongletVariables, vide ? null : _listeVariables.Items.Count.ToString());
        }

        // ══════════════════════════════════════════════════════════════════
        // Récupération après plantage
        // ══════════════════════════════════════════════════════════════════

        private sealed class EntreeRecuperation
        {
            public string Nom { get; set; }
            public string Chemin { get; set; }
            public string Fichier { get; set; }
            public DateTime Date { get; set; }
        }

        private static string DossierRecuperation => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AlgoCraft", "recuperation");
        private static string IndexRecuperation => Path.Combine(DossierRecuperation, "index.json");

        private readonly Timer _minuterieRecuperation = new Timer { Interval = 30_000 };

        private void InitialiserRecuperation()
        {
            _minuterieRecuperation.Tick += (s, e) => SauvegarderRecuperation();
            _minuterieRecuperation.Start();
        }

        /// <summary>Copie des fichiers modifiés et non enregistrés (toutes les 30 s), relue au démarrage après un plantage.</summary>
        private void SauvegarderRecuperation()
        {
            try
            {
                SauverTexteActif();
                var modifies = _fichiersModifies
                    .Where(n => _fichiersProjet.ContainsKey(n))
                    .Where(n => !(n.StartsWith("Sans titre", StringComparison.OrdinalIgnoreCase) && ExemplesIntegres.EstDemarrage(_fichiersProjet[n])))
                    .ToList();
                if (modifies.Count == 0) { EffacerRecuperation(); return; }

                Directory.CreateDirectory(DossierRecuperation);
                string lot = DateTime.Now.ToString("HHmmssfff");
                var index = new List<EntreeRecuperation>();
                int i = 0;
                foreach (var nom in modifies)
                {
                    string fichier = $"{lot}-{++i}.agc";
                    File.WriteAllText(Path.Combine(DossierRecuperation, fichier), _fichiersProjet[nom]);
                    index.Add(new EntreeRecuperation
                    {
                        Nom = nom, Chemin = _cheminsFichiers.TryGetValue(nom, out var c) ? c : null, Fichier = fichier, Date = DateTime.Now
                    });
                }
                File.WriteAllText(IndexRecuperation, JsonSerializer.Serialize(index));
                // Anciennes copies : supprimées une fois le nouvel index écrit
                foreach (var f in Directory.GetFiles(DossierRecuperation, "*.agc"))
                    if (!Path.GetFileName(f).StartsWith(lot + "-", StringComparison.Ordinal)) File.Delete(f);
            }
            catch (Exception ex) { Journal.Avertir("Copie de récupération", ex); }
        }

        /// <summary>Fermeture normale : plus rien à récupérer.</summary>
        private static void EffacerRecuperation()
        {
            try { if (Directory.Exists(DossierRecuperation)) Directory.Delete(DossierRecuperation, true); }
            catch (Exception ex) { Journal.Avertir("Nettoyage de la récupération", ex); }
        }

        /// <summary>Au démarrage : des copies existent, donc AlgoCraft ne s'est pas fermé normalement. Renvoie vrai si des fichiers ont été rouverts.</summary>
        private bool ProposerRecuperation()
        {
            List<EntreeRecuperation> index;
            try
            {
                if (!File.Exists(IndexRecuperation)) return false;
                index = JsonSerializer.Deserialize<List<EntreeRecuperation>>(File.ReadAllText(IndexRecuperation)) ?? new List<EntreeRecuperation>();
                index = index.Where(e => File.Exists(Path.Combine(DossierRecuperation, e.Fichier ?? ""))).ToList();
            }
            catch (Exception ex) { Journal.Avertir("Lecture de la récupération", ex); EffacerRecuperation(); return false; }
            if (index.Count == 0) { EffacerRecuperation(); return false; }

            string liste = string.Join("\n", index.Select(e => $"  • {e.Nom}  ({e.Date:dd/MM HH:mm})"));
            var r = MessageBox.Show(this, string.Format(L("recuperation.message"), index.Count, liste), L("recuperation.titre"),
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (r != DialogResult.Yes) { EffacerRecuperation(); return false; }

            foreach (var e in index)
            {
                try
                {
                    string contenu = File.ReadAllText(Path.Combine(DossierRecuperation, e.Fichier));
                    string nom = e.Nom;
                    if (!string.IsNullOrEmpty(e.Chemin) && File.Exists(e.Chemin))
                    {
                        OuvrirFichier(e.Chemin);
                        nom = _cheminsFichiers.FirstOrDefault(kv => string.Equals(kv.Value, e.Chemin, StringComparison.OrdinalIgnoreCase)).Key ?? nom;
                    }
                    else if (!_fichiersProjet.ContainsKey(nom)) AjouterFichierProjet(nom, "");
                    ChargerFichier(nom);
                    if (editeur.Text != contenu)
                    {
                        // Remplacement annulable : le fichier apparaît comme modifié (●) jusqu'à son enregistrement
                        editeur.TargetWholeDocument();
                        editeur.ReplaceTarget(contenu);
                    }
                }
                catch (Exception ex) { Journal.Avertir("Récupération de " + e.Nom, ex); }
            }
            EffacerRecuperation();
            Notifier(string.Format(L("recuperation.fait"), index.Count));
            return true;
        }

        // ══════════════════════════════════════════════════════════════════
        // Page d'accueil
        // ══════════════════════════════════════════════════════════════════

        private void InitialiserPageAccueil()
        {
            _pageAccueil = new PageAccueil { Dock = DockStyle.Fill, Visible = false };
            _pageAccueil.Demande += (s, action) => ActionAccueil(action);
            _pageAccueil.AfficherAuDemarrageChange += (s, oui) => _prefs.AccueilAuDemarrage = oui;
            pnlEditeur.Controls.Add(_pageAccueil);
            _pageAccueil.BringToFront();
        }

        private void RemplirAccueil() =>
            _pageAccueil.Remplir(_prefs.FichiersRecents, ExemplesIntegres.Obtenir().Keys, _prefs.AccueilAuDemarrage);

        private void AfficherAccueil(bool afficher)
        {
            if (_pageAccueil == null) return;
            if (afficher)
            {
                RemplirAccueil();
                _pageAccueil.AppliquerTheme(ThemeManager.Courant);
                _pageAccueil.Visible = true;
                _pageAccueil.BringToFront();
                _pageAccueil.Focus();
            }
            else if (_pageAccueil.Visible)
            {
                _pageAccueil.Visible = false;
                editeur.Focus();
            }
        }

        private void ActionAccueil(string action)
        {
            AfficherAccueil(false);
            switch (action)
            {
                case "nouveau": nouveauFichierToolStripMenuItem_Click(this, EventArgs.Empty); break;
                case "projet": OuvrirNouveauProjet(); break;
                case "ouvrir": DemanderOuverture(); break;
                case "memo": grammaireToolStripMenuItem_Click(this, EventArgs.Empty); break;
                case "manuel": Liens.OuvrirManuel(this); break;
                case "fermer": break;
                default:
                    if (action.StartsWith("recent:")) OuvrirFichier(action.Substring(7));
                    else if (action.StartsWith("exemple:"))
                    {
                        string titre = action.Substring(8);
                        string code = ExemplesIntegres.Trouver(titre);
                        if (code != null) OuvrirExemple(titre, code);
                    }
                    break;
            }
        }

        // ══════════════════════════════════════════════════════════════════
        // Mode présentation
        // ══════════════════════════════════════════════════════════════════

        private sealed class EtatAvantPresentation
        {
            public FormWindowState Fenetre;
            public FormBorderStyle Bordure;
            public Rectangle Limites;
            public bool LateralMasque, TraductionMasquee, MenuVisible;
            public int Zoom;
            public float ZoomConsole;
        }

        private EtatAvantPresentation _avantPresentation;
        private bool EnPresentation => _avantPresentation != null;

        /// <summary>F11 : plein écran, panneaux secondaires masqués, texte agrandi (pour projeter en classe). Échap ou F11 pour revenir.</summary>
        private void BasculerPresentation()
        {
            SuspendLayout();
            try
            {
                if (!EnPresentation)
                {
                    _avantPresentation = new EtatAvantPresentation
                    {
                        Fenetre = WindowState, Bordure = FormBorderStyle, Limites = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds,
                        LateralMasque = splitPrincipal.Panel1Collapsed, TraductionMasquee = splitEditeur.Panel2Collapsed,
                        MenuVisible = menuPrincipal.Visible, Zoom = editeur.Zoom, ZoomConsole = consoleExecution.Sortie.ZoomFactor
                    };
                    splitPrincipal.Panel1Collapsed = true;
                    splitEditeur.Panel2Collapsed = true;
                    menuPrincipal.Visible = false;
                    WindowState = FormWindowState.Normal;
                    FormBorderStyle = FormBorderStyle.None;
                    WindowState = FormWindowState.Maximized;
                    editeur.Zoom = Math.Max(editeur.Zoom, 7);
                    consoleExecution.Sortie.ZoomFactor = 1.5f;
                    Notifier(L("presentation.on"));
                }
                else
                {
                    var a = _avantPresentation;
                    _avantPresentation = null;
                    WindowState = FormWindowState.Normal;
                    FormBorderStyle = a.Bordure;
                    Bounds = a.Limites;
                    WindowState = a.Fenetre;
                    splitPrincipal.Panel1Collapsed = a.LateralMasque;
                    splitEditeur.Panel2Collapsed = a.TraductionMasquee;
                    menuPrincipal.Visible = a.MenuVisible;
                    editeur.Zoom = a.Zoom;
                    consoleExecution.Sortie.ZoomFactor = a.ZoomConsole;
                    Notifier(L("presentation.off"));
                }
            }
            finally { ResumeLayout(true); }
            _menuPresentation.Checked = EnPresentation;
            MajBarreTitre();   // version 5.1 : barre de titre masquée en plein écran
            MettreAJourCochesPanneaux();
            editeur.Focus();
        }

        // ══════════════════════════════════════════════════════════════════
        // Mises à jour
        // ══════════════════════════════════════════════════════════════════

        private string _installateurAuDemarrage;

        /// <summary>Vérification discrète, au plus une fois par jour, quelques secondes après le démarrage.</summary>
        private void PlanifierVerificationMiseAJour()
        {
            if (!_prefs.VerifierMisesAJour) return;
            if (_prefs.DerniereVerificationMaj.HasValue && (DateTime.Now - _prefs.DerniereVerificationMaj.Value).TotalHours < 20) return;
            var minuterie = new Timer { Interval = 5000 };
            minuterie.Tick += async (s, e) =>
            {
                minuterie.Stop();
                minuterie.Dispose();
                await VerifierMiseAJourAsync(manuelle: false);
            };
            minuterie.Start();
        }

        private bool _verificationEnCours;

        private async Task VerifierMiseAJourAsync(bool manuelle)
        {
            if (_verificationEnCours) return;
            _verificationEnCours = true;
            try
            {
                if (manuelle) Notifier(L("maj.recherche"));
                MiseAJour.Publication p;
                try { p = await MiseAJour.ChercherAsync(); }
                catch (Exception ex)
                {
                    Journal.Avertir("Recherche de mise à jour", ex);
                    if (manuelle)
                        MessageBox.Show(this, L("maj.erreur") + "\n\n" + ex.Message, L("maj.titre"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                if (IsDisposed) return;
                _prefs.DerniereVerificationMaj = DateTime.Now;

                if (!p.EstPlusRecente)
                {
                    _lblMiseAJour.Visible = false;
                    if (manuelle)
                        MessageBox.Show(this, string.Format(L("maj.aJour"), MiseAJour.Afficher(MiseAJour.VersionActuelle)), L("maj.titre"),
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                string version = MiseAJour.Afficher(p.Version);
                if (!manuelle && string.Equals(_prefs.VersionIgnoree, version, StringComparison.OrdinalIgnoreCase)) return;
                _lblMiseAJour.Text = "⬆ " + Libelles.Tr($"Mettre à jour ({version})", $"Update ({version})");
                _lblMiseAJour.Visible = true;
                if (!manuelle) { Notifier(string.Format(L("maj.disponible"), version)); return; }   // discret : l'étiquette suffit

                using var f = new FenetreMiseAJour(p);
                f.ShowDialog(this);
                if (f.Ignorer) { _prefs.VersionIgnoree = version; _lblMiseAJour.Visible = false; }
                if (f.CheminInstallateur != null)
                {
                    _installateurAuDemarrage = f.CheminInstallateur;
                    Close();   // la fermeture propose d'enregistrer ; l'installateur est lancé à la fin de FormClosing
                    if (!IsDisposed && Visible) _installateurAuDemarrage = null;   // fermeture annulée
                }
            }
            finally { _verificationEnCours = false; }
        }

        /// <summary>Fin de la fermeture : lance l'installateur téléchargé, s'il y en a un.</summary>
        private void LancerInstallateurEnAttente()
        {
            if (string.IsNullOrEmpty(_installateurAuDemarrage) || !File.Exists(_installateurAuDemarrage)) return;
            try { MiseAJour.LancerInstallateur(_installateurAuDemarrage); }
            catch (Exception ex) { Journal.Avertir("Lancement de l'installateur", ex); }
        }
    }
}

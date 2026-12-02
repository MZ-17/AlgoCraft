using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using ScintillaNET;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Version 5.1 — une fenêtre plus épurée, dans l'esprit de VS Code :
    ///  • barre d'activité à gauche : Explorateur, Recherche, Insertion rapide, Exercices, Paramètres ;
    ///  • Explorateur : Éditeurs ouverts, arborescence du dossier (icônes .agc / .agcexo), Structure ;
    ///  • Recherche dans tous les fichiers (ouverts et du dossier) ;
    ///  • boutons Exécuter / Pas-à-pas / Arrêter / Scinder en haut à droite de l'éditeur, barre d'outils masquée ;
    ///  • fil d'Ariane, éditeur scindé (Ctrl+\), onglets glissables ;
    ///  • page Paramètres (Ctrl+,), choix du thème dans une fenêtre, notifications discrètes ;
    ///  • panneau du bas agrandissable, aide dans la console vide, mode Zen (Ctrl+Alt+Z).
    /// </summary>
    public partial class MainForm
    {
        private BarreActivite _barreActivite;
        private FilAriane _filAriane;
        private EnTetePanneau _enTeteDossier, _enTeteRecherche;
        private TreeView _arbreDossier;
        private readonly ImageList _imagesArbre = new ImageList { ColorDepth = ColorDepth.Depth32Bit };
        private string _racineDossier;
        private Panel _vueRecherche;
        private TextBox _txtRecherche;
        private CheckBox _chkCasse;
        private ListBox _resultatsRecherche;
        private Label _resumeRecherche;
        private readonly Timer _minuterieRecherche = new Timer { Interval = 300 };
        private EditeurCode _editeurSecondaire;
        private Splitter _separateurEditeurs;
        private BoutonIcone _btnExecEditeur, _btnPasEditeur, _btnArretEditeur, _btnScinder, _btnAgrandirBas;
        private ToolStripMenuItem _menuBarreOutils, _menuFilAriane, _menuScinder, _menuZen, _menuParametres, _menuChoisirTheme,
                                  _menuThemeAcClair, _menuThemeAcSombre, _menuOuvrirDossier, _menuEnseignant, _menuEditeurExercice, _menuTableauBord;
        private Label _aideConsole;
        private int _derniereLigneAriane = -1;
        private string _dernierFichierAriane;
        private bool _basAgrandi;
        private int _distanceBasAvant;

        private sealed class ResultatRecherche
        {
            public string Fichier, Chemin, Texte;
            public int Ligne, Colonne;
            public bool EstTitre;
            public int Nombre;
        }

        private bool VueExplorateur => _prefs.VueLaterale != "recherche" && _prefs.VueLaterale != "insertion";

        /// <summary>Appelé à la fin de InitialiserVersion5.</summary>
        private void InitialiserVersion51()
        {
            try { InitialiserBarreTitre(); } catch (Exception ex) { Journal.Avertir("Barre de titre", ex); }
            try { InitialiserBarreActivite(); } catch (Exception ex) { Journal.Avertir("Barre d'activité", ex); }
            try { InitialiserDossier(); } catch (Exception ex) { Journal.Avertir("Explorateur de dossier", ex); }
            try { InitialiserRecherche(); } catch (Exception ex) { Journal.Avertir("Recherche dans les fichiers", ex); }
            try { InitialiserActionsEditeur(); } catch (Exception ex) { Journal.Avertir("Actions de l'éditeur", ex); }
            try { InitialiserFilAriane(); } catch (Exception ex) { Journal.Avertir("Fil d'Ariane", ex); }
            try { InitialiserPanneauBas51(); } catch (Exception ex) { Journal.Avertir("Panneau du bas", ex); }
            try { InitialiserMenus51(); } catch (Exception ex) { Journal.Avertir("Menus 5.1", ex); }

            ongletsFichiers.Reordonnables = true;
            barreOutils.Visible = _prefs.BarreOutilsVisible;
            OrdonnerBarreLaterale();
            AfficherVue(_prefs.VueLaterale ?? "explorateur", false);
            ThemeManager.ThemeChanged += AppliquerTheme51;
            AppliquerTheme51();
            AppliquerLangue51();
            Application.Idle += (s, e) => MajEtatActionsEditeur();
            pnlEditeur.Resize += (s, e) => CentrerZen();
        }

        // ══════════════════════════════════════════════════════════════════
        // Barre d'activité et vues de la barre latérale
        // ══════════════════════════════════════════════════════════════════

        private void InitialiserBarreActivite()
        {
            _barreActivite = new BarreActivite { Width = D(48) };
            _barreActivite.Ajouter("explorateur", Icones.Explorateur);
            _barreActivite.Ajouter("recherche", Icones.Rechercher);
            _barreActivite.Ajouter("insertion", Icones.Insertion);
            _barreActivite.Ajouter("exercices", Icones.Exercice, estVue: false);
            _barreActivite.Ajouter("enseignant", Icones.Personnes, estVue: false);
            _barreActivite.Ajouter("theme", Icones.Palette, enBas: true, estVue: false);
            _barreActivite.Ajouter("parametres", Icones.Parametres, enBas: true, estVue: false);
            _barreActivite.ElementClique += el =>
            {
                switch (el.Cle)
                {
                    case "exercices": OuvrirExercice(null); return;
                    case "enseignant": MenuEnseignant(el); return;
                    case "parametres": OuvrirParametres(); return;
                    case "theme": ChoisirTheme(); return;
                }
                // Clic sur la vue déjà affichée : replie / rouvre la barre latérale (comme VS Code)
                if (el.Cle == _prefs.VueLaterale && !splitPrincipal.Panel1Collapsed) { splitPrincipal.Panel1Collapsed = true; _lateralReplieAuto = false; }
                else AfficherVue(el.Cle, true);
                MettreAJourCochesPanneaux();
                _barreActivite.Actif = splitPrincipal.Panel1Collapsed ? null : _prefs.VueLaterale;
            };
            Controls.Add(_barreActivite);
            // Ancrée entre les barres (menu, outils, état) et la zone principale
            Controls.SetChildIndex(_barreActivite, Controls.GetChildIndex(splitPrincipal) + 1);
        }

        /// <summary>Affiche une vue de la barre latérale : explorateur, recherche ou insertion rapide.</summary>
        private void AfficherVue(string vue, bool focus)
        {
            if (vue != "recherche" && vue != "insertion") vue = "explorateur";
            _prefs.VueLaterale = vue;
            if (splitPrincipal.Panel1Collapsed) { splitPrincipal.Panel1Collapsed = false; _lateralReplieAuto = false; }
            pnlLateral.SuspendLayout();
            MajVisibiliteVues();
            pnlLateral.ResumeLayout(true);
            RepartirSections();
            if (_barreActivite != null) _barreActivite.Actif = vue;
            if (focus && vue == "recherche") { _txtRecherche?.Focus(); _txtRecherche?.SelectAll(); }
        }

        private void MajVisibiliteVues()
        {
            bool exp = VueExplorateur, rec = _prefs.VueLaterale == "recherche", ins = _prefs.VueLaterale == "insertion";
            enTeteExplorateur.Visible = exp;
            lstFichiers.Visible = exp && !enTeteExplorateur.Replie;
            if (_enTeteDossier != null) { _enTeteDossier.Visible = exp; _arbreDossier.Visible = exp && !_enTeteDossier.Replie; }
            if (_enTeteStructure != null) { _enTeteStructure.Visible = exp; _listeStructure.Visible = exp; }
            separateurLateral.Visible = false;
            pnlPalette.Visible = ins;
            if (_vueRecherche != null) _vueRecherche.Visible = rec;
        }

        /// <summary>Ordre vertical des sections (haut → bas) : le dernier placé à l'index 0 s'ancre en dernier.</summary>
        private void OrdonnerBarreLaterale()
        {
            var ordre = new List<Control> { enTeteExplorateur, lstFichiers };
            if (_enTeteDossier != null) { ordre.Add(_enTeteDossier); ordre.Add(_arbreDossier); }
            if (_enTeteStructure != null) { ordre.Add(_enTeteStructure); ordre.Add(_listeStructure); }
            ordre.Add(separateurLateral);
            if (_vueRecherche != null) ordre.Add(_vueRecherche);
            ordre.Add(pnlPalette);
            foreach (var c in ordre) if (c.Parent == pnlLateral) pnlLateral.Controls.SetChildIndex(c, 0);
        }

        // ══════════════════════════════════════════════════════════════════
        // Explorateur : arborescence du dossier
        // ══════════════════════════════════════════════════════════════════

        private void InitialiserDossier()
        {
            _enTeteDossier = new EnTetePanneau { Dock = DockStyle.Top, Height = D(32), Repliable = true, TraitHaut = true, ActionsAuSurvol = true };
            _enTeteDossier.AjouterAction(Icones.NouveauDossierFichier, Libelles.Tr("Nouveau fichier dans le dossier", "New file in the folder"), (s, e) => NouveauFichierDansDossier(), bulles);
            _enTeteDossier.AjouterAction(Icones.Dossier, Libelles.Tr("Ouvrir un dossier…", "Open folder…"), (s, e) => ChoisirDossier(), bulles);
            _enTeteDossier.AjouterAction(Icones.Actualiser, Libelles.Tr("Actualiser", "Refresh"), (s, e) => ChargerArbre(), bulles);
            _arbreDossier = new TreeView
            {
                Dock = DockStyle.Top, BorderStyle = System.Windows.Forms.BorderStyle.None, ShowLines = false, ShowRootLines = true, FullRowSelect = true,
                HotTracking = true, ShowNodeToolTips = true, Indent = D(14), ItemHeight = D(24), HideSelection = false, ImageList = _imagesArbre
            };
            _arbreDossier.BeforeExpand += (s, e) => RemplirNoeud(e.Node);
            _arbreDossier.AfterExpand += (s, e) => { if (e.Node.Tag is string) e.Node.ImageKey = e.Node.SelectedImageKey = "dossier-ouvert"; };
            _arbreDossier.AfterCollapse += (s, e) => { if (e.Node.Tag is string) e.Node.ImageKey = e.Node.SelectedImageKey = "dossier"; };
            _arbreDossier.NodeMouseClick += (s, e) => { if (e.Button == MouseButtons.Left && e.Node.Tag is FileInfo) OuvrirDepuisArbre(e.Node); };
            _arbreDossier.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter && _arbreDossier.SelectedNode?.Tag is FileInfo) { OuvrirDepuisArbre(_arbreDossier.SelectedNode); e.Handled = true; } };
            _enTeteDossier.ReplieChange += (s, e) => { _prefs.DossierReplie = _enTeteDossier.Replie; MajVisibiliteVues(); RepartirSections(); };
            pnlLateral.Controls.Add(_enTeteDossier);
            pnlLateral.Controls.Add(_arbreDossier);
            _enTeteDossier.Replie = _prefs.DossierReplie;
            _racineDossier = DossierInitial();
            ChargerArbre();
        }

        private string DossierInitial()
        {
            foreach (var d in new[] { _prefs.DossierExplorateur, CurrentProjectPath, string.IsNullOrEmpty(CheminActif) ? null : Path.GetDirectoryName(CheminActif) })
                if (!string.IsNullOrEmpty(d) && Directory.Exists(d)) return d;
            return null;
        }

        /// <summary>Suit le dossier du projet ou du fichier actif quand l'utilisateur n'a pas choisi de dossier.</summary>
        private void ActualiserRacineDossier()
        {
            if (_arbreDossier == null) return;
            if (!string.IsNullOrEmpty(_prefs.DossierExplorateur) && Directory.Exists(_prefs.DossierExplorateur)) return;
            string d = DossierInitial();
            if (!string.Equals(d, _racineDossier, StringComparison.OrdinalIgnoreCase)) { _racineDossier = d; ChargerArbre(); }
        }

        private void ChoisirDossier()
        {
            using var fbd = new FolderBrowserDialog { Description = Libelles.Tr("Dossier à afficher dans l'explorateur", "Folder to show in the explorer"), UseDescriptionForTitle = true };
            if (!string.IsNullOrEmpty(_racineDossier)) fbd.SelectedPath = _racineDossier;
            if (fbd.ShowDialog(this) != DialogResult.OK) return;
            _prefs.DossierExplorateur = _racineDossier = fbd.SelectedPath;
            _prefs.Enregistrer();
            ChargerArbre();
            AfficherVue("explorateur", false);
        }

        private void NouveauFichierDansDossier()
        {
            if (string.IsNullOrEmpty(_racineDossier)) { ChoisirDossier(); if (string.IsNullOrEmpty(_racineDossier)) return; }
            string dossier = _arbreDossier.SelectedNode?.Tag is string sd ? sd
                           : _arbreDossier.SelectedNode?.Tag is FileInfo fi ? fi.DirectoryName : _racineDossier;
            string nom = FenetreSaisie.Demander(this, Libelles.Tr("Nouveau fichier", "New file"),
                Libelles.Tr("Nom du nouvel algorithme :", "Name of the new algorithm:"), "Algorithme.agc");
            if (string.IsNullOrWhiteSpace(nom)) return;
            if (string.IsNullOrEmpty(Path.GetExtension(nom))) nom += ".agc";
            string chemin = Path.Combine(dossier, nom);
            try
            {
                if (File.Exists(chemin)) { Notification.Afficher(this, Libelles.Tr("Ce fichier existe déjà.", "This file already exists."), Notification.Genre.Avertissement); return; }
                string nomAlgo = Path.GetFileNameWithoutExtension(nom).Replace(' ', '_');
                File.WriteAllText(chemin, _estEnAnglais
                    ? $"Algorithm {nomAlgo}\r\n\r\nVariables\r\n\r\nBegin\r\n    \r\nEnd\r\n"
                    : $"Algorithme {nomAlgo}\r\n\r\nVariables\r\n\r\nDebut\r\n    \r\nFin\r\n");
                ChargerArbre();
                OuvrirFichier(chemin);
            }
            catch (Exception ex) { Journal.Signaler(this, Libelles.Tr("Création du fichier", "Creating the file"), ex); }
        }

        private static readonly HashSet<string> DossiersIgnores = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "bin", "obj", ".git", ".vs", "node_modules", ".vscode" };

        private void ChargerArbre()
        {
            if (_arbreDossier == null) return;
            _arbreDossier.BeginUpdate();
            _arbreDossier.Nodes.Clear();
            try
            {
                if (string.IsNullOrEmpty(_racineDossier) || !Directory.Exists(_racineDossier))
                {
                    _enTeteDossier.Titre = Libelles.Tr("Dossier", "Folder");
                    _arbreDossier.Nodes.Add(new TreeNode(Libelles.Tr("Aucun dossier ouvert — cliquez ici", "No folder open — click here")) { ImageKey = "info", SelectedImageKey = "info", Tag = "__ouvrir" });
                    _arbreDossier.NodeMouseDoubleClick -= OuvrirDossierDepuisNoeud;
                    _arbreDossier.NodeMouseDoubleClick += OuvrirDossierDepuisNoeud;
                }
                else
                {
                    _enTeteDossier.Titre = new DirectoryInfo(_racineDossier).Name;
                    var racine = new TreeNode { Tag = _racineDossier };
                    RemplirNoeud(racine, true);
                    foreach (TreeNode n in racine.Nodes.Cast<TreeNode>().ToList()) { racine.Nodes.Remove(n); _arbreDossier.Nodes.Add(n); }
                }
            }
            catch (Exception ex) { Journal.Avertir("Arborescence du dossier", ex); }
            finally { _arbreDossier.EndUpdate(); }
            RepartirSections();
        }

        private void OuvrirDossierDepuisNoeud(object sender, TreeNodeMouseClickEventArgs e)
        {
            if (e.Node.Tag as string == "__ouvrir") ChoisirDossier();
        }

        /// <summary>Remplit un dossier de l'arbre (à la demande, quand on le déplie).</summary>
        private void RemplirNoeud(TreeNode noeud, bool force = false)
        {
            if (noeud.Tag is not string dossier || dossier == "__ouvrir") return;
            bool fictif = noeud.Nodes.Count == 1 && noeud.Nodes[0].Tag == null;
            if (!force && !fictif) return;
            noeud.Nodes.Clear();
            try
            {
                var di = new DirectoryInfo(dossier);
                foreach (var sd in di.GetDirectories().Where(d => !DossiersIgnores.Contains(d.Name) && (d.Attributes & FileAttributes.Hidden) == 0).OrderBy(d => d.Name))
                {
                    var n = new TreeNode(sd.Name) { Tag = sd.FullName, ImageKey = "dossier", SelectedImageKey = "dossier" };
                    n.Nodes.Add(new TreeNode("…"));   // nœud fictif : le contenu est lu au dépliage
                    noeud.Nodes.Add(n);
                }
                foreach (var f in di.GetFiles().Where(f => (f.Attributes & FileAttributes.Hidden) == 0).OrderBy(f => f.Name))
                {
                    string ext = f.Extension.ToLowerInvariant();
                    string cle = ext == ".agc" ? "agc" : ext == ".agcexo" ? "agcexo" : "fichier";
                    noeud.Nodes.Add(new TreeNode(f.Name) { Tag = f, ImageKey = cle, SelectedImageKey = cle, ToolTipText = f.FullName });
                }
            }
            catch (Exception ex) { Journal.Avertir("Lecture du dossier", ex); }
        }

        private void OuvrirDepuisArbre(TreeNode n)
        {
            if (n.Tag is not FileInfo f) return;
            string ext = f.Extension.ToLowerInvariant();
            if (ext is ".agc" or ".agcexo" or ".agcproj" or ".algo") OuvrirFichier(f.FullName);
            else Liens.Ouvrir(f.FullName, this);
        }

        private void RemplirImagesArbre(Theme t)
        {
            int ti = D(16);
            _imagesArbre.Images.Clear();
            _imagesArbre.ImageSize = new Size(ti, ti);
            _imagesArbre.Images.Add("dossier", Icones.Image(Icones.Dossier, t.TexteSecondaire, ti));
            _imagesArbre.Images.Add("dossier-ouvert", Icones.Image(Icones.DossierOuvert, t.TexteSecondaire, ti));
            _imagesArbre.Images.Add("agc", IconesFichiers.Pour("x.agc", ti) ?? Icones.Image(Icones.Fichier, t.Accent, ti));
            _imagesArbre.Images.Add("agcexo", IconesFichiers.Pour("x.agcexo", ti) ?? Icones.Image(Icones.Exercice, t.Accent, ti));
            _imagesArbre.Images.Add("fichier", Icones.Image(Icones.Fichier, t.TexteSecondaire, ti));
            _imagesArbre.Images.Add("info", Icones.Image(Icones.Dossier, t.Accent, ti));
        }

        // ══════════════════════════════════════════════════════════════════
        // Recherche dans les fichiers
        // ══════════════════════════════════════════════════════════════════

        private void InitialiserRecherche()
        {
            _vueRecherche = new Panel { Dock = DockStyle.Fill, Visible = false };
            _enTeteRecherche = new EnTetePanneau { Dock = DockStyle.Top, Height = D(32) };
            var zone = new Panel { Dock = DockStyle.Top, Height = D(64), Padding = new Padding(D(10), D(4), D(10), D(4)) };
            _txtRecherche = new TextBox { Dock = DockStyle.Top, Font = new Font("Segoe UI", 10f) };
            _chkCasse = new CheckBox { Dock = DockStyle.Top, Height = D(26), Font = new Font("Segoe UI", 9f) };
            zone.Controls.Add(_chkCasse);
            zone.Controls.Add(_txtRecherche);
            _resumeRecherche = new Label { Dock = DockStyle.Top, Height = D(24), Padding = new Padding(D(12), 0, 0, 0), TextAlign = ContentAlignment.MiddleLeft, Tag = "secondaire", Font = new Font("Segoe UI", 8.75f) };
            _resultatsRecherche = new ListBox
            {
                Dock = DockStyle.Fill, BorderStyle = System.Windows.Forms.BorderStyle.None, DrawMode = DrawMode.OwnerDrawFixed, IntegralHeight = false,
                ItemHeight = Math.Min(255, D(24))
            };
            _resultatsRecherche.DrawItem += DessinerResultat;
            _resultatsRecherche.MouseClick += (s, e) => AllerAuResultat(_resultatsRecherche.IndexFromPoint(e.Location));
            _resultatsRecherche.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) AllerAuResultat(_resultatsRecherche.SelectedIndex); };
            _vueRecherche.Controls.Add(_resultatsRecherche);
            _vueRecherche.Controls.Add(_resumeRecherche);
            _vueRecherche.Controls.Add(zone);
            _vueRecherche.Controls.Add(_enTeteRecherche);
            _txtRecherche.TextChanged += (s, e) => { _minuterieRecherche.Stop(); _minuterieRecherche.Start(); };
            _txtRecherche.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter) { _minuterieRecherche.Stop(); Rechercher(); e.SuppressKeyPress = true; }
                else if (e.KeyCode == Keys.Down && _resultatsRecherche.Items.Count > 0) { _resultatsRecherche.Focus(); _resultatsRecherche.SelectedIndex = Math.Min(1, _resultatsRecherche.Items.Count - 1); e.Handled = true; }
            };
            _chkCasse.CheckedChanged += (s, e) => Rechercher();
            _minuterieRecherche.Tick += (s, e) => { _minuterieRecherche.Stop(); Rechercher(); };
            pnlLateral.Controls.Add(_vueRecherche);
        }

        private void Rechercher()
        {
            _resultatsRecherche.BeginUpdate();
            _resultatsRecherche.Items.Clear();
            string q = _txtRecherche.Text;
            int occurrences = 0, fichiers = 0;
            if (q.Length >= 1)
            {
                SauverTexteActif();
                var comparaison = _chkCasse.Checked ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
                var sources = new List<(string nom, string chemin, string texte)>();
                var vus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var kv in _fichiersProjet)
                {
                    _cheminsFichiers.TryGetValue(kv.Key, out var ch);
                    sources.Add((kv.Key, ch, kv.Value ?? ""));
                    if (!string.IsNullOrEmpty(ch)) vus.Add(ch);
                }
                if (!string.IsNullOrEmpty(_racineDossier) && Directory.Exists(_racineDossier))
                {
                    try
                    {
                        foreach (var f in Directory.EnumerateFiles(_racineDossier, "*.agc", SearchOption.AllDirectories).Take(500))
                        {
                            if (vus.Contains(f) || f.Split(Path.DirectorySeparatorChar).Any(p => DossiersIgnores.Contains(p))) continue;
                            var info = new FileInfo(f);
                            if (info.Length > 2_000_000) continue;
                            sources.Add((Path.GetRelativePath(_racineDossier, f), f, File.ReadAllText(f)));
                        }
                    }
                    catch (Exception ex) { Journal.Avertir("Recherche dans le dossier", ex); }
                }
                foreach (var (nom, chemin, texte) in sources)
                {
                    var lignes = texte.Split('\n');
                    var trouves = new List<ResultatRecherche>();
                    for (int i = 0; i < lignes.Length && trouves.Count < 200; i++)
                    {
                        int col = lignes[i].IndexOf(q, comparaison);
                        if (col >= 0) trouves.Add(new ResultatRecherche { Fichier = nom, Chemin = chemin, Ligne = i + 1, Colonne = col + 1, Texte = lignes[i].TrimEnd('\r').Trim() });
                    }
                    if (trouves.Count == 0) continue;
                    fichiers++; occurrences += trouves.Count;
                    _resultatsRecherche.Items.Add(new ResultatRecherche { EstTitre = true, Fichier = nom, Chemin = chemin, Nombre = trouves.Count });
                    foreach (var r in trouves) _resultatsRecherche.Items.Add(r);
                }
            }
            _resultatsRecherche.EndUpdate();
            _resumeRecherche.Text = q.Length == 0 ? ""
                : occurrences == 0 ? Libelles.Tr("Aucun résultat.", "No results.")
                : Libelles.Tr($"{occurrences} résultat(s) dans {fichiers} fichier(s)", $"{occurrences} result(s) in {fichiers} file(s)");
        }

        private void DessinerResultat(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || _resultatsRecherche.Items[e.Index] is not ResultatRecherche r) return;
            var t = ThemeManager.Courant;
            var g = e.Graphics;
            bool choisi = (e.State & DrawItemState.Selected) != 0;
            using (var b = new SolidBrush(choisi ? t.FondSelection : t.FondPanneau)) g.FillRectangle(b, e.Bounds);
            int x = e.Bounds.X + D(8), ti = D(16);
            if (r.EstTitre)
            {
                var ic = IconesFichiers.Pour(r.Fichier, ti) ?? Icones.Image(Icones.Fichier, t.TexteSecondaire, ti);
                g.DrawImage(ic, x, e.Bounds.Y + (e.Bounds.Height - ti) / 2, ti, ti);
                x += ti + D(6);
                string badge = r.Nombre.ToString();
                var tb = TextRenderer.MeasureText(badge, Font);
                TextRenderer.DrawText(g, r.Fichier, new Font(Font, FontStyle.Bold), new Rectangle(x, e.Bounds.Y, e.Bounds.Right - x - tb.Width - D(16), e.Bounds.Height), t.Texte,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, badge, Font, new Rectangle(e.Bounds.Right - tb.Width - D(10), e.Bounds.Y, tb.Width, e.Bounds.Height), t.TexteSecondaire, TextFormatFlags.VerticalCenter);
            }
            else
            {
                x += D(22);
                string num = r.Ligne + "  ";
                var tn = TextRenderer.MeasureText(num, Font);
                TextRenderer.DrawText(g, num, Font, new Rectangle(x, e.Bounds.Y, tn.Width, e.Bounds.Height), t.TexteSecondaire, TextFormatFlags.VerticalCenter);
                TextRenderer.DrawText(g, r.Texte, Font, new Rectangle(x + tn.Width, e.Bounds.Y, e.Bounds.Right - x - tn.Width - D(6), e.Bounds.Height), t.Texte,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            }
        }

        private void AllerAuResultat(int index)
        {
            if (index < 0 || index >= _resultatsRecherche.Items.Count || _resultatsRecherche.Items[index] is not ResultatRecherche r) return;
            if (_fichiersProjet.ContainsKey(r.Fichier)) { if (r.Fichier != _fichierActif) ChargerFichier(r.Fichier); }
            else if (!string.IsNullOrEmpty(r.Chemin)) OuvrirFichier(r.Chemin);
            else return;
            if (!r.EstTitre) { editeur.AllerA(r.Ligne, r.Colonne); editeur.Focus(); }
        }

        // ══════════════════════════════════════════════════════════════════
        // Actions de l'éditeur (haut à droite) et éditeur scindé
        // ══════════════════════════════════════════════════════════════════

        private void InitialiserActionsEditeur()
        {
            BoutonIcone Bouton(string glyphe, EventHandler action)
            {
                var b = new BoutonIcone { Glyphe = glyphe, Margin = new Padding(0, 0, D(2), 0) };
                b.Click += action;
                ongletsFichiers.ZoneActions.Controls.Add(b);
                return b;
            }
            _btnExecEditeur = Bouton(Icones.Executer, (s, e) => executerToolStripMenuItem.PerformClick());
            _btnPasEditeur = Bouton(Icones.PasAPas, (s, e) => pasAPasToolStripMenuItem.PerformClick());
            _btnArretEditeur = Bouton(Icones.Arreter, (s, e) => arreterToolStripMenuItem.PerformClick());
            _btnScinder = Bouton(Icones.Scinder, (s, e) => BasculerScission());
            ongletsFichiers.OngletsReordonnes += (s, e) => ReordonnerFichiersSelonOnglets();
        }

        /// <summary>Après un glisser-déposer d'onglet : la liste « Éditeurs ouverts » suit le même ordre.</summary>
        private void ReordonnerFichiersSelonOnglets()
        {
            var ordre = ongletsFichiers.Onglets.Select(o => _ongletsVersFichiers.TryGetValue(o, out var n) ? n : null).Where(n => n != null && _fichiersProjet.ContainsKey(n)).ToList();
            if (ordre.Count != _fichiersProjet.Count) return;
            var copie = ordre.Select(n => new KeyValuePair<string, string>(n, _fichiersProjet[n])).ToList();
            _fichiersProjet.Clear();
            foreach (var kv in copie) _fichiersProjet[kv.Key] = kv.Value;
            MettreAJourAffichageFichiers();
        }

        private bool _majActions;
        private void MajEtatActionsEditeur()
        {
            if (_majActions || _btnArretEditeur == null || IsDisposed) return;
            _majActions = true;
            try
            {
                if (_btnArretEditeur.Enabled != arreterToolStripMenuItem.Enabled) _btnArretEditeur.Enabled = arreterToolStripMenuItem.Enabled;
                if (_btnExecEditeur.Enabled != executerToolStripMenuItem.Enabled) _btnExecEditeur.Enabled = executerToolStripMenuItem.Enabled;
                _btnScinder.Coche = _editeurSecondaire != null;
            }
            finally { _majActions = false; }
        }

        /// <summary>Ctrl+\ : seconde vue du même fichier à droite (même document : ce qu'on tape d'un côté apparaît de l'autre).</summary>
        private void BasculerScission()
        {
            try
            {
                pnlEditeur.SuspendLayout();
                if (_editeurSecondaire == null)
                {
                    _editeurSecondaire = new EditeurCode { Dock = DockStyle.Right, Width = Math.Max(D(240), pnlEditeur.Width / 2) };
                    _separateurEditeurs = new Splitter { Dock = DockStyle.Right, Width = D(4), MinSize = D(200), MinExtra = D(240) };
                    pnlEditeur.Controls.Add(_editeurSecondaire);
                    pnlEditeur.Controls.Add(_separateurEditeurs);
                    // Ordre d'ancrage : onglets, fil d'Ariane, éditeur de droite, séparateur, minimap, éditeur principal
                    int i = _minimap != null ? pnlEditeur.Controls.GetChildIndex(_minimap) : pnlEditeur.Controls.GetChildIndex(editeur);
                    pnlEditeur.Controls.SetChildIndex(_separateurEditeurs, i + 1);
                    pnlEditeur.Controls.SetChildIndex(_editeurSecondaire, i + 2);
                    _editeurSecondaire.Document = editeur.Document;
                    _editeurSecondaire.Anglais = editeur.Anglais;
                    ThemeManager.Appliquer(_editeurSecondaire);
                    _separateurEditeurs.BackColor = ThemeManager.Courant.Bordure;
                    _editeurSecondaire.Zoom = editeur.Zoom;
                    _editeurSecondaire.Focus();
                }
                else
                {
                    var e = _editeurSecondaire;
                    _editeurSecondaire = null;
                    pnlEditeur.Controls.Remove(_separateurEditeurs);
                    pnlEditeur.Controls.Remove(e);
                    _separateurEditeurs.Dispose();
                    e.Document = Document.Empty;
                    e.Dispose();
                    editeur.Focus();
                }
            }
            catch (Exception ex) { Journal.Signaler(this, Libelles.Tr("Scinder l'éditeur", "Split editor"), ex); }
            finally { pnlEditeur.ResumeLayout(true); }
            if (_menuScinder != null) _menuScinder.Checked = _editeurSecondaire != null;
        }

        // ══════════════════════════════════════════════════════════════════
        // Fil d'Ariane
        // ══════════════════════════════════════════════════════════════════

        private void InitialiserFilAriane()
        {
            _filAriane = new FilAriane { Height = D(22), Visible = _prefs.FilArianeVisible };
            pnlEditeur.Controls.Add(_filAriane);
            pnlEditeur.Controls.SetChildIndex(_filAriane, pnlEditeur.Controls.GetChildIndex(ongletsFichiers));
            _filAriane.SymbolesDemandes += zone =>
            {
                var menu = new ContextMenuStrip { ShowImageMargin = true };
                foreach (var el in _listeStructure.Items.OfType<ElementStructure>().Where(x => x.Ligne > 0))
                {
                    var item = new ToolStripMenuItem(el.Texte) { Image = Icones.Image(el.Glyphe, el.Couleur?.Invoke(ThemeManager.Courant) ?? ThemeManager.Courant.Accent, 16) };
                    int ligne = el.Ligne;
                    item.Click += (s, e) => { editeur.AllerA(ligne, 1); editeur.Focus(); };
                    menu.Items.Add(item);
                }
                if (menu.Items.Count == 0) { menu.Dispose(); return; }
                ThemeManager.Appliquer(menu);
                menu.Closed += (s, e) => BeginInvoke(new Action(menu.Dispose));
                menu.Show(_filAriane, new Point(zone.X, _filAriane.Height));
            };
            editeur.UpdateUI += (s, e) => MajFilAriane(false);
        }

        private void MajFilAriane(bool force)
        {
            if (_filAriane == null || !_filAriane.Visible) return;
            int ligne = editeur.CurrentLine + 1;
            if (!force && ligne == _derniereLigneAriane && _fichierActif == _dernierFichierAriane) return;
            _derniereLigneAriane = ligne; _dernierFichierAriane = _fichierActif;
            var el = _listeStructure.Items.OfType<ElementStructure>().Where(x => x.Ligne > 0 && x.Ligne <= ligne).OrderByDescending(x => x.Ligne).FirstOrDefault();
            _filAriane.Definir(_fichierActif ?? "", IconesFichiers.Pour(_fichierActif, D(14)), el?.Texte);
        }

        // ══════════════════════════════════════════════════════════════════
        // Panneau du bas : agrandir, aide dans la console vide
        // ══════════════════════════════════════════════════════════════════

        private void InitialiserPanneauBas51()
        {
            _btnAgrandirBas = new BoutonIcone { Glyphe = Icones.ChevronHaut };
            _btnAgrandirBas.Click += (s, e) => BasculerAgrandissementBas();
            ongletsBas.ZoneActions.Controls.Add(_btnAgrandirBas);
            if (_btnMasquerBas != null) ongletsBas.ZoneActions.Controls.SetChildIndex(_btnAgrandirBas, ongletsBas.ZoneActions.Controls.GetChildIndex(_btnMasquerBas));

            _aideConsole = new Label { AutoSize = false, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 10f), Cursor = Cursors.Hand };
            _aideConsole.Click += (s, e) => executerToolStripMenuItem.PerformClick();
            consoleExecution.Sortie.Controls.Add(_aideConsole);
            consoleExecution.Sortie.TextChanged += (s, e) => MajAideConsole();
            MajAideConsole();
        }

        private void MajAideConsole()
        {
            if (_aideConsole == null) return;
            _aideConsole.Visible = consoleExecution.Sortie.TextLength == 0;
        }

        private void BasculerAgrandissementBas()
        {
            try
            {
                if (splitVertical.Panel2Collapsed) AfficherPanneauBas(true);
                if (!_basAgrandi) { _distanceBasAvant = splitVertical.SplitterDistance; splitVertical.SplitterDistance = splitVertical.Panel1MinSize; }
                else splitVertical.SplitterDistance = Math.Max(splitVertical.Panel1MinSize, _distanceBasAvant);
                _basAgrandi = !_basAgrandi;
            }
            catch (Exception ex) { Journal.Avertir("Agrandir le panneau", ex); }
            _btnAgrandirBas.Glyphe = _basAgrandi ? Icones.ChevronBas : Icones.ChevronHaut;
            bulles.SetToolTip(_btnAgrandirBas, _basAgrandi ? Libelles.Tr("Rétablir la taille du panneau", "Restore panel size") : Libelles.Tr("Agrandir le panneau", "Maximize panel"));
        }

        // ══════════════════════════════════════════════════════════════════
        // Menus, thème, paramètres, mode Zen
        // ══════════════════════════════════════════════════════════════════

        private void InitialiserMenus51()
        {
            // Affichage › Thème : choix dans une fenêtre, plus les deux thèmes AlgoCraft
            _menuChoisirTheme = Item("choisirThemeToolStripMenuItem", Icones.Palette, null, (s, e) => ChoisirTheme());
            _menuThemeAcClair = new ToolStripMenuItem { Name = "themeAcClairToolStripMenuItem" };
            _menuThemeAcClair.Click += (s, e) => ThemeManager.AppliquerTheme(Theme.AlgoCraftClair);
            _menuThemeAcSombre = new ToolStripMenuItem { Name = "themeAcSombreToolStripMenuItem" };
            _menuThemeAcSombre.Click += (s, e) => ThemeManager.AppliquerTheme(Theme.AlgoCraftSombre);
            activerLeModeSombreToolStripMenuItem.DropDownItems.Insert(0, _menuChoisirTheme);
            activerLeModeSombreToolStripMenuItem.DropDownItems.Insert(1, new ToolStripSeparator());
            activerLeModeSombreToolStripMenuItem.DropDownItems.Insert(2, _menuThemeAcClair);
            activerLeModeSombreToolStripMenuItem.DropDownItems.Insert(3, _menuThemeAcSombre);

            // Affichage
            _menuBarreOutils = Item("barreOutilsToolStripMenuItem", null, null, (s, e) =>
            {
                _prefs.BarreOutilsVisible = !_prefs.BarreOutilsVisible;
                barreOutils.Visible = _prefs.BarreOutilsVisible;
                _menuBarreOutils.Checked = _prefs.BarreOutilsVisible;
                _prefs.Enregistrer();
            });
            _menuBarreOutils.Checked = _prefs.BarreOutilsVisible;
            _menuFilAriane = Item("filArianeToolStripMenuItem", null, null, (s, e) =>
            {
                _prefs.FilArianeVisible = !_prefs.FilArianeVisible;
                if (_filAriane != null) _filAriane.Visible = _prefs.FilArianeVisible;
                _menuFilAriane.Checked = _prefs.FilArianeVisible;
                MajFilAriane(true);
                _prefs.Enregistrer();
            });
            _menuFilAriane.Checked = _prefs.FilArianeVisible;
            _menuScinder = Item("scinderToolStripMenuItem", Icones.Scinder, "Ctrl+\\", (s, e) => BasculerScission());
            _menuZen = Item("zenToolStripMenuItem", Icones.PleinEcran, "Ctrl+Alt+Z", (s, e) => BasculerZen(), Keys.Control | Keys.Alt | Keys.Z);
            Inserer(affichageToolStripMenuItem, _menuMinimap ?? _menuPresentation, _menuBarreOutils, _menuFilAriane, _menuScinder, _menuZen);

            // Fichier › Ouvrir un dossier…, Paramètres
            _menuOuvrirDossier = Item("ouvrirDossierToolStripMenuItem", Icones.Dossier, null, (s, e) => ChoisirDossier());
            Inserer(fichierToolStripMenuItem, fichiersRecentsToolStripMenuItem, _menuOuvrirDossier);
            // Fichier › Enseignant : éditeur d'exercices et tableau de bord de la classe
            _menuEnseignant = new ToolStripMenuItem { Name = "enseignantToolStripMenuItem", Tag = Icones.Personnes };
            _menuEditeurExercice = Item("editeurExerciceToolStripMenuItem", Icones.Exercice, null, (s, e) => OuvrirEditeurExercice());
            _menuTableauBord = Item("tableauBordToolStripMenuItem", Icones.Tableaux, null, (s, e) => OuvrirTableauDeBord());
            _menuEnseignant.DropDownItems.Add(_menuEditeurExercice);
            _menuEnseignant.DropDownItems.Add(_menuTableauBord);
            Inserer(fichierToolStripMenuItem, _menuExercices, _menuEnseignant);
            _menuParametres = Item("parametresToolStripMenuItem", Icones.Parametres, "Ctrl+,", (s, e) => OuvrirParametres());
            Inserer(fichierToolStripMenuItem, _menuExercices, new ToolStripSeparator(), _menuParametres);

            ThemeManager.Appliquer(menuPrincipal);
        }

        /// <summary>Bouton Thème (barre d'outils, barre d'activité), Affichage › Thème › Choisir le thème… : fenêtre de choix.</summary>
        private void ChoisirTheme()
        {
            using var f = new FenetreTheme();
            f.ShowDialog(this);
            Notifier(string.Format(L("msg.theme"), FenetreTheme.NomAffiche(ThemeManager.Courant)));
        }

        private void OuvrirParametres()
        {
            ToolStripMenuItem M(string nom) => menuPrincipal.Items.Find(nom, true).OfType<ToolStripMenuItem>().FirstOrDefault();
            FenetreParametres.Parametre Case(string groupe, string libelle, string desc, ToolStripMenuItem item) =>
                item == null ? null : new FenetreParametres.Parametre { Groupe = groupe, Libelle = libelle, Description = desc, Lire = () => item.Checked, Basculer = () => item.PerformClick() };
            string G1 = Libelles.Tr("Apparence", "Appearance"), G2 = Libelles.Tr("Éditeur", "Editor"), G3 = Libelles.Tr("Disposition", "Layout"), G4 = Libelles.Tr("Affichage avancé", "Advanced display");
            var liste = new List<FenetreParametres.Parametre>
            {
                new FenetreParametres.Parametre
                {
                    Groupe = G1, Libelle = Libelles.Tr("Thème", "Theme"),
                    Description = Libelles.Tr("Couleurs de toute l'application, de l'éditeur et de l'algorigramme.", "Colours of the whole application, the editor and the flowchart."),
                    Choix = Theme.Tous.Select(FenetreTheme.NomAffiche).ToArray(),
                    LireChoix = () => Array.IndexOf(Theme.Tous, ThemeManager.Courant),
                    Choisir = i => ThemeManager.AppliquerTheme(Theme.Tous[i])
                },
                new FenetreParametres.Parametre
                {
                    Groupe = G1, Libelle = Libelles.Tr("Langue de l'interface", "Interface language"),
                    Description = Libelles.Tr("Menus, messages, exemples et manuel.", "Menus, messages, examples and manual."),
                    Choix = new[] { "Français", "English" }, LireChoix = () => Libelles.Anglais ? 1 : 0,
                    Choisir = i => (i == 1 ? anglaisToolStripMenuItem : françaisToolStripMenuItem).PerformClick()
                },
                Case(G2, Libelles.Tr("Vérifier pendant la frappe", "Check while typing"), Libelles.Tr("Souligne les erreurs au fil de l'écriture.", "Underlines errors as you type."), analyseDirectToolStripMenuItem),
                Case(G2, Libelles.Tr("Messages d'erreur sous les lignes", "Error messages under lines"), Libelles.Tr("Affiche l'explication de l'erreur sous la ligne concernée.", "Shows the explanation under the line concerned."), annotationsToolStripMenuItem),
                Case(G2, Libelles.Tr("Formater en enregistrant", "Format on save"), Libelles.Tr("Met le code en forme à chaque enregistrement.", "Formats the code on every save."), _menuFormaterEnregistrant),
                Case(G2, Libelles.Tr("Enregistrement automatique", "Auto save"), Libelles.Tr("Enregistre seul 1,5 s après la dernière modification.", "Saves automatically 1.5 s after the last change."), _menuEnregistrementAuto),
                Case(G3, Libelles.Tr("Barre d'outils", "Toolbar"), Libelles.Tr("La barre de boutons sous les menus (les boutons Exécuter sont aussi dans l'éditeur).", "The button bar under the menus (Run buttons are also in the editor)."), _menuBarreOutils),
                Case(G3, Libelles.Tr("Fil d'Ariane", "Breadcrumbs"), Libelles.Tr("Fichier et fonction courante au-dessus de l'éditeur.", "File and current function above the editor."), _menuFilAriane),
                Case(G3, Libelles.Tr("Minimap", "Minimap"), Libelles.Tr("Vue d'ensemble du code à droite de l'éditeur.", "Code overview to the right of the editor."), _menuMinimap),
                Case(G3, Libelles.Tr("Barre latérale", "Side bar"), Libelles.Tr("Explorateur, recherche et insertion rapide (Ctrl+B).", "Explorer, search and quick insert (Ctrl+B)."), panneauLateralToolStripMenuItem),
                Case(G3, Libelles.Tr("Panneau de traduction", "Translation panel"), Libelles.Tr("Traduction en direct dans le langage choisi (Ctrl+T).", "Live translation in the chosen language (Ctrl+T)."), panneauTraductionToolStripMenuItem),
                Case(G3, Libelles.Tr("Console et problèmes", "Console and problems"), Libelles.Tr("Panneau du bas (Ctrl+J).", "Bottom panel (Ctrl+J)."), panneauBasToolStripMenuItem),
                Case(G4, Libelles.Tr("Rendu accéléré de l'éditeur", "Accelerated editor rendering"), Libelles.Tr("DirectWrite : plus fluide, mais instable sur certaines cartes graphiques.", "DirectWrite: smoother, but unstable on some graphics cards."), _menuRenduAccelere),
                Case(G4, Libelles.Tr("Mise à l'échelle par écran", "Per-monitor scaling"), Libelles.Tr("Pour plusieurs écrans de zoom différents (redémarrage nécessaire).", "For several screens with different scaling (restart needed)."), _menuEchelleParEcran),
            };
            using var f = new FenetreParametres(liste.Where(p => p != null).ToList());
            f.ShowDialog(this);
            _prefs.Enregistrer();
        }

        // ── Version 5.1 : espace enseignant ────────────────────────────────
        private void MenuEnseignant(BarreActivite.Element el)
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add(Libelles.Tr("Créer ou modifier un exercice…", "Create or edit an exercise…"), Icones.Image(Icones.Exercice, ThemeManager.Courant.Texte, 16), (s, e) => OuvrirEditeurExercice());
            menu.Items.Add(Libelles.Tr("Tableau de bord de la classe…", "Class dashboard…"), Icones.Image(Icones.Tableaux, ThemeManager.Courant.Texte, 16), (s, e) => OuvrirTableauDeBord());
            ThemeManager.Appliquer(menu);
            menu.Closed += (s, e) => BeginInvoke(new Action(menu.Dispose));
            menu.Show(_barreActivite, new Point(_barreActivite.Width, el.Zone.Y));
        }

        private void OuvrirEditeurExercice(string chemin = null)
        {
            try
            {
                var f = new FenetreEditeurExercice(_prefs, chemin);
                f.EssaiDemande += c => OuvrirExercice(c);
                f.Show(this);
            }
            catch (Exception ex) { Journal.Signaler(this, Libelles.Tr("Éditeur d'exercice", "Exercise editor"), ex); }
        }

        private void OuvrirTableauDeBord()
        {
            try { new FenetreTableauDeBord(_prefs).Show(this); }
            catch (Exception ex) { Journal.Signaler(this, Libelles.Tr("Tableau de bord", "Dashboard"), ex); }
        }

        // ── Mode Zen : l'éditeur seul, centré ─────────────────────────────
        private sealed class EtatAvantZen
        {
            public bool Lateral, Traduction, Bas, Menu, Outils, Etat, Activite, Onglets, Ariane, Minimap;
            public Padding Marges;
        }
        private EtatAvantZen _avantZen;
        private bool EnZen => _avantZen != null;

        private void BasculerZen()
        {
            SuspendLayout();
            try
            {
                if (!EnZen)
                {
                    _avantZen = new EtatAvantZen
                    {
                        Lateral = splitPrincipal.Panel1Collapsed, Traduction = splitEditeur.Panel2Collapsed, Bas = splitVertical.Panel2Collapsed,
                        Menu = menuPrincipal.Visible, Outils = barreOutils.Visible, Etat = barreEtat.Visible, Activite = _barreActivite?.Visible ?? false,
                        Onglets = ongletsFichiers.Visible, Ariane = _filAriane?.Visible ?? false, Minimap = _minimap?.Visible ?? false, Marges = pnlEditeur.Padding
                    };
                    splitPrincipal.Panel1Collapsed = true;
                    splitEditeur.Panel2Collapsed = true;
                    splitVertical.Panel2Collapsed = true;
                    menuPrincipal.Visible = barreOutils.Visible = barreEtat.Visible = ongletsFichiers.Visible = false;
                    if (_barreActivite != null) _barreActivite.Visible = false;
                    if (_filAriane != null) _filAriane.Visible = false;
                    if (_minimap != null) _minimap.Visible = false;
                    CentrerZen();
                    Notification.Afficher(this, Libelles.Tr("Mode Zen : Échap ou Ctrl+Alt+Z pour revenir.", "Zen mode: Esc or Ctrl+Alt+Z to leave."));
                }
                else
                {
                    var a = _avantZen;
                    _avantZen = null;
                    splitPrincipal.Panel1Collapsed = a.Lateral;
                    splitEditeur.Panel2Collapsed = a.Traduction;
                    splitVertical.Panel2Collapsed = a.Bas;
                    menuPrincipal.Visible = a.Menu; barreOutils.Visible = a.Outils; barreEtat.Visible = a.Etat; ongletsFichiers.Visible = a.Onglets;
                    if (_barreActivite != null) _barreActivite.Visible = a.Activite;
                    if (_filAriane != null) _filAriane.Visible = a.Ariane;
                    if (_minimap != null) _minimap.Visible = a.Minimap;
                    pnlEditeur.Padding = a.Marges;
                }
            }
            finally { ResumeLayout(true); }
            if (_menuZen != null) _menuZen.Checked = EnZen;
            MettreAJourCochesPanneaux();
            editeur.Focus();
        }

        /// <summary>En mode Zen, le texte occupe une colonne centrée d'environ 110 caractères.</summary>
        private void CentrerZen()
        {
            if (!EnZen) return;
            int largeurTexte = Math.Min(pnlEditeur.Width, editeur.TextWidth(0, new string('m', 110)) + D(80));
            int marge = Math.Max(0, (pnlEditeur.Width - largeurTexte) / 2);
            pnlEditeur.Padding = new Padding(marge, D(24), marge, 0);
        }

        /// <summary>Raccourcis de la version 5.1 (appelé par ProcessCmdKey).</summary>
        private bool TraiterRaccourci51(Keys touches)
        {
            switch (touches)
            {
                case Keys.Escape when EnZen: BasculerZen(); return true;
                case Keys.Control | Keys.Oemcomma: OuvrirParametres(); return true;
                case Keys.Control | Keys.OemPipe:
                case Keys.Control | Keys.OemBackslash: BasculerScission(); return true;
                case Keys.Control | Keys.Shift | Keys.E: AfficherVue("explorateur", false); return true;
            }
            return false;
        }

        // ══════════════════════════════════════════════════════════════════
        // Thème et langue
        // ══════════════════════════════════════════════════════════════════

        private void AppliquerTheme51()
        {
            var t = ThemeManager.Courant;
            if (_barreActivite != null) _barreActivite.AppliquerTheme(t);
            RemplirImagesArbre(t);
            if (_arbreDossier != null) { _arbreDossier.BackColor = t.FondPanneau; _arbreDossier.ForeColor = t.Texte; }
            if (_vueRecherche != null)
            {
                _vueRecherche.BackColor = t.FondPanneau;
                foreach (Control c in _vueRecherche.Controls) c.BackColor = t.FondPanneau;
                _txtRecherche.BackColor = t.FondSaisie; _txtRecherche.ForeColor = t.Texte;
                _chkCasse.ForeColor = t.TexteSecondaire; _chkCasse.BackColor = t.FondPanneau;
                _resumeRecherche.ForeColor = t.TexteSecondaire;
                _resultatsRecherche.BackColor = t.FondPanneau;
                _resultatsRecherche.Invalidate();
            }
            if (_aideConsole != null) { _aideConsole.ForeColor = t.TexteSecondaire; _aideConsole.BackColor = consoleExecution.Sortie.BackColor; }
            if (_separateurEditeurs != null) _separateurEditeurs.BackColor = t.Bordure;
            if (_editeurSecondaire != null) ThemeManager.Appliquer(_editeurSecondaire);
            _filAriane?.AppliquerTheme(t);
            if (_menuThemeAcClair != null)
            {
                _menuThemeAcClair.Checked = t == Theme.AlgoCraftClair;
                _menuThemeAcSombre.Checked = t == Theme.AlgoCraftSombre;
            }
            foreach (var item in new[] { _menuChoisirTheme, _menuScinder, _menuZen, _menuOuvrirDossier, _menuParametres, _menuEnseignant, _menuEditeurExercice, _menuTableauBord })
                if (item?.Tag is string g) item.Image = Icones.ImageEchelle(g, t.Texte, 16, DeviceDpi);
        }

        private void AppliquerLangue51()
        {
            if (_barreActivite != null)
                foreach (var el in _barreActivite.Elements)
                    el.InfoBulle = el.Cle switch
                    {
                        "explorateur" => Libelles.Tr("Explorateur (Ctrl+Maj+E)", "Explorer (Ctrl+Shift+E)"),
                        "recherche" => Libelles.Tr("Rechercher dans les fichiers", "Search in files"),
                        "insertion" => Libelles.Tr("Insertion rapide", "Quick insert"),
                        "exercices" => Libelles.Tr("Exercices corrigés", "Auto-graded exercises"),
                        "enseignant" => Libelles.Tr("Espace enseignant : créer un exercice, tableau de bord de la classe", "Teacher space: create an exercise, class dashboard"),
                        "theme" => Libelles.Tr("Choisir le thème", "Choose the theme"),
                        "parametres" => Libelles.Tr("Paramètres (Ctrl+,)", "Settings (Ctrl+,)"),
                        _ => el.InfoBulle
                    };
            if (_enTeteRecherche != null)
            {
                _enTeteRecherche.Titre = Libelles.Tr("Rechercher", "Search");
                _txtRecherche.PlaceholderText = Libelles.Tr("Rechercher dans les fichiers", "Search in files");
                _chkCasse.Text = Libelles.Tr("Respecter la casse", "Match case");
            }
            if (_aideConsole != null)
                _aideConsole.Text = Libelles.Tr("Appuyez sur F5 (ou cliquez ici) pour exécuter l'algorithme.\nLes résultats et les saisies s'afficheront ici.",
                                                "Press F5 (or click here) to run the algorithm.\nResults and inputs will appear here.");
            if (_btnExecEditeur != null)
            {
                bulles.SetToolTip(_btnExecEditeur, Libelles.Tr("Exécuter (F5)", "Run (F5)"));
                bulles.SetToolTip(_btnPasEditeur, Libelles.Tr("Pas à pas (F10)", "Step by step (F10)"));
                bulles.SetToolTip(_btnArretEditeur, Libelles.Tr("Arrêter (Maj+F5)", "Stop (Shift+F5)"));
                bulles.SetToolTip(_btnScinder, Libelles.Tr("Scinder l'éditeur (Ctrl+\\)", "Split editor (Ctrl+\\)"));
            }
            if (_btnAgrandirBas != null) bulles.SetToolTip(_btnAgrandirBas, Libelles.Tr("Agrandir le panneau", "Maximize panel"));
            if (_menuChoisirTheme == null) return;
            _menuChoisirTheme.Text = Libelles.Tr("Choisir le thème…", "Choose the theme…");
            _menuThemeAcClair.Text = FenetreTheme.NomAffiche(Theme.AlgoCraftClair);
            _menuThemeAcSombre.Text = FenetreTheme.NomAffiche(Theme.AlgoCraftSombre);
            _menuBarreOutils.Text = Libelles.Tr("Barre d'outils", "Toolbar");
            _menuFilAriane.Text = Libelles.Tr("Fil d'Ariane", "Breadcrumbs");
            _menuScinder.Text = Libelles.Tr("Scinder l'éditeur", "Split editor");
            _menuZen.Text = Libelles.Tr("Mode Zen", "Zen mode");
            _menuOuvrirDossier.Text = Libelles.Tr("Ouvrir un dossier…", "Open folder…");
            _menuParametres.Text = Libelles.Tr("Paramètres…", "Settings…");
            _menuEnseignant.Text = Libelles.Tr("Enseignant", "Teacher");
            _menuEditeurExercice.Text = Libelles.Tr("Créer ou modifier un exercice…", "Create or edit an exercise…");
            _menuTableauBord.Text = Libelles.Tr("Tableau de bord de la classe…", "Class dashboard…");
            ChargerArbre();
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using AlgoCraft.Core;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Fonctions inspirées de Visual Studio Code (version 4.12) :
    ///  • Affichage › Palette de commandes (Ctrl+Maj+P), Ouverture rapide (Ctrl+P), Aller au symbole (Ctrl+Maj+O) ;
    ///  • Fichier › Enregistrement automatique ;
    ///  • Aide › Raccourcis clavier.
    /// Les commandes d'édition (déplacer une ligne, multi-curseur…) sont dans EditeurCode.VSCode.cs.
    /// </summary>
    public partial class MainForm
    {
        private ToolStripMenuItem _menuPalette, _menuOuvertureRapide, _menuSymbole, _menuEnregistrementAuto, _menuRaccourcis;
        private readonly Timer _minuterieEnregistrement = new Timer { Interval = 1500 };

        private void InitialiserCommandes()
        {
            _menuPalette = new ToolStripMenuItem { ShortcutKeys = Keys.Control | Keys.Shift | Keys.P, Image = Icones.ImageEchelle(Icones.Rechercher, ThemeManager.Courant.Texte, 16, DeviceDpi) };
            _menuPalette.Click += (s, e) => OuvrirPalette(">");
            _menuOuvertureRapide = new ToolStripMenuItem { ShortcutKeys = Keys.Control | Keys.P };
            _menuOuvertureRapide.Click += (s, e) => OuvrirPalette("");
            _menuSymbole = new ToolStripMenuItem { ShortcutKeys = Keys.Control | Keys.Shift | Keys.O };
            _menuSymbole.Click += (s, e) => OuvrirPalette("@");
            affichageToolStripMenuItem.DropDownItems.Insert(0, _menuPalette);
            affichageToolStripMenuItem.DropDownItems.Insert(1, _menuOuvertureRapide);
            affichageToolStripMenuItem.DropDownItems.Insert(2, _menuSymbole);
            affichageToolStripMenuItem.DropDownItems.Insert(3, new ToolStripSeparator());

            _menuEnregistrementAuto = new ToolStripMenuItem { CheckOnClick = true, Checked = _prefs.EnregistrementAuto };
            _menuEnregistrementAuto.CheckedChanged += (s, e) =>
            {
                _prefs.EnregistrementAuto = _menuEnregistrementAuto.Checked;
                Notifier(_prefs.EnregistrementAuto ? Libelles.Tr("Enregistrement automatique activé", "Auto save on") : Libelles.Tr("Enregistrement automatique désactivé", "Auto save off"));
            };
            int i = fichierToolStripMenuItem.DropDownItems.IndexOf(enregistrerSousToolStripMenuItem);
            fichierToolStripMenuItem.DropDownItems.Insert(i + 1, _menuEnregistrementAuto);

            _menuRaccourcis = new ToolStripMenuItem();
            _menuRaccourcis.Click += (s, e) => AfficherRaccourcis();
            aideToolStripMenuItem.DropDownItems.Insert(Math.Min(1, aideToolStripMenuItem.DropDownItems.Count), _menuRaccourcis);

            // Enregistrement automatique : 1,5 s après la dernière frappe
            editeur.TextChanged += (s, e) => { if (_prefs.EnregistrementAuto) { _minuterieEnregistrement.Stop(); _minuterieEnregistrement.Start(); } };
            _minuterieEnregistrement.Tick += (s, e) => { _minuterieEnregistrement.Stop(); EnregistrementAutomatique(); };
            AppliquerLangueCommandes();
            InitialiserAffichage();
        }

        private void AppliquerLangueCommandes()
        {
            if (_menuPalette == null) return;
            _menuPalette.Text = Libelles.Tr("Palette de commandes…", "Command palette…");
            _menuOuvertureRapide.Text = Libelles.Tr("Ouverture rapide d'un fichier…", "Quick open file…");
            _menuSymbole.Text = Libelles.Tr("Aller à une fonction ou une variable…", "Go to function or variable…");
            _menuEnregistrementAuto.Text = Libelles.Tr("Enregistrement automatique", "Auto save");
            _menuEnregistrementAuto.ToolTipText = Libelles.Tr("Enregistre tout seul les fichiers qui ont déjà un emplacement, 1,5 s après la dernière modification",
                                                              "Automatically saves files that already have a location, 1.5 s after the last change");
            _menuRaccourcis.Text = Libelles.Tr("Raccourcis clavier", "Keyboard shortcuts");
            AppliquerLangueAffichage();
        }

        private void EnregistrementAutomatique()
        {
            if (!_prefs.EnregistrementAuto || string.IsNullOrEmpty(_fichierActif)) return;
            if (!_cheminsFichiers.TryGetValue(_fichierActif, out var chemin) || string.IsNullOrEmpty(chemin)) return;
            if (!_fichiersModifies.Contains(_fichierActif)) return;
            try
            {
                SauverTexteActif();
                AlgoCraft.Core.Outils.FichierSur.Ecrire(chemin, editeur.Text, Encoding.UTF8);
                editeur.SetSavePoint();
                MarquerModifie(false);
            }
            catch (Exception ex) { Journal.Avertir("Enregistrement automatique", ex); }
        }

        // ══════════════════════════════════════════════════════════════════
        // Palette de commandes
        // ══════════════════════════════════════════════════════════════════

        private void OuvrirPalette(string prefixe)
        {
            var f = new FenetreCommandes
            {
                Commandes = CommandesPalette,
                Fichiers = FichiersPalette,
                Symboles = SymbolesPalette,
                AllerALaLigne = n => { editeur.AllerA(Math.Min(n, editeur.Lines.Count), 1); editeur.Focus(); }
            };
            f.FormClosed += (s, e) => f.Dispose();
            f.Ouvrir(this, prefixe);
        }

        private static string SansEsperluette(string s) => (s ?? "").Replace("&&", "\u0001").Replace("&", "").Replace("\u0001", "&").Trim();

        private IEnumerable<FenetreCommandes.Element> CommandesPalette()
        {
            var vus = new HashSet<string>();
            // 1. Les menus (chemin « Fichier › Nouveau fichier »)
            IEnumerable<FenetreCommandes.Element> Parcourir(ToolStripItemCollection items, string chemin)
            {
                foreach (ToolStripItem it in items)
                {
                    if (!(it is ToolStripMenuItem m) || !m.Available) continue;
                    string titre = SansEsperluette(m.Text).TrimEnd('…', '.').Trim();
                    if (titre.Length == 0) continue;
                    string complet = chemin.Length == 0 ? titre : chemin + " › " + titre;
                    if (m.DropDownItems.Count > 0)
                    {
                        foreach (var e in Parcourir(m.DropDownItems, complet)) yield return e;
                        continue;
                    }
                    if (m == _menuPalette || !vus.Add(complet)) continue;
                    string raccourci = !string.IsNullOrEmpty(m.ShortcutKeyDisplayString) ? m.ShortcutKeyDisplayString
                                     : m.ShortcutKeys != Keys.None ? new KeysConverter().ConvertToString(m.ShortcutKeys) : null;
                    var item = m;
                    yield return new FenetreCommandes.Element { Titre = complet, Raccourci = raccourci, Action = () => { if (item.Enabled) item.PerformClick(); } };
                }
            }
            var liste = Parcourir(menuPrincipal.Items, "").ToList();
            // 2. Les commandes d'édition (VS Code)
            string edition = Libelles.Tr("Éditeur", "Editor");
            foreach (var c in editeur.CommandesEditeur())
                if (vus.Add(c.Titre))
                    liste.Add(new FenetreCommandes.Element { Titre = $"{edition} › {c.Titre}", Raccourci = c.Raccourci, Action = () => { editeur.Focus(); c.Action(); } });
            // 3. Les insertions de la palette (« Insérer › Pour Chaque »)
            string inserer = Libelles.Tr("Insérer", "Insert");
            if (_palette != null)
                foreach (var cat in _palette.Categories)
                    foreach (var el in cat.Elements)
                    {
                        var e = el;
                        liste.Add(new FenetreCommandes.Element
                        {
                            Titre = $"{inserer} › {el.Texte}", Detail = cat.Titre,
                            Action = () => { editeur.Focus(); if (e.Modele == "@commenter") editeur.BasculerCommentaire(); else InsererTexte(e.Modele); }
                        });
                    }
            return liste;
        }

        private IEnumerable<FenetreCommandes.Element> FichiersPalette()
        {
            var liste = new List<FenetreCommandes.Element>();
            var vus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            // Fichiers ouverts
            foreach (var nom in _fichiersProjet.Keys.ToList())
            {
                string chemin = _cheminsFichiers.TryGetValue(nom, out var c) ? c : null;
                if (chemin != null) vus.Add(chemin);
                string n = nom;
                liste.Add(new FenetreCommandes.Element { Titre = nom, Detail = chemin ?? Libelles.Tr("ouvert, non enregistré", "open, not saved"), Raccourci = Libelles.Tr("ouvert", "open"), Action = () => ChargerFichier(n) });
            }
            // Fichiers du dossier du projet
            try
            {
                if (!string.IsNullOrEmpty(CurrentProjectPath) && Directory.Exists(CurrentProjectPath))
                    foreach (var f in Directory.EnumerateFiles(CurrentProjectPath, "*.agc").Take(200))
                        if (vus.Add(f)) { string ff = f; liste.Add(new FenetreCommandes.Element { Titre = Path.GetFileName(f), Detail = f, Raccourci = Libelles.Tr("projet", "project"), Action = () => OuvrirFichier(ff) }); }
            }
            catch (Exception ex) { Journal.Avertir("Ouverture rapide", ex); }
            // Fichiers récents
            foreach (var f in _prefs.FichiersRecents.Where(File.Exists))
                if (vus.Add(f)) { string ff = f; liste.Add(new FenetreCommandes.Element { Titre = Path.GetFileName(f), Detail = f, Raccourci = Libelles.Tr("récent", "recent"), Action = () => OuvrirFichier(ff) }); }
            return liste;
        }

        private IEnumerable<FenetreCommandes.Element> SymbolesPalette()
        {
            var liste = new List<FenetreCommandes.Element>();
            void Ajouter(string nom, string genre, int ligne)
            {
                if (ligne <= 0) return;
                int l = ligne;
                liste.Add(new FenetreCommandes.Element { Titre = nom, Detail = genre, Raccourci = Libelles.Tr($"ligne {ligne}", $"line {ligne}"), Action = () => { editeur.AllerA(l, 1); editeur.Focus(); } });
            }
            try
            {
                var p = Compilateur.Analyser(editeur.Text).Programme;
                if (p != null)
                {
                    foreach (var r in p.Routines) Ajouter(r.Nom, r.EstFonction ? Libelles.Tr("fonction", "function") : Libelles.Tr("procédure", "procedure"), r.Position.Ligne);
                    foreach (var s in p.Structures) Ajouter(s.Nom, Libelles.Tr("structure", "struct"), s.Position.Ligne);
                    foreach (var c in p.Constantes) Ajouter(c.Nom, Libelles.Tr("constante", "constant"), c.Position.Ligne);
                    foreach (var d in p.Variables) Ajouter(d.Nom, Libelles.Tr("variable", "variable") + " : " + d.Type, d.Position.Ligne);
                    return liste;
                }
            }
            catch (Exception ex) { Journal.Avertir("Aller au symbole", ex); }
            // Code illisible (erreur de syntaxe) : on garde la structure connue
            foreach (var el in _listeStructure.Items.OfType<ElementStructure>()) Ajouter(el.Texte, el.Detail, el.Ligne);
            return liste;
        }

        // ══════════════════════════════════════════════════════════════════
        // Raccourcis clavier
        // ══════════════════════════════════════════════════════════════════

        private void AfficherRaccourcis()
        {
            var lignes = CommandesPalette().Where(c => !string.IsNullOrEmpty(c.Raccourci) && !c.Titre.StartsWith(Libelles.Tr("Insérer", "Insert")))
                                           .OrderBy(c => c.Titre, StringComparer.CurrentCultureIgnoreCase).ToList();
            using var f = new Form
            {
                Text = Libelles.Tr("Raccourcis clavier", "Keyboard shortcuts"), Size = new System.Drawing.Size(720, 560), StartPosition = FormStartPosition.CenterParent,
                MinimizeBox = false, ShowInTaskbar = false, Font = new System.Drawing.Font("Segoe UI", 9.5f)
            };
            Adaptatif.Activer(f);
            var lv = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, HeaderStyle = ColumnHeaderStyle.Nonclickable, BorderStyle = BorderStyle.None };
            lv.Columns.Add(Libelles.Tr("Commande", "Command"), 480);
            lv.Columns.Add(Libelles.Tr("Raccourci", "Shortcut"), 180);
            foreach (var c in lignes) lv.Items.Add(new ListViewItem(new[] { c.Titre, c.Raccourci }));
            // Colonnes adaptées à la largeur de la fenêtre (et au zoom de Windows)
            void Colonnes()
            {
                int raccourci = Adaptatif.D(lv, 190);
                lv.Columns[1].Width = raccourci;
                lv.Columns[0].Width = Math.Max(Adaptatif.D(lv, 160), lv.ClientSize.Width - raccourci - 4);
            }
            lv.Resize += (s, e) => Colonnes();
            f.Shown += (s, e) => Colonnes();
            var info = new Label
            {
                Dock = DockStyle.Top, Height = 34, Padding = new Padding(8, 8, 8, 0),
                Text = Libelles.Tr("Astuce : Ctrl+Maj+P ouvre la palette de commandes, qui retrouve n'importe quelle commande en tapant quelques lettres.",
                                   "Tip: Ctrl+Shift+P opens the command palette, which finds any command by typing a few letters.")
            };
            f.Controls.Add(lv);
            f.Controls.Add(info);
            ThemeManager.Appliquer(f);
            f.ShowDialog(this);
        }
    }
}

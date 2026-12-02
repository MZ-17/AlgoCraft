using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Nouveautés de la version 5 dans la fenêtre principale :
    ///  • Édition › Rechercher toutes les références (Maj+F12), Formater en enregistrant ;
    ///  • Affichage › Minimap ;
    ///  • Fichier › Exercices… (fenêtre de correction automatique, fichiers .agcexo) ;
    ///  • Aide › Signaler un problème (ticket GitHub pré-rempli) ;
    ///  • les exemples livrés sont copiés dans « Documents\AlgoCraft\Exemples » avant d'être ouverts :
    ///    ils ont un vrai dossier (Importer et les fichiers texte fonctionnent) et l'élève peut les enregistrer
    ///    (le dossier d'installation est en lecture seule).
    /// </summary>
    public partial class MainForm
    {
        private ToolStripMenuItem _menuReferences, _menuFormaterEnregistrant, _menuMinimap, _menuExercices, _menuSignaler;
        private Minimap _minimap;
        private FenetreExercices _fenetreExercices;

        /// <summary>Appelé à la fin de InitialiserVersion4.</summary>
        private void InitialiserVersion5()
        {
            // Minimap : seconde vue du même document, à droite de l'éditeur
            try
            {
                _minimap = new Minimap(editeur) { Visible = _prefs.MinimapVisible };
                pnlEditeur.Controls.Add(_minimap);
                pnlEditeur.Controls.SetChildIndex(_minimap, pnlEditeur.Controls.GetChildIndex(editeur) + 1);
                ThemeManager.ThemeChanged += () => _minimap?.AppliquerTheme(ThemeManager.Courant);
            }
            catch (Exception ex) { Journal.Avertir("Minimap", ex); _minimap = null; }

            // Édition
            _menuReferences = Item("referencesToolStripMenuItem", Icones.References, "Maj+F12", (s, e) => { editeur.Focus(); editeur.AfficherReferences(); },
                Keys.Shift | Keys.F12);
            _menuFormaterEnregistrant = Item("formaterEnregistrantToolStripMenuItem", null, null, (s, e) =>
            {
                _prefs.FormaterEnEnregistrant = !_prefs.FormaterEnEnregistrant;
                _menuFormaterEnregistrant.Checked = _prefs.FormaterEnEnregistrant;
                _prefs.Enregistrer();
            });
            _menuFormaterEnregistrant.Checked = _prefs.FormaterEnEnregistrant;
            Inserer(editionToolStripMenuItem, _menuDefinition, _menuReferences);
            Inserer(editionToolStripMenuItem, reindenterToolStripMenuItem, _menuFormaterEnregistrant);

            // Affichage
            _menuMinimap = Item("minimapToolStripMenuItem", Icones.Minimap, null, (s, e) => BasculerMinimap());
            _menuMinimap.Checked = _prefs.MinimapVisible;
            _menuMinimap.Enabled = _minimap != null;
            Inserer(affichageToolStripMenuItem, _menuPresentation, _menuMinimap);

            // Fichier
            _menuExercices = Item("exercicesToolStripMenuItem", Icones.Exercice, null, (s, e) => OuvrirExercice(null));
            Inserer(fichierToolStripMenuItem, ouvrirUnExempleToolStripMenuItem, _menuExercices);

            // Aide
            _menuSignaler = Item("signalerProblemeToolStripMenuItem", Icones.Bogue, null, (s, e) => RapportErreur.Envoyer(this, null, null));
            Inserer(aideToolStripMenuItem, _menuMiseAJour, _menuSignaler);

            AppliquerIconesVersion5(ThemeManager.Courant);
            ThemeManager.ThemeChanged += () => AppliquerIconesVersion5(ThemeManager.Courant);
            AppliquerLangueVersion5();
            ThemeManager.Appliquer(menuPrincipal);
            InitialiserVersion51();
        }

        private void AppliquerIconesVersion5(Theme t)
        {
            foreach (var item in new[] { _menuReferences, _menuMinimap, _menuExercices, _menuSignaler })
                if (item?.Tag is string glyphe) item.Image = Icones.ImageEchelle(glyphe, t.Texte, 16, DeviceDpi);
        }

        /// <summary>Textes des menus ajoutés (appelé à chaque changement de langue).</summary>
        private void AppliquerLangueVersion5()
        {
            if (_menuReferences == null) return;
            _menuReferences.Text = Libelles.Tr("Rechercher toutes les références", "Find all references");
            _menuFormaterEnregistrant.Text = Libelles.Tr("Formater en enregistrant", "Format on save");
            _menuMinimap.Text = Libelles.Tr("Minimap", "Minimap");
            _menuExercices.Text = Libelles.Tr("Exercices…", "Exercises…");
            _menuSignaler.Text = Libelles.Tr("Signaler un problème…", "Report a problem…");
            _menuReferences.ShortcutKeyDisplayString = Libelles.Tr("Maj+F12", "Shift+F12");
        }

        private void BasculerMinimap()
        {
            if (_minimap == null) return;
            _prefs.MinimapVisible = !_prefs.MinimapVisible;
            _minimap.Visible = _prefs.MinimapVisible;
            _menuMinimap.Checked = _prefs.MinimapVisible;
            _prefs.Enregistrer();
        }

        // ══════════════════════════════════════════════════════════════════
        // Exercices
        // ══════════════════════════════════════════════════════════════════

        /// <summary>Ouvre la fenêtre Exercices (une seule à la fois), et y ajoute le fichier .agcexo donné.</summary>
        private void OuvrirExercice(string chemin)
        {
            try
            {
                if (_fenetreExercices == null || _fenetreExercices.IsDisposed)
                {
                    _fenetreExercices = new FenetreExercices(
                        () => { SauverTexteActif(); return (editeur.Text, CheminActif); },
                        (titre, modele) => OuvrirExemple(titre, modele),
                        _prefs);
                    _fenetreExercices.Show(this);
                }
                else _fenetreExercices.Activate();
                if (!string.IsNullOrEmpty(chemin)) _fenetreExercices.Ajouter(chemin);
            }
            catch (Exception ex) { Journal.Signaler(this, Libelles.Tr("Ouverture des exercices", "Opening the exercises"), ex); }
        }

        // ══════════════════════════════════════════════════════════════════
        // Exemples livrés
        // ══════════════════════════════════════════════════════════════════

        /// <summary>Dossier des exemples de l'élève (copie modifiable des exemples livrés).</summary>
        private static string DossierExemplesUtilisateur =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "AlgoCraft", "Exemples");

        /// <summary>
        /// Copie les exemples livrés absents (sans écraser ceux que l'élève a modifiés) puis ouvre la copie :
        /// « Importer » trouve la bibliothèque à côté, les fichiers texte s'écrivent dans Documents.
        /// </summary>
        private void OuvrirExempleFichier(string cheminLivre)
        {
            try
            {
                string dossier = DossierExemplesUtilisateur;
                Directory.CreateDirectory(dossier);
                foreach (var f in Directory.GetFiles(Path.GetDirectoryName(cheminLivre), "*.agc"))
                {
                    string cible = Path.Combine(dossier, Path.GetFileName(f));
                    if (!File.Exists(cible)) File.Copy(f, cible);
                }
                OuvrirFichier(Path.Combine(dossier, Path.GetFileName(cheminLivre)));
            }
            catch (Exception ex)
            {
                // Documents inaccessible : ouverture en mémoire, comme avant
                Journal.Avertir("Copie des exemples", ex);
                OuvrirExemple(Path.GetFileNameWithoutExtension(cheminLivre), File.ReadAllText(cheminLivre));
            }
        }
    }
}

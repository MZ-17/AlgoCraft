using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Projets (version 4.12) : Fichier › Nouveau projet crée un vrai projet (dossier, algorithmes commentés selon
    /// un modèle, LISEZ-MOI, fichier .agcproj) ; Fichier › Ouvrir un projet rouvre tous ses fichiers.
    /// « Nouveau fichier » reste le moyen rapide d'ouvrir un algorithme vide, sans rien créer sur le disque.
    /// </summary>
    public partial class MainForm
    {
        private Projet _projet;
        private ToolStripMenuItem _menuOuvrirProjet;

        private void InitialiserProjets()
        {
            _menuOuvrirProjet = new ToolStripMenuItem { Name = "ouvrirProjetToolStripMenuItem", ShortcutKeys = Keys.Control | Keys.Alt | Keys.O };
            _menuOuvrirProjet.Click += (s, e) => DemanderOuvertureProjet();
            int i = fichierToolStripMenuItem.DropDownItems.IndexOf(ouvrirToolStripMenuItem);
            fichierToolStripMenuItem.DropDownItems.Insert(i + 1, _menuOuvrirProjet);
            AppliquerLangueProjets();
        }

        private void AppliquerLangueProjets()
        {
            if (_menuOuvrirProjet == null) return;
            _menuOuvrirProjet.Text = Libelles.Tr("Ouvrir un projet…", "Open project…");
            _menuOuvrirProjet.ToolTipText = Libelles.Tr("Ouvre tous les fichiers d'un projet AlgoCraft (.agcproj)", "Opens all the files of an AlgoCraft project (.agcproj)");
            _menuOuvrirProjet.Image = Icones.ImageEchelle(Icones.Dossier, ThemeManager.Courant.Texte, 16, DeviceDpi);
            nouveauToolStripMenuItem.ToolTipText = Libelles.Tr("Crée un dossier de projet à partir d'un modèle (algorithmes commentés, LISEZ-MOI, .agcproj)",
                                                               "Creates a project folder from a template (commented algorithms, README, .agcproj)");
        }

        /// <summary>Fichier › Nouveau projet : fenêtre des modèles, puis ouverture du projet créé.</summary>
        private void OuvrirNouveauProjet()
        {
            using var f = new FenetreNouveauProjet(_estEnAnglais) { Owner = this };
            if (f.ShowDialog(this) != DialogResult.OK || f.ProjetCree == null) return;
            ChargerProjet(f.ProjetCree);
            Notifier(Libelles.Tr($"Projet « {f.ProjetCree.Nom} » créé dans {f.ProjetCree.Dossier}", $"Project \"{f.ProjetCree.Nom}\" created in {f.ProjetCree.Dossier}"));
        }

        private void DemanderOuvertureProjet()
        {
            using var ofd = new OpenFileDialog
            {
                Filter = Libelles.Tr("Projets AlgoCraft (*.agcproj)|*.agcproj|Tous les fichiers (*.*)|*.*", "AlgoCraft projects (*.agcproj)|*.agcproj|All files (*.*)|*.*"),
                Title = Libelles.Tr("Ouvrir un projet", "Open project")
            };
            if (!string.IsNullOrEmpty(CurrentProjectPath) && Directory.Exists(CurrentProjectPath)) ofd.InitialDirectory = Path.GetDirectoryName(CurrentProjectPath.TrimEnd('\\', '/'));
            if (ofd.ShowDialog(this) != DialogResult.OK) return;
            OuvrirProjet(ofd.FileName);
        }

        /// <summary>Ouvre un fichier .agcproj (aussi depuis Ouvrir…, les fichiers récents ou un glisser-déposer).</summary>
        public void OuvrirProjet(string chemin)
        {
            try
            {
                var p = Projet.Ouvrir(chemin);
                ChargerProjet(p);
                _prefs.AjouterRecent(chemin);
                MettreAJourMenuRecents();
                Notifier(Libelles.Tr($"Projet « {p.Nom} » ouvert", $"Project \"{p.Nom}\" opened"));
            }
            catch (Exception ex)
            {
                Journal.Signaler(this, Libelles.Tr("Ouverture du projet", "Opening the project"), ex);
            }
        }

        private void ChargerProjet(Projet p)
        {
            _projet = p;
            var chemins = p.CheminsAOuvrir().ToList();
            if (chemins.Count == 0)
            {
                Notification.Afficher(this, Libelles.Tr("Ce projet ne contient aucun fichier .agc.", "This project contains no .agc file."), Notification.Genre.Info);
                return;
            }
            foreach (var c in chemins) OuvrirFichier(c);
            CurrentProjectPath = p.Dossier;
            MettreAJourAffichageFichiers();
            Text = $"AlgoCraft — {p.Nom}";
        }
    }
}

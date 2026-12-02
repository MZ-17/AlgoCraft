using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// « Nouvelle version disponible » : numéro, notes de version, puis téléchargement de l'installateur avec sa progression.
    /// Résultat : <see cref="CheminInstallateur"/> (installer maintenant), <see cref="Ignorer"/> (ne plus proposer cette version),
    /// ou rien (plus tard).
    /// </summary>
    public sealed class FenetreMiseAJour : Form
    {
        private readonly MiseAJour.Publication _publication;
        private readonly ProgressBar _barre = new ProgressBar { Dock = DockStyle.Bottom, Height = 6, Visible = false, Style = ProgressBarStyle.Continuous };
        private readonly Label _etat = new Label { Dock = DockStyle.Bottom, Height = 24, TextAlign = ContentAlignment.MiddleLeft, Tag = "secondaire" };
        private readonly BoutonModerne _installer, _plusTard, _ignorer;
        private CancellationTokenSource _annulation;

        /// <summary>Installateur téléchargé (à lancer après la fermeture d'AlgoCraft), ou null.</summary>
        public string CheminInstallateur { get; private set; }
        /// <summary>L'utilisateur ne veut plus entendre parler de cette version.</summary>
        public bool Ignorer { get; private set; }

        private static string L(string fr, string en) => Libelles.Anglais ? en : fr;

        public FenetreMiseAJour(MiseAJour.Publication p)
        {
            _publication = p;
            Text = L("Mise à jour d'AlgoCraft", "AlgoCraft update");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 9.5f);
            ClientSize = new Size(560, 400);
            Adaptatif.Activer(this);
            Padding = new Padding(20, 16, 20, 16);

            var titre = new Label
            {
                Dock = DockStyle.Top, Height = 36, Font = new Font("Segoe UI Semibold", 14f),
                Text = L($"AlgoCraft {MiseAJour.Afficher(p.Version)} est disponible", $"AlgoCraft {MiseAJour.Afficher(p.Version)} is available")
            };
            var sousTitre = new Label
            {
                Dock = DockStyle.Top, Height = 28, Tag = "secondaire",
                Text = L($"Vous utilisez la version {MiseAJour.Afficher(MiseAJour.VersionActuelle)}.",
                         $"You are using version {MiseAJour.Afficher(MiseAJour.VersionActuelle)}.") +
                       (p.Taille > 0 ? L($"  Installateur : {p.Taille / 1048576.0:0.#} Mo.", $"  Installer: {p.Taille / 1048576.0:0.#} MB.") : "")
            };
            var notes = new TextBox
            {
                Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.FixedSingle,
                Text = string.IsNullOrWhiteSpace(p.Notes) ? L("(Aucune note de version.)", "(No release notes.)") : p.Notes.Replace("\r\n", "\n").Replace("\n", Environment.NewLine)
            };
            var etiquetteNotes = new Label { Dock = DockStyle.Top, Height = 24, Text = L("Nouveautés", "What's new"), Font = new Font("Segoe UI Semibold", 9.5f) };

            var boutons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 10, 0, 0), WrapContents = false };
            _installer = FenetreOutils.Bouton(p.UrlInstallateur != null ? L("Installer maintenant", "Install now") : L("Ouvrir la page", "Open page"),
                Icones.MiseAJour, (s, e) => Installer(), accent: true);
            _plusTard = FenetreOutils.Bouton(L("Plus tard", "Later"), null, (s, e) => { _annulation?.Cancel(); Close(); });
            _ignorer = FenetreOutils.Bouton(L("Ignorer cette version", "Skip this version"), null, (s, e) => { Ignorer = true; Close(); });
            boutons.Controls.Add(_installer);
            boutons.Controls.Add(_plusTard);
            boutons.Controls.Add(_ignorer);

            Controls.Add(notes);
            Controls.Add(etiquetteNotes);
            Controls.Add(sousTitre);
            Controls.Add(titre);
            Controls.Add(_etat);
            Controls.Add(_barre);
            Controls.Add(boutons);
            CancelButton = _plusTard;
            FormClosing += (s, e) => _annulation?.Cancel();
            FenetreOutils.SuivreTheme(this);
        }

        private async void Installer()
        {
            if (_publication.UrlInstallateur == null)
            {
                Liens.Ouvrir(_publication.UrlPage, this);
                Close();
                return;
            }
            _installer.Enabled = _ignorer.Enabled = false;
            _barre.Visible = true;
            _etat.Text = L("Téléchargement…", "Downloading…");
            _annulation = new CancellationTokenSource();
            var progression = new Progress<double>(v =>
            {
                _barre.Value = Math.Max(0, Math.Min(100, (int)(v * 100)));
                _etat.Text = L($"Téléchargement… {v:P0}", $"Downloading… {v:P0}");
            });
            try
            {
                CheminInstallateur = await MiseAJour.TelechargerAsync(_publication, progression, _annulation.Token);
                _etat.Text = L("Téléchargé. AlgoCraft va se fermer pour lancer l'installation.", "Downloaded. AlgoCraft will close to start the installation.");
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                Journal.Avertir("Téléchargement de la mise à jour", ex);
                _etat.Text = L("Échec du téléchargement : ", "Download failed: ") + ex.Message;
                _barre.Visible = false;
                _installer.Enabled = _ignorer.Enabled = true;
                _installer.Text = L("Réessayer", "Retry");
            }
        }
    }
}

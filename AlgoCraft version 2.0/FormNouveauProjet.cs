using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.IO;
using AlgoCraft_version_2._0;

namespace AlgoCraft_version_2._0
{
    public partial class FormNouveauProjet : Form
    {
        //  Champs pour animation
        private Timer openTimer;
        private Timer closeTimer;
        private double targetOpacity = 1.0;
        private int targetWidth;
        private int targetHeight;
        private int startWidth;
        private int startHeight;

        public string ProjectName { get; private set; }
        public string ProjectLocation { get; private set; }
        public string ProjectDescription { get; private set; }

        public FormNouveauProjet()
        {
            InitializeComponent();
            AppliquerLangue();
            this.FormBorderStyle = FormBorderStyle.None;
            this.BackColor = Color.FromArgb(18, 18, 32);
            this.FormBorderStyle = FormBorderStyle.None;
            AppliquerTheme();
            ThemeManager.ThemeChanged += ThemeManager_ThemeChanged;
            this.Load += (s, e) => ApplyRoundedCorners(20);

            // Coins arrondis
            this.Load += (s, e) => ApplyRoundedCorners(20);

            // Animation ouverture
            this.Opacity = 0; // commence transparent
            startWidth = (int)(this.Width * 0.7);
            startHeight = (int)(this.Height * 0.7);
            targetWidth = this.Width;
            targetHeight = this.Height;
            this.Size = new Size(startWidth, startHeight);
            this.StartPosition = FormStartPosition.CenterScreen;

            openTimer = new Timer();
            openTimer.Interval = 15; // animation fluide
            openTimer.Tick += OpenTimer_Tick;
            openTimer.Start();
        }

        private void AppliquerTheme()
        {
            try
            {
                // 🔥 COULEURS DE BASE DU FORMULAIRE
                this.BackColor = ThemeManager.BackColor;
                this.ForeColor = ThemeManager.ForeColor;

                // 🔥 APPLICATION DIRECTE À CHAQUE CONTRÔLE
                // TextBox
                txtName.BackColor = ThemeManager.BackColor;
                txtName.ForeColor = ThemeManager.ForeColor;
                txtName.BorderStyle = BorderStyle.FixedSingle;

                txtLocation.BackColor = ThemeManager.BackColor;
                txtLocation.ForeColor = ThemeManager.ForeColor;
                txtLocation.BorderStyle = BorderStyle.FixedSingle;

                txtDescription.BackColor = ThemeManager.BackColor;
                txtDescription.ForeColor = ThemeManager.ForeColor;
                txtDescription.BorderStyle = BorderStyle.FixedSingle;

                // Labels
                lblName.ForeColor = ThemeManager.ForeColor;
                lblName.BackColor = Color.Transparent;

                lblLocation.ForeColor = ThemeManager.ForeColor;
                lblLocation.BackColor = Color.Transparent;

                lblDescription.ForeColor = ThemeManager.ForeColor;
                lblDescription.BackColor = Color.Transparent;

                // Boutons
                btnBrowse.BackColor = ThemeManager.ButtonColor;
                btnBrowse.ForeColor = ThemeManager.ForeColor;
                btnBrowse.FlatStyle = FlatStyle.Flat;
                btnBrowse.FlatAppearance.BorderColor = Color.Gray;

                btnOk.BackColor = ThemeManager.ButtonColor;
                btnOk.ForeColor = ThemeManager.ForeColor;
                btnOk.FlatStyle = FlatStyle.Flat;
                btnOk.FlatAppearance.BorderColor = Color.Gray;

                btnCancel.BackColor = ThemeManager.ButtonColor;
                btnCancel.ForeColor = ThemeManager.ForeColor;
                btnCancel.FlatStyle = FlatStyle.Flat;
                btnCancel.FlatAppearance.BorderColor = Color.Gray;

                btnClose.BackColor = ThemeManager.ButtonColor;
                btnClose.ForeColor = ThemeManager.ForeColor;
                btnClose.FlatStyle = FlatStyle.Flat;
                btnClose.FlatAppearance.BorderColor = Color.Gray;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erreur thème: {ex.Message}");
            }
        }

        /// <summary>Textes de la fenêtre dans la langue de l'interface (le Designer contient les textes français).</summary>
        private void AppliquerLangue()
        {
            Text = Libelles.Tr("Nouveau projet", "New project");
            lblTitle.Text = Libelles.Tr("✨ Nouveau projet", "✨ New project");
            lblName.Text = Libelles.Tr("Nom du projet :", "Project name:");
            lblLocation.Text = Libelles.Tr("Emplacement :", "Location:");
            lblDescription.Text = Libelles.Tr("Description :", "Description:");
            btnBrowse.Text = Libelles.Tr("Parcourir", "Browse");
            btnOk.Text = Libelles.Tr("Créer", "Create");
            btnCancel.Text = Libelles.Tr("Annuler", "Cancel");
        }

        // 🔥 GESTIONNAIRE D'ÉVÉNEMENT POUR LES CHANGEMENTS DE THÈME
        private void ThemeManager_ThemeChanged()
        {
            AppliquerTheme();
        }
        //  Coins arrondis
        private void ApplyRoundedCorners(int radius)
        {
            Rectangle bounds = new Rectangle(0, 0, this.Width, this.Height);
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddArc(bounds.X, bounds.Y, radius, radius, 180, 90);
                path.AddArc(bounds.Right - radius, bounds.Y, radius, radius, 270, 90);
                path.AddArc(bounds.Right - radius, bounds.Bottom - radius, radius, radius, 0, 90);
                path.AddArc(bounds.X, bounds.Bottom - radius, radius, radius, 90, 90);
                path.CloseAllFigures();
                this.Region = new Region(path);
            }
        }

        //  Ombre portée
        protected override CreateParams CreateParams
        {
            get
            {
                const int CS_DROPSHADOW = 0x00020000;
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= CS_DROPSHADOW;
                return cp;
            }
        }

        //  Animation ouverture
        private void OpenTimer_Tick(object sender, EventArgs e)
        {
            if (this.Opacity < targetOpacity)
                this.Opacity += 0.05;

            int newWidth = this.Width + (int)((targetWidth - startWidth) * 0.05);
            int newHeight = this.Height + (int)((targetHeight - startHeight) * 0.05);

            if (newWidth > targetWidth) newWidth = targetWidth;
            if (newHeight > targetHeight) newHeight = targetHeight;

            this.Size = new Size(newWidth, newHeight);
            this.CenterToScreen();

            if (this.Opacity >= targetOpacity && this.Width == targetWidth && this.Height == targetHeight)
                openTimer.Stop();
        }

        //  Animation fermeture
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (closeTimer == null)
            {
                e.Cancel = true;
                closeTimer = new Timer();
                closeTimer.Interval = 15;
                closeTimer.Tick += CloseTimer_Tick;
                closeTimer.Start();
            }
            base.OnFormClosing(e);
        }

        private void CloseTimer_Tick(object sender, EventArgs e)
        {
            if (this.Opacity > 0)
                this.Opacity -= 0.05;

            int newWidth = this.Width - (int)((targetWidth - startWidth) * 0.05);
            int newHeight = this.Height - (int)((targetHeight - startHeight) * 0.05);

            if (newWidth < startWidth) newWidth = startWidth;
            if (newHeight < startHeight) newHeight = startHeight;

            this.Size = new Size(newWidth, newHeight);
            this.CenterToScreen();

            if (this.Opacity <= 0)
            {
                closeTimer.Stop();
                this.Close(); // fermeture finale
            }
        }

        private void btnBrowse_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                if (fbd.ShowDialog() == DialogResult.OK)
                    txtLocation.Text = fbd.SelectedPath;
            }
        }

        private void btnOk_Click(object sender, EventArgs e)
        {
            ProjectName = txtName.Text;
            ProjectLocation = txtLocation.Text;
            ProjectDescription = txtDescription.Text;

            if (string.IsNullOrWhiteSpace(ProjectName) || string.IsNullOrWhiteSpace(ProjectLocation))
            {
                MessageBox.Show(Libelles.Tr("Veuillez remplir au moins le Nom et l’Emplacement du projet.", "Please fill in at least the project Name and Location."),
                    Libelles.Tr("Erreur", "Error"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        //Bouton de fermeture
        private void btnClose_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        //Bouton Parcourir
        private void btnBrowse_Click_1(object sender, EventArgs e)
        {
            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                if (fbd.ShowDialog() == DialogResult.OK)
                {
                    txtLocation.Text = fbd.SelectedPath;
                }
            }
        }

        //Bouton Annuler
        private void btnCancel_Click_1(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        //Bouton de création du projet
        private void btnOk_Click_1(object sender, EventArgs e)
        {
            ProjectName = txtName.Text.Trim();
            ProjectLocation = txtLocation.Text.Trim();
            ProjectDescription = txtDescription.Text.Trim();

            if (string.IsNullOrWhiteSpace(ProjectName) || string.IsNullOrWhiteSpace(ProjectLocation))
            {
                MessageBox.Show(Libelles.Tr("Veuillez remplir le Nom et l'Emplacement du projet.", "Please fill in the project Name and Location."),
                    Libelles.Tr("Erreur", "Error"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                if (!Directory.Exists(ProjectLocation))
                    Directory.CreateDirectory(ProjectLocation);

                // Créer le nom du fichier avec extension .agc
                string nomFichier = ProjectName + ".agc";
                string cheminComplet = Path.Combine(ProjectLocation, nomFichier);

                // Contenu par défaut du fichier
                // Contenu par défaut : un squelette commenté, dans la langue de l'interface
                string projectContent = Libelles.Anglais
                    ? $"// {ProjectName}: describe here what the algorithm does\n" +
                      $"Algorithm {ProjectName}\n\n" +
                      $"// Declare each variable with its type: name : integer, real, string or boolean\n" +
                      $"Variables\n\n" +
                      $"Begin\n" +
                      $"    // Write the instructions here (Print, Read, If, For…)\n\n" +
                      $"End\n"
                    : $"// {ProjectName} : décrivez ici ce que fait l'algorithme\n" +
                      $"Algorithme {ProjectName}\n\n" +
                      $"// Déclarez chaque variable avec son type : nom : entier, reel, chaine ou booleen\n" +
                      $"Variables\n\n" +
                      $"Debut\n" +
                      $"    // Écrivez les instructions ici (Ecrire, Lire, Si, Pour…)\n\n" +
                      $"Fin\n";

                // 🔥 CORRECTION : ENREGISTRER PHYSIQUEMENT LE FICHIER
                File.WriteAllText(cheminComplet, projectContent, Encoding.UTF8);

                // Récupération du MainForm
                MainForm mainForm = this.Owner as MainForm;

                if (mainForm != null)
                {
                    // 🔥 AJOUTER LE FICHIER AU PROJET
                    mainForm.AjouterFichierProjet(nomFichier, projectContent);

                    // 🔥 METTRE À JOUR LE CHEMIN DU PROJET
                    mainForm.CurrentProjectPath = ProjectLocation;
                }

                MessageBox.Show(Libelles.Tr($"Projet créé avec succès !\nEmplacement : {cheminComplet}", $"Project created successfully!\nLocation: {cheminComplet}"),
                    Libelles.Tr("Succès", "Success"), MessageBoxButtons.OK, MessageBoxIcon.Information);

                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(Libelles.Tr($"Erreur lors de la création du projet : {ex.Message}", $"Error while creating the project: {ex.Message}"),
                    Libelles.Tr("Erreur", "Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void FormNouveauProjet_Load(object sender, EventArgs e)
        {

        }
    }
}

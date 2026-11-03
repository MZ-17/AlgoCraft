using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Drawing.Drawing2D;

namespace AlgoCraft_version_2._0
{
    public partial class FormPartage : Form
    {
        private string codeAlgo = "";
        private Timer animationTimer;
        private int targetTop;
        private bool isAppearing = true;

        public FormPartage(string contenuCode, Form mdiParent = null)
        {
            InitializeComponent();
            codeAlgo = contenuCode;

            // 🔥 CORRECTION : Utiliser le paramètre 'mdiParent'
            if (mdiParent != null)
            {
                this.MdiParent = mdiParent;
            }

            this.Opacity = 0;
            this.StartPosition = FormStartPosition.Manual;
            this.ShowInTaskbar = false;
        }

        private void FormPartage_Load(object sender, EventArgs e)
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.Region = new Region(ArrondirRectangle(new Rectangle(0, 0, this.Width, this.Height), 20));

            this.Opacity = 0;
            this.StartPosition = FormStartPosition.Manual;

            int centerX, centerY;

            // 🔥 CORRECTION : Utiliser this.MdiParent (propriété) au lieu de mdiParent (variable)
            if (this.MdiParent != null)
            {
                // Positionnement dans la zone client MDI
                Rectangle clientArea = this.MdiParent.ClientRectangle;

                centerX = clientArea.Left + (clientArea.Width - this.Width) / 2;
                centerY = clientArea.Top + (clientArea.Height - this.Height) / 2;
            }
            else
            {
                // Positionnement normal sur l'écran
                centerX = (Screen.PrimaryScreen.WorkingArea.Width - this.Width) / 2;
                centerY = (Screen.PrimaryScreen.WorkingArea.Height - this.Height) / 2;
            }

            // Position initiale légèrement plus bas pour l'effet de glissement
            this.Location = new Point(centerX, centerY + 50);
            targetTop = centerY;

            animationTimer = new Timer();
            animationTimer.Interval = 10;
            animationTimer.Tick += AnimationTimer_Tick;
            animationTimer.Start();
        }

        private void AnimationTimer_Tick(object sender, EventArgs e)
        {
            if (isAppearing)
            {
                this.Opacity += 0.05;

                // Déplacement progressif
                int step = 5; // vitesse
                if (this.Top - targetTop > step)
                    this.Top -= step;
                else
                    this.Top = targetTop;

                if (this.Top == targetTop)
                {
                    this.Opacity = 1;
                    animationTimer.Stop();
                }
            }
        }

        private void btnAnnuler_Click(object sender, EventArgs e)
        {
            // Animation de fermeture fluide
            Timer fermetureTimer = new Timer();
            fermetureTimer.Interval = 10;
            fermetureTimer.Tick += (s, ev) =>
            {
                this.Opacity -= 0.05;
                this.Top += 15;
                if (this.Opacity <= 0)
                {
                    fermetureTimer.Stop();
                    this.Close();
                }
            };
            fermetureTimer.Start();
        }

        private void btnPartagerRTB_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Le code est prêt à être partagé.",
                "Partage AlgoCraft", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void btnPartagerFichier_Click(object sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.Filter = "Fichiers AlgoCraft (*.agc)|*.agc";
            ofd.Title = "Choisissez un fichier .agc à partager";

            if (ofd.ShowDialog() == DialogResult.OK)
            {
                codeAlgo = File.ReadAllText(ofd.FileName);
                MessageBox.Show("Le contenu du fichier est prêt à être partagé.",
                    "Partage AlgoCraft", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        // ✅ Vérifie qu’un choix de partage est fait
        private bool VerifierChoix()
        {
            if (!rbCodeActuel.Checked && !rbFichierExist.Checked )
            {
                MessageBox.Show("Veuillez d'abord choisir une option de partage avant d'envoyer.",
                    "Choix requis", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            return true;
        }

        // ✅ WhatsApp
        private void btnWhatsApp_Click(object sender, EventArgs e)
        {
            if (!VerifierChoix()) return;

            if (string.IsNullOrWhiteSpace(codeAlgo))
            {
                MessageBox.Show("Aucun code à partager.", "Partage AlgoCraft",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string url = "https://api.whatsapp.com/send?text=" + Uri.EscapeDataString(codeAlgo);
            try
            {
                OuvrirDansNavigateur(url);
            }
            catch
            {
                MessageBox.Show("Impossible d’ouvrir WhatsApp Web.",
                    "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ✅ Telegram
        private void btnTelegram_Click(object sender, EventArgs e)
        {
            if (!VerifierChoix()) return;

            if (string.IsNullOrWhiteSpace(codeAlgo))
            {
                MessageBox.Show("Aucun code à partager.", "Partage AlgoCraft",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string url = "https://t.me/share/url?url=&text=" + Uri.EscapeDataString(codeAlgo);
            try
            {
                OuvrirDansNavigateur(url);
            }
            catch
            {
                MessageBox.Show("Impossible d’ouvrir Telegram.",
                    "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ✅ Gmail
        private void btnGmail_Click(object sender, EventArgs e)
        {
            if (!VerifierChoix()) return;

            if (string.IsNullOrWhiteSpace(codeAlgo))
            {
                MessageBox.Show("Aucun code à partager.", "Partage AlgoCraft",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                string sujet = "Mon algorithme AlgoCraft";
                string corps = Uri.EscapeDataString("Voici mon algorithme :\n\n" + codeAlgo);

                string url = $"https://mail.google.com/mail/?view=cm&fs=1&to=&su={Uri.EscapeDataString(sujet)}&body={corps}";
                OuvrirDansNavigateur(url);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Impossible d’ouvrir Gmail : " + ex.Message,
                    "Erreur Gmail", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // .NET 8 : Process.Start(url) n'ouvre plus le navigateur par défaut (UseShellExecute vaut false).
        private static void OuvrirDansNavigateur(string url)
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }

        private GraphicsPath ArrondirRectangle(Rectangle rect, int rayon)
        {
            GraphicsPath path = new GraphicsPath();
            int diam = rayon * 2;

            path.AddArc(rect.X, rect.Y, diam, diam, 180, 90); // coin supérieur gauche
            path.AddArc(rect.Right - diam, rect.Y, diam, diam, 270, 90); // coin supérieur droit
            path.AddArc(rect.Right - diam, rect.Bottom - diam, diam, diam, 0, 90); // coin inférieur droit
            path.AddArc(rect.X, rect.Bottom - diam, diam, diam, 90, 90); // coin inférieur gauche
            path.CloseFigure();

            return path;
        }

        private void panel1_Paint(object sender, PaintEventArgs e)
        {

        }
    }
}

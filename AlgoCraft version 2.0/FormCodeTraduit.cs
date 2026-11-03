using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.IO;

namespace AlgoCraft_version_2._0
{
    public partial class FormCodeTraduit : Form
    {
        private string _langage;
        private string _codeTraduit;
        private Label lblInfos;

        public FormCodeTraduit(string langage, string codeTraduit)
        {
            InitializeComponent();
            _langage = langage;
            _codeTraduit = codeTraduit;

            // Configurer le formulaire
            this.Text = $"Code {langage} - AlgoCraft";
            rtbCodeTraduit.Text = codeTraduit;

            // Initialiser lblInfos dynamiquement (absent du Designer)
            lblInfos = new Label
            {
                Dock      = DockStyle.Bottom,
                AutoSize  = false,
                Height    = 22,
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
                ForeColor = System.Drawing.Color.DimGray,
                Font      = new System.Drawing.Font("Segoe UI", 8.5f),
                Visible   = false
            };
            this.Controls.Add(lblInfos);
        }

        private void btnCopier_Click(object sender, EventArgs e)
        {
            try
            {
                Clipboard.SetText(rtbCodeTraduit.Text);
                MessageBox.Show("Code copié dans le presse-papiers !", "Succès",
                              MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erreur lors de la copie: {ex.Message}", "Erreur",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnEnregistrer_Click(object sender, EventArgs e)
        {
            try
            {
                using (SaveFileDialog sfd = new SaveFileDialog())
                {
                    string extension = GetExtension();
                    sfd.Filter = $"Fichiers {_langage}|*{extension}|Tous les fichiers|*.*";
                    sfd.FileName = $"algo_traduit_{_langage.ToLower()}{extension}";
                    sfd.Title = $"Enregistrer le code {_langage}";

                    if (sfd.ShowDialog() == DialogResult.OK)
                    {
                        File.WriteAllText(sfd.FileName, rtbCodeTraduit.Text);
                        MessageBox.Show($"Code {_langage} enregistré avec succès !", "Succès",
                                      MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erreur lors de l'enregistrement: {ex.Message}", "Erreur",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string GetExtension()
        {
            switch (_langage.ToLower())
            {
                case "c": return ".c";
                case "c++": return ".cpp";
                case "python": return ".py";
                case "java": return ".java";
                case "c#": return ".cs";
                default: return ".txt";
            }
        }

        private void panelBoutons_Paint(object sender, PaintEventArgs e)
        {

        }
        public void SetInfosSupplementaires(string infos)
        {
            lblInfos.Text = infos;
            lblInfos.Visible = true;
        }

        public void AfficherAvertissements(List<string> avertissements)
        {
            if (avertissements.Any())
            {
                var message = "Avertissements:\n" + string.Join("\n", avertissements);
                MessageBox.Show(message, "Avertissements", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void rtbCodeTraduit_TextChanged(object sender, EventArgs e)
        {

        }
    }
}

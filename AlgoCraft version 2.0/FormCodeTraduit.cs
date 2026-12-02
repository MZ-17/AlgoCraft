using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Fenêtre affichant le code traduit (ouverte depuis le panneau de traduction ou le menu Traduction).
    /// Version 3 : le code est affiché avec coloration syntaxique (VisionneuseCode) aux couleurs du thème ;
    /// la RichTextBox du concepteur est conservée (masquée) pour compatibilité.
    /// </summary>
    public partial class FormCodeTraduit : Form
    {
        private readonly string _langage;
        private readonly string _codeTraduit;
        private readonly Label lblInfos;
        private readonly VisionneuseCode _visionneuse = new VisionneuseCode { Dock = DockStyle.Fill };

        public FormCodeTraduit(string langage, string codeTraduit)
        {
            InitializeComponent();
            _langage = langage;
            _codeTraduit = codeTraduit ?? "";

            Text = Libelles.Tr($"Code {langage} — AlgoCraft", $"{langage} code — AlgoCraft");
            Font = new Font("Segoe UI", 9f);
            MaximizeBox = true;
            MinimumSize = new Size(600, 400);
            Adaptatif.Activer(this, mettreALEchelle: false);
            rtbCodeTraduit.Text = _codeTraduit;
            rtbCodeTraduit.Visible = false;

            _visionneuse.Langage = langage;
            _visionneuse.Afficher(_codeTraduit);
            Controls.Add(_visionneuse);
            _visionneuse.BringToFront();

            // Barre de boutons plus compacte, boutons alignés à droite
            panelBoutons.Height = 52;
            panelBoutons.Padding = new Padding(12, 10, 12, 10);
            foreach (var b in new[] { btnCopier, btnEnregistrer })
            {
                b.Anchor = AnchorStyles.None;
                b.Dock = DockStyle.Right;
                b.Font = new Font("Segoe UI", 9.5f);
                b.Width = 130;
            }
            btnEnregistrer.Tag = "accent";
            btnCopier.Text = Libelles.Tr("Copier", "Copy");
            btnEnregistrer.Text = Libelles.Tr("Enregistrer", "Save");
            panelBoutons.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 8, Tag = "theme:ignorer" });
            btnCopier.BringToFront();

            lblInfos = new Label
            {
                Dock = DockStyle.Bottom,
                AutoSize = false,
                Height = 22,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 8.5f),
                Padding = new Padding(10, 0, 0, 0),
                Visible = false,
                Tag = "secondaire"
            };
            Controls.Add(lblInfos);

            ThemeManager.Appliquer(this);
            panelBoutons.BackColor = ThemeManager.Courant.FondBarre;
            ThemeManager.ThemeChanged += SurThemeChange;
            FormClosed += (s, e) => ThemeManager.ThemeChanged -= SurThemeChange;
        }

        private void SurThemeChange()
        {
            ThemeManager.Appliquer(this);
            panelBoutons.BackColor = ThemeManager.Courant.FondBarre;
        }

        private void btnCopier_Click(object sender, EventArgs e)
        {
            try
            {
                Clipboard.SetText(_visionneuse.Text);
                SetInfosSupplementaires(Libelles.Tr("✓ Code copié dans le presse-papiers.", "✓ Code copied to the clipboard."));
            }
            catch (Exception ex)
            {
                Journal.Signaler(this, Libelles.Tr("La copie", "Copying"), ex);
            }
        }

        private void btnEnregistrer_Click(object sender, EventArgs e)
        {
            try
            {
                using var sfd = new SaveFileDialog();
                string extension = GetExtension();
                sfd.Filter = Libelles.Tr($"Fichiers {_langage}|*{extension}|Tous les fichiers|*.*", $"{_langage} files|*{extension}|All files|*.*");
                sfd.FileName = $"algo_traduit_{_langage.ToLower().Replace("#", "sharp").Replace("+", "p")}{extension}";
                sfd.Title = Libelles.Tr($"Enregistrer le code {_langage}", $"Save the {_langage} code");
                if (sfd.ShowDialog(this) != DialogResult.OK) return;
                File.WriteAllText(sfd.FileName, _visionneuse.Text, new System.Text.UTF8Encoding(false));
                SetInfosSupplementaires(Libelles.Tr($"✓ Code {_langage} enregistré : {sfd.FileName}", $"✓ {_langage} code saved: {sfd.FileName}"));
            }
            catch (Exception ex)
            {
                Journal.Signaler(this, Libelles.Tr("L'enregistrement", "Saving"), ex);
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
                case "javascript": return ".js";
                default: return ".txt";
            }
        }

        private void panelBoutons_Paint(object sender, PaintEventArgs e)
        {
            using var p = new Pen(ThemeManager.Courant.Bordure);
            e.Graphics.DrawLine(p, 0, 0, panelBoutons.Width, 0);
        }

        public void SetInfosSupplementaires(string infos)
        {
            lblInfos.Text = infos;
            lblInfos.Visible = true;
        }

        public void AfficherAvertissements(List<string> avertissements)
        {
            if (avertissements != null && avertissements.Any())
                SetInfosSupplementaires("⚠ " + string.Join(" · ", avertissements));
        }

        private void rtbCodeTraduit_TextChanged(object sender, EventArgs e)
        {
        }
    }
}

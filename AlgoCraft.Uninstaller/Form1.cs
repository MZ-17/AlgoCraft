using System;
using System.Diagnostics;
using System.Windows.Forms;
using Microsoft.Win32;

namespace AlgoCraft.Uninstaller
{
    public partial class UninstallForm : Form
    {
        private string productCode = "";

        public UninstallForm()
        {
            InitializeComponent();
            FindProductCodeAutomatically();
        }

        private void FindProductCodeAutomatically()
        {
            string[] registryPaths = {
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
            };

            foreach (string registryPath in registryPaths)
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(registryPath))
                {
                    if (key != null)
                    {
                        foreach (string subkeyName in key.GetSubKeyNames())
                        {
                            using (RegistryKey subkey = key.OpenSubKey(subkeyName))
                            {
                                string displayName = subkey?.GetValue("DisplayName")?.ToString() ?? "";

                                if (displayName.Contains("AlgoCraft") ||
                                    displayName.Contains("algocraft") ||
                                    displayName.Contains("Algo Craft"))
                                {
                                    productCode = subkeyName;
                                    lblStatus.Text = $"AlgoCraft trouvé. Prêt à désinstaller.";
                                    return;
                                }
                            }
                        }
                    }
                }
            }

            // Si non trouvé
            lblStatus.Text = "AlgoCraft non trouvé sur ce système.";
            btnUninstall.Enabled = false;
        }

        private void btnUninstall_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(productCode))
            {
                MessageBox.Show("Impossible de trouver AlgoCraft à désinstaller.");
                return;
            }

            DialogResult result = MessageBox.Show(
                "Êtes-vous sûr de vouloir désinstaller AlgoCraft ?",
                "Confirmation",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (result == DialogResult.Yes)
            {
                try
                {
                    Process.Start("msiexec.exe", $"/x {productCode} /qb");
                    Application.Exit();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Erreur: {ex.Message}");
                }
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void UninstallForm_Load(object sender, EventArgs e)
        {

        }
    }
}
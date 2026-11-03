using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;
using System.Diagnostics;

namespace AlgoCraft_version_2._0
{
    public static class IconManager
    {
        public static void SetFormIcon(Form form)
        {
            try
            {
                // Essayer dans l'ordre :
                // 1. Icône embarquée dans l'exe
                // 2. Fichier .ico dans le dossier
                // 3. Icône par défaut

                string exePath = Assembly.GetExecutingAssembly().Location;
                string appDir = Path.GetDirectoryName(exePath);

                // Méthode 1: Icône embarquée
                form.Icon = Icon.ExtractAssociatedIcon(exePath);

                // Méthode 2: Fichier .ico externe
                string iconPath = Path.Combine(appDir, "telechargement.ico");
                if (File.Exists(iconPath))
                {
                    using (var stream = new FileStream(iconPath, FileMode.Open, FileAccess.Read))
                    {
                        form.Icon = new Icon(stream);
                    }
                }

                // Forcer l'affichage
                form.ShowIcon = true;
                form.ShowInTaskbar = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erreur icône: {ex.Message}");
            }
        }

        public static void FixTaskbarIcon()
        {
            // Réinitialiser le cache des icônes
            try
            {
                Process.Start("ie4uinit.exe", "-show");
            }
            catch { }
        }
    }
}
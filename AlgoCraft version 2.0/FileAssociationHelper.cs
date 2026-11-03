using System;
using System.Diagnostics;
using System.Windows.Forms;
using Microsoft.Win32;

public static class FileAssociationHelper
{
    public static void RegisterFileAssociation()
    {
        try
        {
            string appPath = System.Reflection.Assembly.GetExecutingAssembly().Location;

            // Associer .agc avec AlgoCraft
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\Classes\.agc"))
            {
                key.SetValue("", "AlgoCraft.Project");
            }

            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\Classes\AlgoCraft.Project"))
            {
                key.SetValue("", "Projet AlgoCraft");
            }

            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\Classes\AlgoCraft.Project\DefaultIcon"))
            {
                key.SetValue("", $"\"{appPath}\",0");
            }

            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\Classes\AlgoCraft.Project\shell\open\command"))
            {
                key.SetValue("", $"\"{appPath}\" \"%1\"");
            }

            // Notifier Windows du changement
            NativeMethods.SHChangeNotify(0x08000000, 0x0000, IntPtr.Zero, IntPtr.Zero);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Erreur association fichier: {ex.Message}");
        }
    }
}

internal static class NativeMethods
{
    [System.Runtime.InteropServices.DllImport("shell32.dll")]
    public static extern void SHChangeNotify(uint wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);
}
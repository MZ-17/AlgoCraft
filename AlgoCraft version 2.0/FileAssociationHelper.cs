using System;
using System.IO;
using Microsoft.Win32;

/// <summary>
/// Association des fichiers AlgoCraft dans Windows (pour l'utilisateur courant, sans droits administrateur) :
///   .agc     → « Algorithme AlgoCraft », icône Resources\FileIcons\agc.ico
///   .agcexo  → « Exercice AlgoCraft »,   icône Resources\FileIcons\agcexo.ico
/// Double-cliquer sur un fichier l'ouvre dans AlgoCraft ; l'Explorateur affiche l'icône dédiée,
/// comme les extensions d'icônes de VS Code pour les fichiers .html ou .css.
///
/// Version 5 — corrections :
///  • l'ancienne version enregistrait Assembly.Location, qui est le .dll sous .NET 8 : le double-clic ne marchait pas.
///    On utilise maintenant Environment.ProcessPath (le vrai .exe) ;
///  • l'association est réécrite si elle pointe vers un autre exécutable (déplacement, mise à jour, ancienne version) ;
///  • les fichiers ont leur propre icône, distincte de celle de l'application.
/// L'installateur (algocraft.iss) crée les mêmes clés ; cette classe répare l'association pour une copie portable.
/// </summary>
public static class FileAssociationHelper
{
    private sealed class TypeFichier
    {
        public string Extension, Identifiant, Description, Icone;
    }

    private static readonly TypeFichier[] Types =
    {
        new TypeFichier { Extension = ".agc", Identifiant = "AlgoCraft.Algorithme", Description = "Algorithme AlgoCraft", Icone = "agc.ico" },
        new TypeFichier { Extension = ".agcexo", Identifiant = "AlgoCraft.Exercice", Description = "Exercice AlgoCraft", Icone = "agcexo.ico" },
    };

    /// <summary>Chemin du vrai exécutable (AlgoCraft.exe), jamais le .dll.</summary>
    public static string Executable
    {
        get
        {
            string p = Environment.ProcessPath;
            if (string.IsNullOrEmpty(p) || p.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                p = Path.Combine(AppContext.BaseDirectory, "AlgoCraft.exe");
            return p;
        }
    }

    private static string CheminIcone(TypeFichier t)
    {
        string ico = Path.Combine(AppContext.BaseDirectory, "Resources", "FileIcons", t.Icone);
        return File.Exists(ico) ? ico : null;
    }

    private static string Commande => $"\"{Executable}\" \"%1\"";

    /// <summary>Les clés du registre désignent-elles bien cet exécutable et ces icônes ?</summary>
    public static bool EstAJour()
    {
        if (!OperatingSystem.IsWindows()) return true;
        foreach (var t in Types)
        {
            using var ext = Registry.CurrentUser.OpenSubKey($@"Software\Classes\{t.Extension}");
            if (ext?.GetValue("") as string != t.Identifiant) return false;
            using var cmd = Registry.CurrentUser.OpenSubKey($@"Software\Classes\{t.Identifiant}\shell\open\command");
            if (!string.Equals(cmd?.GetValue("") as string, Commande, StringComparison.OrdinalIgnoreCase)) return false;
            string ico = CheminIcone(t);
            using var icone = Registry.CurrentUser.OpenSubKey($@"Software\Classes\{t.Identifiant}\DefaultIcon");
            if (ico != null && !string.Equals(icone?.GetValue("") as string, $"\"{ico}\"", StringComparison.OrdinalIgnoreCase)) return false;
        }
        return true;
    }

    /// <summary>Réécrit l'association seulement si elle manque ou désigne un autre exécutable.</summary>
    public static void MettreAJourSiNecessaire()
    {
        if (!OperatingSystem.IsWindows() || EstAJour()) return;
        RegisterFileAssociation();
    }

    /// <summary>Écrit l'association (exceptions remontées à l'appelant, qui les journalise : jamais de boîte de dialogue au démarrage).</summary>
    public static void RegisterFileAssociation()
    {
        if (!OperatingSystem.IsWindows()) return;
        foreach (var t in Types)
        {
            using (var key = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{t.Extension}"))
            {
                key.SetValue("", t.Identifiant);
                key.SetValue("Content Type", "text/plain");
                key.SetValue("PerceivedType", "text");
            }
            using (var key = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{t.Extension}\OpenWithProgids"))
                key.SetValue(t.Identifiant, new byte[0], RegistryValueKind.None);
            using (var key = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{t.Identifiant}"))
                key.SetValue("", t.Description);
            using (var key = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{t.Identifiant}\DefaultIcon"))
            {
                string ico = CheminIcone(t);
                key.SetValue("", ico != null ? $"\"{ico}\"" : $"\"{Executable}\",0");
            }
            using (var key = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{t.Identifiant}\shell\open\command"))
                key.SetValue("", Commande);
        }
        // Prévenir l'Explorateur : les icônes changent sans redémarrer (SHCNE_ASSOCCHANGED)
        NativeMethods.SHChangeNotify(0x08000000, 0x0000, IntPtr.Zero, IntPtr.Zero);
    }
}

internal static class NativeMethods
{
    [System.Runtime.InteropServices.DllImport("shell32.dll")]
    public static extern void SHChangeNotify(uint wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);
}

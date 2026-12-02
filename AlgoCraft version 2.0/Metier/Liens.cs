using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Adresses du site d'AlgoCraft et ouverture des liens / documents.
    /// Une seule adresse à modifier si le site change d'hébergement.
    /// </summary>
    public static class Liens
    {
        public const string SiteWeb = "https://algocraft-wheat.vercel.app/";
        public const string Telechargement = SiteWeb + "#telecharger";
        public const string Exemples = SiteWeb + "#exemples";
        public const string Contact = SiteWeb + "#contact";

        /// <summary>Copie du site livrée avec l'application (Docs\site), ouverte quand l'ordinateur est hors ligne.</summary>
        public static string CheminSiteLocal => Path.Combine(AppContext.BaseDirectory, "Docs", "site", "index.html");

        /// <summary>
        /// Ouvre le site d'AlgoCraft (Aide › Voir le site). Sans connexion réseau, la copie du site livrée avec
        /// l'application est ouverte à la place. <paramref name="ancre"/> : section, par exemple « #telecharger ».
        /// </summary>
        public static void OuvrirSite(IWin32Window proprietaire = null, string ancre = null)
        {
            bool enLigne = true;
            try { enLigne = System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable(); }
            catch (Exception ex) { Journal.Avertir("État du réseau", ex); }
            if (!enLigne && File.Exists(CheminSiteLocal))
            {
                Ouvrir(new Uri(CheminSiteLocal).AbsoluteUri + (ancre ?? ""), proprietaire);
                return;
            }
            Ouvrir(SiteWeb + (ancre ?? ""), proprietaire);
        }

        /// <summary>Nom de la page du manuel dans la langue de l'interface (manuel.html en français, manual.html en anglais).</summary>
        private static string PageManuel => Libelles.Anglais ? "manual.html" : "manuel.html";

        /// <summary>Manuel d'utilisation livré avec l'application (copié dans le dossier de sortie), dans la langue de l'interface.</summary>
        public static string CheminManuel
        {
            get
            {
                string chemin = Path.Combine(AppContext.BaseDirectory, "Docs", PageManuel);
                return File.Exists(chemin) ? chemin : Path.Combine(AppContext.BaseDirectory, "Docs", "manuel.html");
            }
        }

        /// <summary>Ouvre une adresse ou un fichier avec l'application par défaut (.NET 8 : UseShellExecute obligatoire).</summary>
        public static void Ouvrir(string cible, IWin32Window proprietaire = null)
        {
            try { Process.Start(new ProcessStartInfo(cible) { UseShellExecute = true }); }
            catch (Exception ex) { Journal.Signaler(proprietaire, Libelles.Anglais ? "Opening the link" : "Ouverture du lien", ex); }
        }

        /// <summary>Ouvre le manuel local ; à défaut (fichier absent), la page du site.</summary>
        public static void OuvrirManuel(IWin32Window proprietaire = null, string section = null)
        {
            string chemin = CheminManuel;
            if (File.Exists(chemin))
                Ouvrir(new Uri(chemin).AbsoluteUri + (string.IsNullOrEmpty(section) ? "" : "#" + section), proprietaire);
            else
                Ouvrir(SiteWeb + PageManuel + (string.IsNullOrEmpty(section) ? "" : "#" + section), proprietaire);
        }
    }
}

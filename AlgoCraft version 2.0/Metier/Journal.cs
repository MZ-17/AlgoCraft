using System;
using System.IO;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Journal unique de l'application (étape 5 : gestion propre des exceptions).
    /// Remplace les Debug.WriteLine / Console.WriteLine et les catch vides dispersés :
    /// toute anomalie non bloquante est écrite dans %LOCALAPPDATA%\AlgoCraft\algocraft.log,
    /// toute erreur bloquante est en plus montrée à l'utilisateur avec un message clair.
    /// </summary>
    public static class Journal
    {
        private static readonly object _verrou = new object();

        public static string Chemin { get; } = CalculerChemin();

        private static string CalculerChemin()
        {
            try
            {
                string dossier = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AlgoCraft");
                Directory.CreateDirectory(dossier);
                return Path.Combine(dossier, "algocraft.log");
            }
            catch
            {
                return Path.Combine(Path.GetTempPath(), "AlgoCraft.log");
            }
        }

        public static void Info(string message) => Ecrire("INFO", message);

        /// <summary>Anomalie sans conséquence pour l'utilisateur (fonction de confort indisponible…).</summary>
        public static void Avertir(string contexte, Exception ex) => Ecrire("AVERT", contexte + " : " + ex?.Message);

        /// <summary>Erreur inattendue : détail complet dans le journal.</summary>
        public static void Erreur(string contexte, Exception ex) => Ecrire("ERREUR", contexte + " : " + ex);

        /// <summary>Erreur inattendue d'une action de l'utilisateur : journalisée puis expliquée dans une boîte de dialogue.</summary>
        public static void Signaler(IWin32Window proprietaire, string action, Exception ex)
        {
            Erreur(action, ex);
            // Version 5 : la boîte propose d'envoyer un rapport (ticket GitHub pré-rempli)
            RapportErreur.Proposer(proprietaire,
                Libelles.Tr($"{action} a échoué.\n\n{ex?.Message}\n\nDétails techniques : {Chemin}",
                            $"{action} failed.\n\n{ex?.Message}\n\nTechnical details: {Chemin}"),
                action, ex);
        }

        private static void Ecrire(string niveau, string message)
        {
            string ligne = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] {niveau,-6} {message}";
            System.Diagnostics.Debug.WriteLine(ligne);
            try
            {
                lock (_verrou)
                {
                    // Journal plafonné à ~1 Mo : on repart d'un fichier vide au-delà
                    var fi = new FileInfo(Chemin);
                    if (fi.Exists && fi.Length > 1_000_000) fi.Delete();
                    File.AppendAllText(Chemin, ligne + Environment.NewLine);
                }
            }
            catch
            {
                // Le journal ne doit jamais faire échouer l'application (disque plein, droits…)
            }
        }
    }
}

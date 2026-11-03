using System;
using System.IO;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    static class Program
    {
        // Pile du thread d'interface : l'interpréteur est récursif (une fonction de l'algorithme
        // = plusieurs dizaines de Ko de pile .NET) ; 1 Mo par défaut ne permettait qu'une trentaine d'appels imbriqués.
        private const int TaillePileInterface = 64 * 1024 * 1024;

        [STAThread]
        static void Main(string[] args)
        {
            var interfaceThread = new System.Threading.Thread(() => ExecuterApplication(args), TaillePileInterface);
            interfaceThread.SetApartmentState(System.Threading.ApartmentState.STA);
            interfaceThread.Start();
            interfaceThread.Join();
        }

        private static void ExecuterApplication(string[] args)
        {
            // Afficher toute exception au lieu de quitter silencieusement
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) => ReportError(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => ReportError(e.ExceptionObject as Exception);

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // .NET 8 : la police par défaut est passée de Microsoft Sans Serif 8,25 à Segoe UI 9.
            // On garde l'ancienne pour que les fenêtres dessinées dans le concepteur ne débordent pas.
            Application.SetDefaultFont(new System.Drawing.Font("Microsoft Sans Serif", 8.25f));

            Log("Démarrage");

            // Résoudre |DataDirectory| vers le dossier contenant SuggestionDB.mdf
            SetupDataDirectory();
            Log("DataDirectory = " + AppDomain.CurrentDomain.GetData("DataDirectory"));

            // Splash screen d'abord, puis application principale
            DialogResult splashResult;
            using (var splash = new SplashForm())
            {
                splashResult = splash.ShowDialog();
            }
            Log("Splash terminé : " + splashResult);

            if (splashResult != DialogResult.OK)
                return;

            string fileToOpen = null;

            // Vérifier les arguments de ligne de commande (.agc)
            if (args.Length > 0 && File.Exists(args[0]) &&
                Path.GetExtension(args[0]).Equals(".agc", StringComparison.OrdinalIgnoreCase))
            {
                fileToOpen = args[0];
            }

            MainForm mainForm;
            try
            {
                Log("Création de MainForm...");
                mainForm = new MainForm(fileToOpen);
                Log("MainForm créée");
            }
            catch (Exception ex)
            {
                ReportError(ex);
                return;
            }

            Application.Run(mainForm);
            Log("Fermeture normale");
        }

        private static readonly string LogPath = Path.Combine(Path.GetTempPath(), "AlgoCraft_startup.log");

        internal static void Log(string message)
        {
            try { File.AppendAllText(LogPath, $"[{DateTime.Now:HH:mm:ss.fff}] {message}{Environment.NewLine}"); }
            catch { /* journalisation non critique */ }
        }

        private static void ReportError(Exception ex)
        {
            Log("ERREUR : " + ex);
            MessageBox.Show("Une erreur est survenue :\n\n" + ex + "\n\nJournal : " + LogPath,
                "AlgoCraft - Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private static void SetupDataDirectory()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;

            // Chercher SuggestionDB.mdf dans plusieurs emplacements candidats
            string[] candidats = {
                Path.Combine(baseDir, "DAL"),                                      // Copie locale (déploiement)
                Path.GetFullPath(Path.Combine(baseDir, @"..\..\..\..\DAL")),      // Depuis bin\Debug\net8.0-windows (.NET 8)
                Path.GetFullPath(Path.Combine(baseDir, @"..\..\..\DAL")),          // Depuis bin\Debug
                Path.GetFullPath(Path.Combine(baseDir, @"..\..\DAL")),             // Autre structure
                baseDir                                                             // Répertoire courant
            };

            foreach (string chemin in candidats)
            {
                try
                {
                    if (Directory.Exists(chemin) && File.Exists(Path.Combine(chemin, "SuggestionDB.mdf")))
                    {
                        AppDomain.CurrentDomain.SetData("DataDirectory", chemin);
                        return;
                    }
                }
                catch { /* chemin invalide, continuer */ }
            }

            // Fallback : répertoire de l'exécutable (DAL utilise les données en mémoire si DB absente)
            AppDomain.CurrentDomain.SetData("DataDirectory", baseDir);
        }
    }
}

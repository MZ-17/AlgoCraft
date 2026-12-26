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

            // Version 5 — affichage fiable sur toutes les machines.
            //  • Mise à l'échelle « système » par défaut : WinForms adapte toutes les fenêtres au zoom Windows (125 %,
            //    150 %…) une fois pour toutes. Le mode « par écran » (PerMonitorV2) déformait certaines fenêtres et
            //    masquait des boutons quand on passait d'un écran à l'autre ; il reste disponible en option.
            //  • « AlgoCraft.exe --sans-echec » (ou la variable ALGOCRAFT_SANS_ECHEC=1) : aucune mise à l'échelle,
            //    rendu GDI — pour dépanner un poste où l'affichage reste défectueux.
            bool sansEchec = Array.Exists(args ?? Array.Empty<string>(), a => a.Equals("--sans-echec", StringComparison.OrdinalIgnoreCase) || a.Equals("--safe-mode", StringComparison.OrdinalIgnoreCase))
                             || Environment.GetEnvironmentVariable("ALGOCRAFT_SANS_ECHEC") == "1";
            Preferences prefsDemarrage;
            try { prefsDemarrage = Preferences.Charger(); } catch { prefsDemarrage = new Preferences(); }
            var modeDpi = sansEchec ? HighDpiMode.DpiUnaware : prefsDemarrage.EchelleParEcran ? HighDpiMode.PerMonitorV2 : HighDpiMode.SystemAware;
            Application.SetHighDpiMode(modeDpi);
            EditeurCode.RenduAccelere = !sansEchec && prefsDemarrage.RenduAccelere && !SystemInformation.TerminalServerSession;
            ModeSansEchec = sansEchec;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // .NET 8 : la police par défaut est passée de Microsoft Sans Serif 8,25 à Segoe UI 9.
            // On garde l'ancienne pour les fenêtres secondaires dessinées dans le concepteur (elles ne débordent pas) ;
            // la fenêtre principale (version 3) choisit elle-même Segoe UI 9.
            Application.SetDefaultFont(new System.Drawing.Font("Microsoft Sans Serif", 8.25f));

            Log("Démarrage");

            // Langue de l'interface connue dès l'écran de démarrage (et pour les messages d'erreur du langage)
            try
            {
                Libelles.Anglais = prefsDemarrage.Anglais;
                AlgoCraft.Core.Diagnostics.Diagnostic.Anglais = Libelles.Anglais;
            }
            catch (Exception ex) { Journal.Avertir("Langue au démarrage", ex); }

            // Résoudre |DataDirectory| vers le dossier contenant SuggestionDB.mdf
            SetupDataDirectory();
            Log("DataDirectory = " + AppDomain.CurrentDomain.GetData("DataDirectory"));

            string fileToOpen = null;

            // Vérifier les arguments de ligne de commande (.agc, ou .agcexo pour un exercice — version 5)
            if (args.Length > 0 && File.Exists(args[0]) &&
                (Path.GetExtension(args[0]).Equals(".agc", StringComparison.OrdinalIgnoreCase) ||
                 Path.GetExtension(args[0]).Equals(".agcexo", StringComparison.OrdinalIgnoreCase)))
            {
                fileToOpen = args[0];
            }

            // Écran de démarrage : la fenêtre principale est construite ET affichée, mais occultée, pendant qu'il est à
            // l'écran ; elle n'est révélée qu'une fois terminée (voir SplashForm et MainForm.Demarrage.cs).
            MainForm mainForm = null;
            DialogResult splashResult;
            Exception echec;
            SplashForm splash = null;
            using (splash = new SplashForm(() =>
            {
                Log("Création de MainForm...");
                mainForm = new MainForm(fileToOpen) { DialoguePendantDemarrage = () => splash.Effacer() };
                Log("MainForm créée");
                splash.Avancer(0.65f, Libelles.Tr("Ouverture de l'espace de travail…", "Opening the workspace…"));
                mainForm.AfficherMasquee();
                Log("MainForm prête");
            }, () => mainForm?.Reveler()))
            {
                splashResult = splash.ShowDialog();
                echec = splash.Echec;
            }
            Log("Splash terminé : " + splashResult);

            if (echec != null) { mainForm?.Dispose(); ReportError(echec); return; }
            if (splashResult != DialogResult.OK || mainForm == null || mainForm.IsDisposed)
            {
                mainForm?.Dispose();
                return;
            }

            mainForm.ApresDemarrage();
            Application.Run(mainForm);
            Log("Fermeture normale");
        }

        /// <summary>Lancé avec --sans-echec : affichage minimal pour dépanner un poste.</summary>
        internal static bool ModeSansEchec { get; private set; }

        /// <summary>Compatibilité : le journal de démarrage est désormais le journal unique de l'application.</summary>
        internal static void Log(string message) => Journal.Info(message);

        private static void ReportError(Exception ex)
        {
            Journal.Erreur("Exception non gérée", ex);
            RapportErreur.Proposer(null, Libelles.Tr("Une erreur inattendue est survenue :\n\n" + ex?.Message +
                "\n\nVotre travail n'est pas perdu : enregistrez-le puis redémarrez AlgoCraft si besoin." +
                "\n\nDétails techniques : " + Journal.Chemin,
                "An unexpected error occurred:\n\n" + ex?.Message +
                "\n\nYour work is not lost: save it, then restart AlgoCraft if needed." +
                "\n\nTechnical details: " + Journal.Chemin),
                Libelles.Tr("Exception non gérée", "Unhandled exception"), ex);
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

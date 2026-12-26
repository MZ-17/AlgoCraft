using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Réglages de l'utilisateur conservés d'une session à l'autre
    /// (%APPDATA%\AlgoCraft\preferences.json) : thème, taille du texte, langue, fichiers récents, disposition.
    /// </summary>
    public sealed class Preferences
    {
        public string Theme { get; set; } = "AlgoCraft clair";
        public bool Anglais { get; set; }
        /// <summary>Taille de la police de l'éditeur (points).</summary>
        public float TaillePolice { get; set; } = 11f;
        public string LangageTraduction { get; set; } = "Python";
        public bool PanneauTraductionVisible { get; set; } = true;
        public bool PanneauLateralVisible { get; set; } = true;
        public bool AnalyseEnDirect { get; set; } = true;
        /// <summary>Temps de calcul maximal d'une exécution (secondes, 0 = illimité ; le bouton Arrêter reste disponible).</summary>
        public double DureeMaxExecution { get; set; } = 60;
        public List<string> FichiersRecents { get; set; } = new List<string>();
        public int LargeurFenetre { get; set; } = 1400;
        public int HauteurFenetre { get; set; } = 860;
        public bool FenetreAgrandie { get; set; }
        /// <summary>Fichiers ouverts à la fermeture (rouverts au démarrage suivant) et fichier actif.</summary>
        public List<string> Session { get; set; } = new List<string>();
        public string SessionActif { get; set; }
        /// <summary>Version 4.12 : enregistrement automatique des fichiers déjà enregistrés une fois (comme « Auto Save » de VS Code).</summary>
        public bool EnregistrementAuto { get; set; }
        /// <summary>Afficher la page d'accueil au démarrage (quand aucun fichier n'est rouvert).</summary>
        public bool AccueilAuDemarrage { get; set; } = true;
        /// <summary>Chercher une nouvelle version sur GitHub au démarrage (au plus une fois par jour).</summary>
        public bool VerifierMisesAJour { get; set; } = true;
        public DateTime? DerniereVerificationMaj { get; set; }
        /// <summary>Version que l'utilisateur a choisi d'ignorer (« Ignorer cette version »).</summary>
        public string VersionIgnoree { get; set; }

        /// <summary>
        /// Version 5 — mise à l'échelle par écran (PerMonitorV2). Désactivée par défaut : la mise à l'échelle
        /// « système » est la plus fiable sur tous les postes (pas de boutons coupés ni de fenêtres déformées quand on
        /// change d'écran) ; l'option rend le texte plus net sur un second écran d'échelle différente.
        /// Prise en compte au prochain démarrage.
        /// </summary>
        public bool EchelleParEcran { get; set; }
        /// <summary>
        /// Version 5 — rendu DirectWrite de l'éditeur (texte plus lisse). Désactivé par défaut : sur certaines cartes
        /// graphiques, machines virtuelles ou en bureau à distance, il provoquait des zones noires ou du texte illisible
        /// (notamment dans l'aperçu de « Nouveau projet »). Le rendu GDI classique fonctionne partout.
        /// </summary>
        public bool RenduAccelere { get; set; }

        /// <summary>Version 5 : mettre le code en forme à chaque enregistrement (comme « Format On Save » de VS Code).</summary>
        public bool FormaterEnEnregistrant { get; set; }
        /// <summary>Version 5 : vue d'ensemble du code à droite de l'éditeur (minimap).</summary>
        public bool MinimapVisible { get; set; } = true;
        /// <summary>Version 5 : nom de l'élève inscrit sur le compte rendu PDF des exercices.</summary>
        public string NomEleve { get; set; }
        /// <summary>Version 5.1 : classe de l'élève (copies rendues) et dossiers récents du professeur.</summary>
        public string ClasseEleve { get; set; }
        public string DossierCopies { get; set; }
        public string DossierExercicesProf { get; set; }

        /// <summary>Version 5.1 : sections repliées de la barre latérale (comme l'explorateur de VS Code).</summary>
        public bool ProjetReplie { get; set; }
        public bool StructureReplie { get; set; }
        public bool InsertionRepliee { get; set; }

        /// <summary>Version 5.1 : barre d'outils classique (masquée par défaut : les boutons Exécuter sont dans l'éditeur).</summary>
        public bool BarreOutilsVisible { get; set; }
        /// <summary>Version 5.1 : vue affichée par la barre d'activité (explorateur, recherche, insertion).</summary>
        public string VueLaterale { get; set; } = "explorateur";
        /// <summary>Version 5.1 : dossier ouvert dans l'explorateur (arborescence).</summary>
        public string DossierExplorateur { get; set; }
        public bool DossierReplie { get; set; }
        /// <summary>Version 5.1 : fil d'Ariane au-dessus de l'éditeur.</summary>
        public bool FilArianeVisible { get; set; } = true;

        private const int MaxRecents = 10;

        public static string Chemin { get; } = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AlgoCraft", "preferences.json");

        public static Preferences Charger()
        {
            try
            {
                if (File.Exists(Chemin))
                    return JsonSerializer.Deserialize<Preferences>(File.ReadAllText(Chemin)) ?? new Preferences();
            }
            catch (Exception ex)
            {
                Journal.Avertir("Lecture des préférences (valeurs par défaut utilisées)", ex);
            }
            return new Preferences();
        }

        public void Enregistrer()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Chemin));
                AlgoCraft.Core.Outils.FichierSur.Ecrire(Chemin, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
            }
            catch (Exception ex)
            {
                Journal.Avertir("Enregistrement des préférences", ex);
            }
        }

        public void AjouterRecent(string chemin)
        {
            if (string.IsNullOrEmpty(chemin)) return;
            FichiersRecents.RemoveAll(c => string.Equals(c, chemin, StringComparison.OrdinalIgnoreCase));
            FichiersRecents.Insert(0, chemin);
            if (FichiersRecents.Count > MaxRecents) FichiersRecents.RemoveRange(MaxRecents, FichiersRecents.Count - MaxRecents);
        }
    }
}

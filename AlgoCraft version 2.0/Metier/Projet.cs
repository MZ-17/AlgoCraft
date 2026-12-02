using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using AlgoCraft.Core.Outils;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Projet AlgoCraft (version 4.12) : un dossier qui regroupe un ou plusieurs algorithmes (.agc), un fichier
    /// LISEZ-MOI et le fichier de projet « Nom.agcproj » (JSON) qui garde le nom, la description, l'auteur
    /// et la liste des fichiers. Fichier › Ouvrir un projet rouvre tous ses fichiers d'un coup.
    /// </summary>
    public sealed class Projet
    {
        public string Nom { get; set; } = "";
        public string Description { get; set; } = "";
        public string Auteur { get; set; } = "";
        public DateTime Creation { get; set; } = DateTime.Now;
        /// <summary>« fr » ou « en » : langue des mots-clés des fichiers créés.</summary>
        public string Langue { get; set; } = "fr";
        public string Modele { get; set; } = "vide";
        /// <summary>Fichiers du projet, chemins relatifs au dossier du projet.</summary>
        public List<string> Fichiers { get; set; } = new List<string>();
        /// <summary>Fichier ouvert en premier.</summary>
        public string Principal { get; set; } = "";

        public const string Extension = ".agcproj";

        /// <summary>Dossier du projet (non enregistré dans le fichier).</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public string Dossier { get; private set; } = "";

        [System.Text.Json.Serialization.JsonIgnore]
        public string CheminFichierProjet => Path.Combine(Dossier, NomFichierValide(Nom) + Extension);

        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions { WriteIndented = true };

        /// <summary>Nom de fichier ou de dossier sans caractère interdit par Windows.</summary>
        public static string NomFichierValide(string nom)
        {
            var interdits = Path.GetInvalidFileNameChars().Concat(new[] { '<', '>', ':', '"', '/', '\\', '|', '?', '*' }).ToHashSet();
            var sb = new StringBuilder();
            foreach (char c in (nom ?? "").Trim()) sb.Append(interdits.Contains(c) ? '_' : c);
            string r = sb.ToString().Trim('.', ' ');
            return r.Length == 0 ? "MonProjet" : r;
        }

        /// <summary>
        /// Crée le dossier du projet et ses fichiers à partir d'un modèle. Le dossier « emplacement\Nom » doit être
        /// absent ou vide ; sinon une exception explique le problème (rien n'est écrasé).
        /// </summary>
        public static Projet Creer(string emplacement, ModelesProjet.Parametres p, ModelesProjet.Modele modele, bool lisezMoi)
        {
            string dossier = Path.Combine(emplacement, NomFichierValide(p.Nom));
            if (Directory.Exists(dossier) && Directory.EnumerateFileSystemEntries(dossier).Any())
                throw new IOException(Libelles.Tr($"Le dossier « {dossier} » existe déjà et n'est pas vide : choisissez un autre nom ou un autre emplacement.",
                                                  $"The folder \"{dossier}\" already exists and is not empty: choose another name or location."));
            Directory.CreateDirectory(dossier);
            var fichiers = modele.Fichiers(p);
            var projet = new Projet
            {
                Nom = p.Nom.Trim(), Description = p.Description?.Trim() ?? "", Auteur = p.Auteur?.Trim() ?? "",
                Creation = DateTime.Now, Langue = p.Anglais ? "en" : "fr", Modele = modele.Cle, Dossier = dossier
            };
            foreach (var (nom, code) in fichiers)
            {
                File.WriteAllText(Path.Combine(dossier, nom), code.Replace("\n", "\r\n"), new UTF8Encoding(true));
                projet.Fichiers.Add(nom);
            }
            projet.Principal = projet.Fichiers.FirstOrDefault() ?? "";
            if (lisezMoi)
            {
                string nomLisezMoi = p.Anglais ? "README.md" : "LISEZMOI.md";
                File.WriteAllText(Path.Combine(dossier, nomLisezMoi), ModelesProjet.LisezMoi(p, modele, projet.Fichiers), new UTF8Encoding(false));
            }
            projet.Enregistrer();
            return projet;
        }

        public void Enregistrer() => File.WriteAllText(CheminFichierProjet, JsonSerializer.Serialize(this, Options), new UTF8Encoding(false));

        /// <summary>Lit un fichier .agcproj ; les fichiers absents du disque sont ignorés.</summary>
        public static Projet Ouvrir(string chemin)
        {
            var p = JsonSerializer.Deserialize<Projet>(File.ReadAllText(chemin)) ?? new Projet();
            p.Dossier = Path.GetDirectoryName(Path.GetFullPath(chemin)) ?? "";
            if (string.IsNullOrWhiteSpace(p.Nom)) p.Nom = Path.GetFileNameWithoutExtension(chemin);
            // Projet sans liste de fichiers (copié à la main) : tous les .agc du dossier
            if (p.Fichiers.Count == 0)
                p.Fichiers = Directory.EnumerateFiles(p.Dossier, "*.agc").Select(Path.GetFileName).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
            return p;
        }

        /// <summary>Chemins complets des fichiers existants, le principal en dernier (il reste affiché).</summary>
        public IEnumerable<string> CheminsAOuvrir()
        {
            var existants = Fichiers.Select(f => Path.Combine(Dossier, f)).Where(File.Exists).ToList();
            string principal = string.IsNullOrEmpty(Principal) ? null : Path.Combine(Dossier, Principal);
            foreach (var c in existants.Where(c => !string.Equals(c, principal, StringComparison.OrdinalIgnoreCase))) yield return c;
            if (principal != null && File.Exists(principal)) yield return principal;
        }
    }
}

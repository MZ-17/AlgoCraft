using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using AlgoCraft.Core.Diagnostics;

namespace AlgoCraft.Core.Execution
{
    /// <summary>
    /// Version 5 — fichiers texte des algorithmes (LireFichier, LignesFichier, EcrireFichier, AjouterFichier, FichierExiste).
    ///
    /// Sécurité : un algorithme d'élève ne doit jamais pouvoir lire ou abîmer d'autres fichiers de l'ordinateur.
    ///  • seuls des chemins relatifs sont acceptés, résolus dans le dossier de l'algorithme (et ses sous-dossiers) ;
    ///    « .. », les chemins absolus, les lecteurs (C:), les chemins réseau et les liens qui sortent du dossier sont refusés ;
    ///  • seules des extensions de fichiers texte sont permises (.txt, .csv, .dat, .json, .md, .log) ;
    ///  • lecture limitée à 2 Mo par fichier, écriture à 5 Mo et 100 fichiers différents par exécution.
    /// </summary>
    internal sealed class AccesFichiers
    {
        private static readonly HashSet<string> ExtensionsPermises = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { ".txt", ".csv", ".dat", ".json", ".md", ".log" };
        private const long LectureMax = 2 * 1024 * 1024;
        private const long EcritureMaxTotale = 5 * 1024 * 1024;
        private const int FichiersEcritsMax = 100;

        private readonly string _dossier;
        private readonly bool _anglais;
        private long _octetsEcrits;
        private readonly HashSet<string> _fichiersEcrits = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Encoding Utf8 = new UTF8Encoding(false);

        public AccesFichiers(string dossier, bool anglais)
        {
            _dossier = string.IsNullOrWhiteSpace(dossier) ? null : Path.GetFullPath(dossier);
            _anglais = anglais;
        }

        private string T(string fr, string en) => _anglais ? en : fr;

        /// <summary>Chemin complet et sûr, ou ErreurExecution expliquant le refus.</summary>
        public string Resoudre(string nom, Position p)
        {
            if (_dossier == null)
                throw new ErreurExecution(p, T("Les fichiers sont lus et écrits dans le dossier de l'algorithme : enregistrez d'abord votre algorithme.",
                                              "Files are read and written in the algorithm's folder: save your algorithm first."));
            nom = (nom ?? "").Trim();
            if (nom.Length == 0)
                throw new ErreurExecution(p, T("Nom de fichier vide.", "Empty file name."), T("Exemple : LireFichier(\"notes.txt\")", "Example: ReadFile(\"notes.txt\")"));
            if (nom.Length > 200 || nom.IndexOfAny(Path.GetInvalidPathChars()) >= 0 || nom.Contains(':') || nom.StartsWith("/") || nom.StartsWith("\\") || Path.IsPathRooted(nom))
                throw new ErreurExecution(p, T($"« {nom} » n'est pas permis : donnez un nom de fichier relatif au dossier de l'algorithme.",
                                              $"\"{nom}\" is not allowed: give a file name relative to the algorithm's folder."),
                    T("Exemple : \"donnees.txt\" ou \"donnees/notes.csv\"", "Example: \"data.txt\" or \"data/marks.csv\""));
            var morceaux = nom.Replace('\\', '/').Split('/');
            if (morceaux.Any(m => m == ".." || m == "." || m.Length == 0))
                throw new ErreurExecution(p, T($"« {nom} » sort du dossier de l'algorithme : « .. » n'est pas permis.", $"\"{nom}\" leaves the algorithm's folder: \"..\" is not allowed."));
            string ext = Path.GetExtension(nom);
            if (!ExtensionsPermises.Contains(ext))
                throw new ErreurExecution(p, T($"Extension « {ext} » refusée : seuls les fichiers texte sont permis ({string.Join(", ", ExtensionsPermises)}).",
                                              $"Extension \"{ext}\" refused: only text files are allowed ({string.Join(", ", ExtensionsPermises)})."));
            string complet = Path.GetFullPath(Path.Combine(_dossier, Path.Combine(morceaux)));
            string racine = _dossier.EndsWith(Path.DirectorySeparatorChar.ToString()) ? _dossier : _dossier + Path.DirectorySeparatorChar;
            if (!complet.StartsWith(racine, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
                throw new ErreurExecution(p, T($"« {nom} » sort du dossier de l'algorithme.", $"\"{nom}\" leaves the algorithm's folder."));
            // Lien symbolique (ou jonction) vers l'extérieur : refusé
            var info = new FileInfo(complet);
            if (info.Exists && info.LinkTarget != null)
                throw new ErreurExecution(p, T($"« {nom} » est un lien : il n'est pas permis.", $"\"{nom}\" is a link: it is not allowed."));
            return complet;
        }

        public string Lire(string nom, Position p)
        {
            string chemin = Resoudre(nom, p);
            if (!File.Exists(chemin))
                throw new ErreurExecution(p, T($"Le fichier « {nom} » n'existe pas dans le dossier de l'algorithme.", $"The file \"{nom}\" does not exist in the algorithm's folder."),
                    T("Vérifiez son nom, ou testez d'abord avec FichierExiste.", "Check its name, or test first with FileExists."));
            if (new FileInfo(chemin).Length > LectureMax)
                throw new ErreurExecution(p, T($"Le fichier « {nom} » est trop gros (2 Mo au maximum).", $"The file \"{nom}\" is too big (2 MB at most)."));
            try { return File.ReadAllText(chemin, Encoding.UTF8).Replace("\r\n", "\n"); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            { throw new ErreurExecution(p, T($"Impossible de lire « {nom} » : {ex.Message}", $"Cannot read \"{nom}\": {ex.Message}")); }
        }

        public List<string> Lignes(string nom, Position p)
        {
            string texte = Lire(nom, p);
            var lignes = texte.Split('\n').ToList();
            if (lignes.Count > 0 && lignes[lignes.Count - 1].Length == 0) lignes.RemoveAt(lignes.Count - 1);   // retour à la ligne final
            return lignes;
        }

        public void Ecrire(string nom, string texte, bool ajouter, Position p)
        {
            string chemin = Resoudre(nom, p);
            texte ??= "";
            if (ajouter) texte += "\n";
            long taille = Utf8.GetByteCount(texte);
            if (_octetsEcrits + taille > EcritureMaxTotale)
                throw new ErreurExecution(p, T("Trop de données écrites dans des fichiers (5 Mo au maximum par exécution).", "Too much data written to files (5 MB at most per run)."));
            if (!_fichiersEcrits.Contains(chemin) && _fichiersEcrits.Count >= FichiersEcritsMax)
                throw new ErreurExecution(p, T("Trop de fichiers différents écrits (100 au maximum par exécution).", "Too many different files written (100 at most per run)."));
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(chemin));
                if (ajouter) File.AppendAllText(chemin, texte, Utf8);
                else File.WriteAllText(chemin, texte, Utf8);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            { throw new ErreurExecution(p, T($"Impossible d'écrire « {nom} » : {ex.Message}", $"Cannot write \"{nom}\": {ex.Message}")); }
            _octetsEcrits += taille;
            _fichiersEcrits.Add(chemin);
        }

        public bool Existe(string nom, Position p) => File.Exists(Resoudre(nom, p));
    }
}

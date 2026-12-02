using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Version 5.1 — icônes des fichiers AlgoCraft dans l'application (liste Projet, onglets de l'éditeur) :
    /// les mêmes que dans l'Explorateur Windows et VS Code (Resources\FileIcons\agc.ico, agcexo.ico).
    /// Chaque image est lue une seule fois par taille, puis gardée en cache.
    /// </summary>
    public static class IconesFichiers
    {
        private static readonly Dictionary<string, Image> _cache = new Dictionary<string, Image>();

        /// <summary>Icône du fichier d'après son extension (.agc, .agcexo), ou null pour un autre fichier.</summary>
        public static Image Pour(string nomFichier, int taille = 16)
        {
            string ext = Path.GetExtension(nomFichier ?? "").ToLowerInvariant();
            // Un nouveau fichier sans nom (« Sans titre ») est un algorithme : même icône que .agc
            string ico = ext == ".agcexo" ? "agcexo.ico" : (ext == ".agc" || ext == "" ? "agc.ico" : null);
            if (ico == null) return null;
            string cle = ico + "|" + taille;
            lock (_cache)
            {
                if (_cache.TryGetValue(cle, out var img)) return img;
                try
                {
                    string chemin = Path.Combine(AppContext.BaseDirectory, "Resources", "FileIcons", ico);
                    img = File.Exists(chemin) ? new Icon(chemin, taille, taille).ToBitmap() : null;
                }
                catch (Exception ex) { Journal.Avertir("Icône de fichier", ex); img = null; }
                _cache[cle] = img;
                return img;
            }
        }
    }
}

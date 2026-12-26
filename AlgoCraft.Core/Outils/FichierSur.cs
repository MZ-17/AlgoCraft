using System;
using System.IO;
using System.Text;

namespace AlgoCraft.Core.Outils
{
    /// <summary>
    /// Enregistrement sans risque de perte. File.WriteAllText vide d'abord le fichier puis le remplit : si l'ordinateur
    /// s'éteint entre les deux, le travail est perdu. Ici le texte est écrit dans une copie à côté, forcé sur le disque,
    /// puis la copie remplace l'original d'un seul coup : on a toujours soit l'ancien fichier, soit le nouveau, entier.
    /// </summary>
    public static class FichierSur
    {
        /// <summary>Enregistre en UTF-8 sans marque d'ordre des octets.</summary>
        public static void Ecrire(string chemin, string texte) => Ecrire(chemin, texte, new UTF8Encoding(false));

        public static void Ecrire(string chemin, string texte, Encoding encodage)
        {
            chemin = Path.GetFullPath(chemin);
            var info = new FileInfo(chemin);
            // Lecture seule : même erreur qu'avec File.WriteAllText. Lien : on suit le lien au lieu de le remplacer.
            if (info.Exists && (info.IsReadOnly || info.LinkTarget != null)) { File.WriteAllText(chemin, texte, encodage); return; }

            string copie = chemin + "." + Guid.NewGuid().ToString("N").Substring(0, 8) + ".tmp";
            try
            {
                using (var flux = new FileStream(copie, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    using (var w = new StreamWriter(flux, encodage, 4096, leaveOpen: true)) w.Write(texte ?? "");
                    flux.Flush(flushToDisk: true);
                }
                if (File.Exists(chemin)) File.Replace(copie, chemin, null);   // garde les droits et la date de création
                else File.Move(copie, chemin);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or PlatformNotSupportedException)
            {
                // Dossier où l'on ne peut pas créer de fichier, disque réseau sans remplacement… : écriture directe.
                // La copie n'est supprimée qu'ensuite : si l'écriture directe échoue, le texte existe encore dans la copie.
                File.WriteAllText(chemin, texte, encodage);
            }
            try { File.Delete(copie); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { /* sans gravité */ }
        }
    }
}

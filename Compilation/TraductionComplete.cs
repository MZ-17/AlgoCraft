using System.Linq;
using System.Text;
using AlgoCraft.Core.Generation;

namespace Compilation
{
    /// <summary>
    /// Chaîne complète de traduction d'un algorithme vers un langage cible.
    /// L'algorithme est analysé une seule fois (lexer → parser → analyse sémantique), puis le générateur
    /// du langage parcourt l'arbre : plus de traduction ligne à ligne ni de post-traitement du texte.
    /// </summary>
    public static class TraductionComplete
    {
        /// <summary>
        /// Code traduit, prêt à être compilé ; si l'algorithme contient des erreurs, renvoie un commentaire
        /// (dans la syntaxe du langage cible) qui les liste avec leur ligne et leur colonne.
        /// </summary>
        public static string Traduire(string codeAlgo, string langageCible)
        {
            if (string.IsNullOrWhiteSpace(codeAlgo)) return string.Empty;
            var r = Traducteur.Traduire(codeAlgo, langageCible);
            if (r.Reussi) return r.Code;

            string c = r.Langage == "Python" ? "# " : "// ";
            var sb = new StringBuilder();
            sb.AppendLine($"{c}Traduction en {r.Langage} impossible : l'algorithme contient des erreurs.");
            sb.AppendLine($"{c}Corrigez-les puis relancez la traduction.");
            sb.AppendLine(c.TrimEnd());
            foreach (var e in r.Diagnostics.Where(d => d.Gravite == AlgoCraft.Core.Diagnostics.Gravite.Erreur))
                sb.AppendLine(c + e);
            return sb.ToString();
        }

        /// <summary>Vrai si l'algorithme peut être traduit (aucune erreur).</summary>
        public static bool PeutTraduire(string codeAlgo, string langageCible) => Traducteur.Traduire(codeAlgo, langageCible).Reussi;
    }
}

using System;
using System.Text;
using System.Text.RegularExpressions;

namespace Compilation
{
    /// <summary>
    /// Chaîne complète de traduction d'un algorithme vers un langage cible :
    /// traduction, post-traitement, réindentation. Indépendante de l'interface (testable).
    /// </summary>
    public static class TraductionComplete
    {
        public static string Traduire(string codeAlgo, string langageCible)
        {
            if (string.IsNullOrWhiteSpace(codeAlgo)) return string.Empty;
            var gestionnaire = new GestionnaireTraduction();
            string sortie;

            // Pour JavaScript, la traduction en bloc donne un meilleur résultat
            if (string.Equals(langageCible, "JavaScript", StringComparison.OrdinalIgnoreCase))
            {
                try { sortie = gestionnaire.Traduire(codeAlgo, "JavaScript"); }
                catch { sortie = string.Empty; }
            }
            else
            {
                sortie = AssemblerLignes(gestionnaire, codeAlgo, langageCible, true);
            }

            try
            {
                sortie = CodePostProcessor.PostProcess(sortie, langageCible);
                sortie = AjouterReturnMain(sortie, langageCible);
            }
            catch
            {
                // un post-traitement raté ne doit pas faire perdre la traduction
            }

            sortie = Reindenter(sortie, langageCible);

            // Repli : traduction ligne par ligne brute si le résultat est vide
            if (string.IsNullOrWhiteSpace(sortie))
                sortie = AssemblerLignes(gestionnaire, codeAlgo, langageCible, false);

            return sortie;
        }

        private static string AssemblerLignes(GestionnaireTraduction gestionnaire, string codeAlgo, string langage, bool ignorerCommentaires)
        {
            var lignes = gestionnaire.TraduireParInstructionVers(codeAlgo, langage);
            var sb = new StringBuilder();
            int debut = 0;

            // Première entrée sans ligne source = en-têtes (includes, imports...)
            if (lignes.Count > 0 && string.IsNullOrWhiteSpace(lignes[0].Item1) && !string.IsNullOrWhiteSpace(lignes[0].Item2))
            {
                sb.AppendLine(lignes[0].Item2);
                debut = 1;
            }

            for (int i = debut; i < lignes.Count; i++)
            {
                string traduction = lignes[i].Item2 ?? string.Empty;
                if (string.IsNullOrWhiteSpace(traduction)) continue;
                if (ignorerCommentaires && traduction.TrimStart().StartsWith("//")) continue;
                sb.AppendLine(traduction);
            }
            return sb.ToString();
        }

        // En C et C++, main doit se terminer par return 0
        private static string AjouterReturnMain(string code, string langage)
        {
            bool estC = string.Equals(langage, "C", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(langage, "C++", StringComparison.OrdinalIgnoreCase);
            if (!estC || code.IndexOf("int main", StringComparison.OrdinalIgnoreCase) < 0 ||
                code.IndexOf("return 0;", StringComparison.OrdinalIgnoreCase) >= 0)
                return code;

            int derniereAccolade = code.LastIndexOf('}');
            if (derniereAccolade <= 0)
                return code + "\n\nint main() {\n    return 0;\n}\n";
            return code.Substring(0, derniereAccolade).TrimEnd() + "\n    return 0;\n" + code.Substring(derniereAccolade);
        }

        public static string Reindenter(string code, string langage)
        {
            if (string.IsNullOrWhiteSpace(code)) return code;
            try
            {
                if (string.Equals(langage, "Python", StringComparison.OrdinalIgnoreCase))
                    return ReindenterPython(code);
                return ReindenterAccolades(code);
            }
            catch
            {
                return code;
            }
        }

        private static string ReindenterPython(string code)
        {
            var sb = new StringBuilder();
            int niveau = 0;
            foreach (string brut in code.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n'))
            {
                string ligne = brut.Trim();
                if (ligne.Length == 0) { sb.AppendLine(); continue; }
                if (Regex.IsMatch(ligne, "^(elif |else:|except|finally:)"))
                    niveau = Math.Max(0, niveau - 1);
                sb.AppendLine(new string(' ', niveau * 4) + ligne);
                if (ligne.EndsWith(":")) niveau++;
            }
            return sb.ToString();
        }

        // Indentation d'après le solde des accolades de chaque ligne (hors chaînes et caractères)
        private static string ReindenterAccolades(string code)
        {
            var sb = new StringBuilder();
            int niveau = 0;
            foreach (string brut in code.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n'))
            {
                string ligne = brut.Trim();
                if (ligne.Length == 0) { sb.AppendLine(); continue; }

                int ouvrantes = 0, fermantes = 0, fermantesEnTete = 0;
                bool enTete = true;
                char guillemet = '\0';
                for (int i = 0; i < ligne.Length; i++)
                {
                    char c = ligne[i];
                    if (guillemet != '\0')
                    {
                        if (c == '\\') i++;
                        else if (c == guillemet) guillemet = '\0';
                        continue;
                    }
                    if (c == '/' && i + 1 < ligne.Length && ligne[i + 1] == '/') break;
                    if (c == '"' || c == '\'' || c == '`') { guillemet = c; enTete = false; continue; }
                    if (c == '{') { ouvrantes++; enTete = false; }
                    else if (c == '}') { fermantes++; if (enTete) fermantesEnTete++; }
                    else if (!char.IsWhiteSpace(c) && c != ')' && c != ';') enTete = false;
                }

                niveau = Math.Max(0, niveau - fermantesEnTete);
                sb.AppendLine(new string(' ', niveau * 4) + ligne);
                niveau = Math.Max(0, niveau + ouvrantes - (fermantes - fermantesEnTete));
            }
            return sb.ToString();
        }
    }
}

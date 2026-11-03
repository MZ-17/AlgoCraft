using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Compilation
{
    public class JavaTraducteur : ILangageTraducteur
    {
        public string NomLangage { get { return "Java"; } }
        public string ExtensionFichier { get { return ".java"; } }

        private readonly Dictionary<string, string> _typesAlgoVersJava = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            {"entier", "int"}, {"int", "int"},
            {"reel", "double"}, {"double", "double"},
            {"chaine", "String"}, {"string", "String"},
            {"booleen", "boolean"}, {"bool", "boolean"},
            {"caractere", "char"}, {"char", "char"},
            {"void", "void"}
        };

        private readonly string _classePrincipale = "ProgrammePrincipal";
        private readonly string _enteteCommentaire = "// Code généré automatiquement par AlgoCraft - Traducteur Java";

        public string Traduire(string codeAlgo)
        {
            try
            {
                string codeNettoye = NormaliserCode(codeAlgo);
                string[] lignes = codeNettoye.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);

                // Structures pour l'analyse
                var analyseur = new AnalyseurJava();
                var resultatAnalyse = analyseur.AnalyserCode(lignes);

                return GenererCodeJavaComplet(resultatAnalyse, lignes);
            }
            catch (Exception ex)
            {
                return "// Erreur de traduction Java: " + ex.Message + "\n// " + ex.StackTrace;
            }
        }

        private string NormaliserCode(string code)
        {
            return code.Replace("\r\n", "\n")
                      .Replace("\r", "\n")
                      .Replace("\t", "    ")
                      .Trim();
        }

        private string GenererCodeJavaComplet(ResultatAnalyse analyse, string[] lignesOriginales)
        {
            StringBuilder code = new StringBuilder();

            // En-tête
            code.AppendLine(_enteteCommentaire);
            code.AppendLine("import java.util.Scanner;");
            code.AppendLine("import java.util.InputMismatchException;");
            code.AppendLine();

            // Classe principale
            code.AppendLine($"public class {_classePrincipale} {{");
            code.AppendLine("    private static Scanner scanner = new Scanner(System.in);");
            code.AppendLine();

            // Structures
            if (analyse.Structures.Count > 0)
            {
                code.AppendLine("    // === CLASSES STRUCTURE ===");
                foreach (var structure in analyse.Structures.Values)
                {
                    code.AppendLine(GenererClasseStructure(structure));
                    code.AppendLine();
                }
            }

            // Fonctions
            if (analyse.Fonctions.Count > 0)
            {
                code.AppendLine("    // === FONCTIONS ===");
                foreach (var fonction in analyse.Fonctions.Values)
                {
                    code.AppendLine(GenererFonctionJava(fonction));
                    code.AppendLine();
                }
            }

            // Méthode main
            code.AppendLine("    // === PROGRAMME PRINCIPAL ===");
            code.AppendLine("    public static void main(String[] args) {");

            string corpsPrincipal = GenererCorpsPrincipal(lignesOriginales, analyse);
            code.AppendLine(corpsPrincipal);

            code.AppendLine("        scanner.close();");
            code.AppendLine("    }"); // fin main
            code.AppendLine("}"); // fin classe

            return code.ToString();
        }

        private string GenererClasseStructure(StructureInfo structure)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"    public static class {structure.Nom} {{");

            // Champs
            foreach (var champ in structure.Champs)
            {
                sb.AppendLine($"        public {champ.Type} {champ.Nom};");
            }

            if (structure.Champs.Count > 0)
            {
                sb.AppendLine();
                // Constructeur par défaut
                sb.AppendLine($"        public {structure.Nom}() {{");
                foreach (var champ in structure.Champs)
                {
                    sb.AppendLine($"            this.{champ.Nom} = {GetValeurParDefaut(champ.Type)};");
                }
                sb.AppendLine("        }");
            }

            sb.AppendLine("    }");
            return sb.ToString();
        }

        private string GenererFonctionJava(FonctionInfo fonction)
        {
            StringBuilder sb = new StringBuilder();

            // Paramètres
            var parametres = fonction.Parametres.Select(p => $"{p.Type} {p.Nom}");
            string listeParams = string.Join(", ", parametres);

            sb.AppendLine($"    public static {fonction.TypeRetour} {fonction.Nom}({listeParams}) {{");

            if (fonction.Body.Count > 0)
            {
                var trad = new TraducteurLignesJava(new ResultatAnalyse());
                foreach (var ligneFonction in fonction.Body)
                {
                    if (string.IsNullOrWhiteSpace(ligneFonction)) { sb.AppendLine("        "); continue; }
                    string traduite = trad.TraduireLigne(ligneFonction);
                    if (string.IsNullOrEmpty(traduite)) traduite = "// " + ligneFonction;
                    sb.AppendLine("        " + traduite);
                }
                if (fonction.TypeRetour != "void" &&
                    !fonction.Body.Any(l => Regex.IsMatch(l.Trim(), @"^Retour(ne)?\b", RegexOptions.IgnoreCase)))
                {
                    sb.AppendLine($"        return {GetValeurParDefaut(fonction.TypeRetour)};");
                }
            }
            else if (fonction.TypeRetour != "void")
            {
                sb.AppendLine($"        return {GetValeurParDefaut(fonction.TypeRetour)};");
            }

            sb.AppendLine("    }");
            return sb.ToString();
        }

        private string GenererCorpsPrincipal(string[] lignes, ResultatAnalyse analyse)
        {
            StringBuilder corps = new StringBuilder();
            var traducteurLignes = new TraducteurLignesJava(analyse);

            bool dansFonction = false;
            bool dansStructure = false;

            foreach (string ligneBrute in lignes)
            {
                string ligne = ligneBrute.Trim();

                // Ignorer les sections de définition
                if (ligne.StartsWith("Structure ") || dansStructure)
                {
                    if (ligne == "FinStructure") dansStructure = false;
                    else if (ligne.StartsWith("Structure ")) dansStructure = true;
                    continue;
                }

                if (ligne.StartsWith("Fonction ") || ligne.StartsWith("Procedure ") || dansFonction)
                {
                    if (ligne == "FinFonction" || ligne == "FinProcedure") dansFonction = false;
                    else if (ligne.StartsWith("Fonction ") || ligne.StartsWith("Procedure ")) dansFonction = true;
                    continue;
                }

                // Ignorer les mots-clés de structure
                if (ligne.StartsWith("Algorithme", StringComparison.OrdinalIgnoreCase) ||
                    ligne.Equals("Debut", StringComparison.OrdinalIgnoreCase) ||
                    ligne.Equals("Fin", StringComparison.OrdinalIgnoreCase) ||
                    ligne.Equals("Variables", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (string.IsNullOrWhiteSpace(ligne) || ligne.StartsWith("//"))
                {
                    if (!string.IsNullOrWhiteSpace(ligne))
                        corps.AppendLine("        " + ligne);
                    continue;
                }

                // Traduire les lignes du programme principal
                string ligneTraduite = traducteurLignes.TraduireLigne(ligne);
                if (string.IsNullOrEmpty(ligneTraduite))
                {
                    // Fallback minimal : essayer d'hydrater les affectations simples
                    if (ligne.Contains("<-"))
                    {
                        var parts = ligne.Split(new[] { "<-" }, 2, StringSplitOptions.None);
                        string gauche = parts[0].Trim();
                        string droite = parts[1].Trim();
                        ligneTraduite = $"{gauche} = {droite};";
                    }
                    else
                    {
                        ligneTraduite = ligne + ";";
                    }
                }
                corps.AppendLine("        " + ligneTraduite);
            }

            return corps.ToString();
        }

        private string GetValeurParDefaut(string type)
        {
            switch (type.ToLower())
            {
                case "int": return "0";
                case "double": return "0.0";
                case "boolean": return "false";
                case "string": return "\"\"";
                case "char": return "'\\0'";
                default: return "null";
            }
        }

        // Classe d'analyse pour une meilleure organisation
        private class AnalyseurJava
        {
            public ResultatAnalyse AnalyserCode(string[] lignes)
            {
                var resultat = new ResultatAnalyse();
                StructureInfo structureCourante = null;
                FonctionInfo fonctionCourante = null;
                bool dansStructure = false;
                bool dansFonction = false;

                foreach (string ligne in lignes)
                {
                    string ligneTrim = ligne.Trim();
                    if (string.IsNullOrWhiteSpace(ligneTrim) || ligneTrim.StartsWith("//")) continue;

                    // Structures
                    if (Regex.IsMatch(ligneTrim, @"^Structure\s+\w+", RegexOptions.IgnoreCase))
                    {
                        dansStructure = true;
                        string nom = ligneTrim.Substring(9).Trim();
                        structureCourante = new StructureInfo { Nom = nom };
                        resultat.Structures[nom] = structureCourante;
                        continue;
                    }

                    if (ligneTrim == "FinStructure")
                    {
                        dansStructure = false;
                        structureCourante = null;
                        continue;
                    }

                    if (dansStructure && structureCourante != null && ligneTrim.Contains(":"))
                    {
                        var parts = ligneTrim.Split(':');
                        if (parts.Length >= 2)
                        {
                            string nomChamp = parts[0].Trim();
                            string typeAlgo = parts[1].Trim();
                            string typeJava = ConvertirType(typeAlgo);
                            structureCourante.Champs.Add(new ChampStructure { Nom = nomChamp, Type = typeJava });
                        }
                        continue;
                    }

                    // Fonctions
                    if (Regex.IsMatch(ligneTrim, @"^(Fonction|Procedure)\s+", RegexOptions.IgnoreCase))
                    {
                        dansFonction = true;
                        fonctionCourante = AnalyserSignatureFonction(ligneTrim);
                        if (fonctionCourante != null)
                        {
                            resultat.Fonctions[fonctionCourante.Nom] = fonctionCourante;
                        }
                        continue;
                    }

                    if (ligneTrim == "FinFonction" || ligneTrim == "FinProcedure")
                    {
                        dansFonction = false;
                        fonctionCourante = null;
                        continue;
                    }

                    // Collecter les lignes du corps de la fonction courante
                    if (dansFonction && fonctionCourante != null)
                    {
                        if (!ligneTrim.Equals("DebutFonction", StringComparison.OrdinalIgnoreCase) &&
                            !ligneTrim.Equals("DebutProcedure", StringComparison.OrdinalIgnoreCase))
                        {
                            fonctionCourante.Body.Add(ligneTrim);
                        }
                        continue;
                    }

                    // Variables globales (hors structures/fonctions)
                    if (!dansStructure && !dansFonction && ligneTrim.Contains(":") && !ligneTrim.Contains("("))
                    {
                        AnalyserDeclarationVariable(ligneTrim, resultat.Variables, resultat.Structures);
                    }
                }

                return resultat;
            }

            private FonctionInfo AnalyserSignatureFonction(string ligne)
            {
                var match = Regex.Match(ligne,
                    @"^(Fonction|Procedure)\s+(\w+)\s*\((.*?)\)\s*(?:\:\s*(\w+))?$",
                    RegexOptions.IgnoreCase);

                if (!match.Success) return null;

                string typeFonction = match.Groups[1].Value;
                string nom = match.Groups[2].Value;
                string parametres = match.Groups[3].Value;
                string retour = match.Groups[4].Success ? match.Groups[4].Value :
                               (typeFonction == "Fonction" ? "int" : "void");

                var fonction = new FonctionInfo
                {
                    Nom = nom,
                    TypeRetour = ConvertirType(retour)
                };

                if (!string.IsNullOrWhiteSpace(parametres))
                {
                    var paramsList = parametres.Split(',');
                    foreach (var param in paramsList)
                    {
                        var paramMatch = Regex.Match(param.Trim(),
                            @"^(\w+)\s*:\s*(\w+)$",
                            RegexOptions.IgnoreCase);

                        if (paramMatch.Success)
                        {
                            fonction.Parametres.Add(new ParametreFonction
                            {
                                Nom = paramMatch.Groups[1].Value,
                                Type = ConvertirType(paramMatch.Groups[2].Value)
                            });
                        }
                    }
                }

                return fonction;
            }

            private void AnalyserDeclarationVariable(string ligne,
                                                   Dictionary<string, VariableInfo> variables,
                                                   Dictionary<string, StructureInfo> structures)
            {
                // Variable simple
                var match = Regex.Match(ligne, @"^(\w+)\s*:\s*(\w+)$");
                if (match.Success)
                {
                    string nom = match.Groups[1].Value;
                    string typeAlgo = match.Groups[2].Value;
                    string typeJava = ConvertirType(typeAlgo);

                    variables[nom] = new VariableInfo
                    {
                        Type = typeJava,
                        EstStructure = structures.ContainsKey(typeAlgo)
                    };
                }
            }

            private string ConvertirType(string typeAlgo)
            {
                var types = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    {"entier", "int"}, {"reel", "double"}, {"chaine", "String"},
                    {"booleen", "boolean"}, {"caractere", "char"}, {"void", "void"}
                };

                return types.ContainsKey(typeAlgo) ? types[typeAlgo] : typeAlgo;
            }
        }

        // Classe pour la traduction ligne par ligne
        private class TraducteurLignesJava
        {
            private readonly ResultatAnalyse _analyse;
            private readonly Stack<string> _blocsOuverts = new Stack<string>();

            public TraducteurLignesJava(ResultatAnalyse analyse)
            {
                _analyse = analyse;
            }

            public string TraduireLigne(string ligne)
            {
                if (string.IsNullOrWhiteSpace(ligne)) return "";
                if (ligne.StartsWith("//")) return ligne;

                // Déclaration de variable
                if (ligne.Contains(":") && !ligne.Contains("(") && !ligne.Contains("<-"))
                {
                return Compilation.TranslationUtils.TranslateVariableDeclaration(ligne, "Java");
                }

                // Array assignment handling
                var arrAssign = Compilation.TranslationUtils.TranslateArrayAssignment(ligne, "java");
                if (!string.IsNullOrEmpty(arrAssign)) return arrAssign;

                // Lire
                if (ligne.StartsWith("Lire(", StringComparison.OrdinalIgnoreCase))
                {
                    return TraduireLire(ligne);
                }

                // Ecrire
                if (ligne.StartsWith("Ecrire(", StringComparison.OrdinalIgnoreCase))
                {
                    return TraduireEcrire(ligne);
                }

                // Si...Alors
                if (Regex.IsMatch(ligne, @"^Si\s+.*\s+Alors$", RegexOptions.IgnoreCase))
                {
                    _blocsOuverts.Push("si");
                    string condition = ExtraireConditionSi(ligne);
                    return $"if ({NormaliserCondition(condition)}) {{";
                }

                if (ligne.Equals("Sinon", StringComparison.OrdinalIgnoreCase))
                {
                    return "} else {";
                }

                if (ligne.Equals("FinSi", StringComparison.OrdinalIgnoreCase))
                {
                    if (_blocsOuverts.Count > 0 && _blocsOuverts.Peek() == "si")
                        _blocsOuverts.Pop();
                    return "}";
                }

                // Pour...Faire — accepte : i <- 1 à N, i allant de 1 à N, i de 1 à N (avec à ou a)
                var matchPour = Regex.Match(ligne,
                    @"^Pour\s+(\w+)\s*(?:<-\s*|allant\s+de\s+|de\s+)(.+?)\s+(?:à|a)\s+(.+?)(?:\s+Pas\s+(.+?))?\s+Faire$",
                    RegexOptions.IgnoreCase);
                if (matchPour.Success)
                {
                    _blocsOuverts.Push("pour");
                    string variable = matchPour.Groups[1].Value;
                    string debut = matchPour.Groups[2].Value.Trim();
                    string fin = matchPour.Groups[3].Value.Trim();
                    string pas = matchPour.Groups[4].Success ? matchPour.Groups[4].Value.Trim() : null;

                    // Déclarer la variable si elle n'existe pas
                    if (!_analyse.Variables.ContainsKey(variable))
                    {
                        _analyse.Variables[variable] = new VariableInfo { Type = "int" };
                    }

                    if (!string.IsNullOrEmpty(pas))
                    {
                        return $"for (int {variable} = {debut}; {variable} <= {fin}; {variable} += {pas}) {{";
                    }

                    // Détecter sens descendant si les bornes sont numériques
                    double dVal, fVal;
                    if (double.TryParse(debut, out dVal) && double.TryParse(fin, out fVal) && dVal > fVal)
                        return $"for (int {variable} = {debut}; {variable} >= {fin}; {variable}--) {{";

                    return $"for (int {variable} = {debut}; {variable} <= {fin}; {variable}++) {{";
                }

                if (ligne.Equals("FinPour", StringComparison.OrdinalIgnoreCase))
                {
                    if (_blocsOuverts.Count > 0 && _blocsOuverts.Peek() == "pour")
                        _blocsOuverts.Pop();
                    return "}";
                }

                // TantQue...Faire / Tant que...Faire
                if (Regex.IsMatch(ligne, @"^Tant\s*que\s+.+\s+Faire$", RegexOptions.IgnoreCase))
                {
                    _blocsOuverts.Push("tantque");
                    string condition = ExtraireConditionTantQue(ligne);
                    return $"while ({NormaliserCondition(condition)}) {{";
                }

                if (ligne.Equals("FinTantQue", StringComparison.OrdinalIgnoreCase))
                {
                    if (_blocsOuverts.Count > 0 && _blocsOuverts.Peek() == "tantque")
                        _blocsOuverts.Pop();
                    return "}";
                }

                // Retour <- expr  ou  Retourne expr
                if (Regex.IsMatch(ligne, @"^Retour(?:ne)?\b", RegexOptions.IgnoreCase))
                {
                    var mArrow = Regex.Match(ligne, @"^Retour(?:ne)?\s*<-\s*(.+)$", RegexOptions.IgnoreCase);
                    if (mArrow.Success) return $"return {NormaliserCondition(mArrow.Groups[1].Value.Trim())};";
                    var mRet = Regex.Match(ligne, @"^Retour(?:ne)?\s+(.+)$", RegexOptions.IgnoreCase);
                    if (mRet.Success) return $"return {NormaliserCondition(mRet.Groups[1].Value.Trim())};";
                    return "return;";
                }

                // Affectation simple
                if (ligne.Contains("<-"))
                {
                    return TraduireAffectation(ligne);
                }

                // Appel de fonction
                var matchAppel = Regex.Match(ligne, @"^(\w+)\s*\((.*?)\)\s*;?$");
                if (matchAppel.Success && _analyse.Fonctions.ContainsKey(matchAppel.Groups[1].Value))
                {
                    string nomFonction = matchAppel.Groups[1].Value;
                    string args = matchAppel.Groups[2].Value;
                    return $"{nomFonction}({args});";
                }

                return $"// {ligne}";
            }

            private string TraduireDeclaration(string ligne)
            {
                // Variable simple
                var match = Regex.Match(ligne, @"^(\w+)\s*:\s*(\w+)$");
                if (match.Success)
                {
                    string nom = match.Groups[1].Value;
                    string typeAlgo = match.Groups[2].Value;
                    string typeJava = ConvertirType(typeAlgo);

                    _analyse.Variables[nom] = new VariableInfo { Type = typeJava };
                    return $"{typeJava} {nom} = {GetValeurParDefaut(typeJava)};";
                }

                // Tableau 1D
                var matchTab1D = Regex.Match(ligne, @"^(\w+)\s*:\s*tableau\s*\[\s*(\d+)\s*\]\s*de\s*(\w+)$", RegexOptions.IgnoreCase);
                if (matchTab1D.Success)
                {
                    string nom = matchTab1D.Groups[1].Value;
                    string taille = matchTab1D.Groups[2].Value;
                    string typeAlgo = matchTab1D.Groups[3].Value;
                    string typeJava = ConvertirType(typeAlgo);

                    _analyse.Variables[nom] = new VariableInfo { Type = $"{typeJava}[]", EstTableau = true };
                    return $"{typeJava}[] {nom} = new {typeJava}[{taille}];";
                }

                return $"// Déclaration non reconnue: {ligne}";
            }

            private string TraduireLire(string ligne)
            {
                string contenu = ExtraireContenuParentheses(ligne);
                if (string.IsNullOrEmpty(contenu)) return "// Lire() sans paramètre";

                if (_analyse.Variables.ContainsKey(contenu))
                {
                    string type = _analyse.Variables[contenu].Type;
                    return GenererCodeLire(contenu, type);
                }

                // Si la variable n'existe pas, la créer comme String
                _analyse.Variables[contenu] = new VariableInfo { Type = "String" };
                return $"String {contenu} = scanner.nextLine();";
            }

            private string GenererCodeLire(string variable, string type)
            {
                switch (type.ToLower())
                {
                    case "int":
                        return $"{variable} = scanner.nextInt();";
                    case "double":
                        return $"{variable} = scanner.nextDouble();";
                    case "boolean":
                        return $"{variable} = scanner.nextBoolean();";
                    case "string":
                        return $"{variable} = scanner.nextLine();";
                    default:
                        return $"{variable} = scanner.nextLine(); // Type: {type}";
                }
            }

            private string TraduireEcrire(string ligne)
            {
                string contenu = ExtraireContenuParentheses(ligne);
                if (string.IsNullOrEmpty(contenu)) return "System.out.println();";

                var parts = SplitTopLevel(contenu, ',').Select(p => NormaliserCondition(p.Trim())).ToList();
                if (parts.Count == 1)
                    return $"System.out.println({parts[0]});";

                // Concaténer avec + (les chaînes restent chaînes, les autres sont convertis via "")
                string concat = "\"\" + " + string.Join(" + ", parts);
                return $"System.out.println({concat});";
            }

            private List<string> SplitTopLevel(string s, char separator)
            {
                var res = new List<string>();
                if (string.IsNullOrEmpty(s)) return res;
                int depth = 0;
                StringBuilder cur = new StringBuilder();
                foreach (char c in s)
                {
                    if (c == '(') depth++;
                    else if (c == ')') depth = Math.Max(0, depth - 1);
                    if (c == separator && depth == 0) { res.Add(cur.ToString()); cur.Clear(); }
                    else cur.Append(c);
                }
                if (cur.Length > 0) res.Add(cur.ToString());
                return res;
            }

            private string TraduireAffectation(string ligne)
            {
                var parts = ligne.Split(new[] { "<-" }, 2, StringSplitOptions.None);
                if (parts.Length == 2)
                {
                    return $"{parts[0].Trim()} = {NormaliserCondition(parts[1].Trim())};";
                }
                return $"// Affectation non reconnue: {ligne}";
            }

            private string ExtraireConditionSi(string ligne)
            {
                return Regex.Replace(ligne, @"^Si\s+|\s+Alors$", "", RegexOptions.IgnoreCase).Trim();
            }

            private string ExtraireConditionTantQue(string ligne)
            {
                return Regex.Replace(ligne, @"^Tant\s*que\s+|\s+Faire$", "", RegexOptions.IgnoreCase).Trim();
            }

            private string ExtraireContenuParentheses(string ligne)
            {
                int debut = ligne.IndexOf('(');
                int fin = ligne.LastIndexOf(')');
                if (debut >= 0 && fin > debut)
                    return ligne.Substring(debut + 1, fin - debut - 1).Trim();
                return string.Empty;
            }

            private string NormaliserCondition(string condition)
            {
                if (string.IsNullOrWhiteSpace(condition)) return condition;

                // Remplacer <> par != en premier
                condition = condition.Replace("<>", "!=");

                // Remplacer = isolé par == sans toucher <=, >=, ==, !=
                condition = Regex.Replace(condition, @"(?<![<>!=])=(?!=)", "==");

                // Opérateurs logiques (mot entier)
                condition = Regex.Replace(condition, @"\bet\b", "&&", RegexOptions.IgnoreCase);
                condition = Regex.Replace(condition, @"\bou\b", "||", RegexOptions.IgnoreCase);
                condition = Regex.Replace(condition, @"\bnon\b\s*", "!", RegexOptions.IgnoreCase);
                condition = Regex.Replace(condition, @"\bmod\b", "%", RegexOptions.IgnoreCase);
                condition = Regex.Replace(condition, @"\bvrai\b", "true", RegexOptions.IgnoreCase);
                condition = Regex.Replace(condition, @"\bfaux\b", "false", RegexOptions.IgnoreCase);

                return condition;
            }

            private string ConvertirType(string typeAlgo)
            {
                var types = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    {"entier", "int"}, {"reel", "double"}, {"chaine", "String"},
                    {"booleen", "boolean"}, {"caractere", "char"}
                };

                return types.ContainsKey(typeAlgo) ? types[typeAlgo] : typeAlgo;
            }

            private string GetValeurParDefaut(string type)
            {
                switch (type.ToLower())
                {
                    case "int": return "0";
                    case "double": return "0.0";
                    case "boolean": return "false";
                    case "string": return "\"\"";
                    case "char": return "'\\0'";
                    default: return "null";
                }
            }
        }

        // Classes de données
        private class ResultatAnalyse
        {
            public Dictionary<string, StructureInfo> Structures { get; } = new Dictionary<string, StructureInfo>();
            public Dictionary<string, FonctionInfo> Fonctions { get; } = new Dictionary<string, FonctionInfo>();
            public Dictionary<string, VariableInfo> Variables { get; } = new Dictionary<string, VariableInfo>();
        }

        private class StructureInfo
        {
            public string Nom { get; set; }
            public List<ChampStructure> Champs { get; } = new List<ChampStructure>();
        }

        private class ChampStructure
        {
            public string Nom { get; set; }
            public string Type { get; set; }
        }

        private class FonctionInfo
        {
            public string Nom { get; set; }
            public string TypeRetour { get; set; }
            public List<ParametreFonction> Parametres { get; } = new List<ParametreFonction>();
            public List<string> Body { get; } = new List<string>();
        }

        private class ParametreFonction
        {
            public string Nom { get; set; }
            public string Type { get; set; }
        }

        private class VariableInfo
        {
            public string Type { get; set; }
            public bool EstStructure { get; set; }
            public bool EstTableau { get; set; }
        }
    }
}
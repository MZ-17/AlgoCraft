using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Compilation
{
    public class PythonTraducteur : ILangageTraducteur
    {
        public string NomLangage { get { return "Python"; } }
        public string ExtensionFichier { get { return ".py"; } }

        private readonly Dictionary<string, string> _typesAlgoVersPython = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            {"entier", "int"}, {"int", "int"},
            {"reel", "float"}, {"double", "float"}, {"float", "float"},
            {"chaine", "str"}, {"string", "str"},
            {"booleen", "bool"}, {"bool", "bool"},
            {"caractere", "str"}, {"char", "str"},
            {"void", "None"}, {"none", "None"}
        };

        private readonly string _enteteCommentaire = "# Code généré automatiquement par AlgoCraft - Traducteur Python amélioré";

        public string Traduire(string codeAlgo)
        {
            try
            {
                string codeNettoye = NormaliserCode(codeAlgo);
                string[] lignes = codeNettoye.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);

                var analyseur = new AnalyseurPython();
                var resultatAnalyse = analyseur.AnalyserCodeComplet(lignes);

                return GenererCodePythonComplet(resultatAnalyse, lignes);
            }
            catch (Exception ex)
            {
                return "# Erreur de traduction Python: " + ex.Message + "\n#" + ex.StackTrace;
            }
        }

        // Deduce a simple Python type from an info string (e.g., C/C++/mapped types)

        // Deduce a simple Python type from an info string (e.g., C/C++/mapped types)
        private string DeducePythonTypeFromInfo(string info)
        {
            if (string.IsNullOrWhiteSpace(info)) return "str";
            var s = info.ToLower();
            if (s.Contains("int") || s.Contains("entier")) return "int";
            if (s.Contains("double") || s.Contains("float") || s.Contains("reel")) return "float";
            if (s.Contains("string") || s.Contains("std::string") || s.Contains("char")) return "str";
            if (s.Contains("bool")) return "bool";
            if (s.Contains("list") || s.Contains("[]")) return "list";
            return "str";
        }

        // Traduction d'une seule instruction (utilisée par le gestionnaire de traduction)
        public string TraduireInstruction(string ligne)
        {
            return TraduireInstruction(ligne, new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase));
        }

        public string TraduireInstruction(string ligne, IDictionary<string, string> externalVarTypes)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(ligne)) return string.Empty;

                // Préparer un résultat d'analyse minimal en injectant les variables externes
                var analyse = new ResultatAnalysePython();
                if (externalVarTypes != null)
                {
                    foreach (var kv in externalVarTypes)
                    {
                        string nom = kv.Key;
                        string typeInfo = kv.Value ?? "";
                        // essayer de déduire un type Python simple
                        string typePy = DeducePythonTypeFromInfo(typeInfo);
                        if (!analyse.Variables.ContainsKey(nom))
                            analyse.Variables[nom] = new VariableInfo { Type = typePy };
                    }
                }

                var trad = new TraducteurLignesPython(analyse);
                // Handle array assignment specially
                var arrayAssign = Compilation.TranslationUtils.TranslateArrayAssignment(ligne, "python");
                if (!string.IsNullOrEmpty(arrayAssign)) return arrayAssign;

                var res = trad.TraduireLigne(ligne);
                return res ?? string.Empty;
            }
            catch
            {
                return "# Traduction ligne Python échouée";
            }
        }

        private string NormaliserCode(string code)
        {
            return code.Replace("\r\n", "\n")
                      .Replace("\r", "\n")
                      .Replace("\t", "    ")
                      .Trim();
        }

        private string GenererCodePythonComplet(ResultatAnalysePython analyse, string[] lignesOriginales)
        {
            StringBuilder code = new StringBuilder();

            // En-tête
            code.AppendLine(_enteteCommentaire);
            code.AppendLine("\"\"\"");
            code.AppendLine("Programme généré automatiquement");
            code.AppendLine("Traduction depuis le pseudo-code algorithmique");
            code.AppendLine("\"\"\"");
            code.AppendLine();

            // Imports standards
            code.AppendLine("# === IMPORTS ===");
            code.AppendLine("import sys");
            code.AppendLine("import math");
            code.AppendLine("from typing import List, Dict, Any, Optional");
            code.AppendLine();

            // Structures/Classes
            if (analyse.Structures.Count > 0)
            {
                code.AppendLine("# === CLASSES (Structures) ===");
                foreach (var structure in analyse.Structures.Values)
                {
                    code.AppendLine(GenererClassePython(structure));
                    code.AppendLine();
                }
            }

            // Fonctions et procédures
            if (analyse.Fonctions.Count > 0)
            {
                code.AppendLine("# === FONCTIONS ET PROCÉDURES ===");
                foreach (var fonction in analyse.Fonctions.Values)
                {
                    code.AppendLine(GenererFonctionPython(fonction));
                    code.AppendLine();
                }
            }

            // Programme principal
            code.AppendLine("# === PROGRAMME PRINCIPAL ===");
            code.AppendLine("def main():");

            string corpsPrincipal = GenererCorpsPrincipal(lignesOriginales, analyse);
            if (!string.IsNullOrEmpty(corpsPrincipal))
            {
                code.Append(corpsPrincipal);
            }
            else
            {
                code.AppendLine("    # Aucun code dans le corps principal");
                code.AppendLine("    pass");
            }

            code.AppendLine();
            code.AppendLine("# Point d'entrée");
            code.AppendLine("if __name__ == \"__main__\":");
            code.AppendLine("    main()");

            return code.ToString();
        }

        private string GenererClassePython(StructureInfo structure)
        {
            StringBuilder sb = new StringBuilder();

            // Docstring
            sb.AppendLine($"class {structure.Nom}:");
            sb.AppendLine("    \"\"\"");
            sb.AppendLine($"    Classe générée pour la structure {structure.Nom}");
            sb.AppendLine("    \"\"\"");
            sb.AppendLine();

            // Constructeur
            sb.AppendLine("    def __init__(self):");
            foreach (var champ in structure.Champs)
            {
                string valeurDefaut = GetValeurParDefautPython(champ.Type);
                sb.AppendLine($"        self.{champ.Nom} = {valeurDefaut}  # Type: {champ.Type}");
            }

            // Méthode __str__
            if (structure.Champs.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("    def __str__(self):");
                sb.Append("        return f\"");
                for (int i = 0; i < structure.Champs.Count; i++)
                {
                    if (i > 0) sb.Append(", ");
                    sb.Append($"{structure.Champs[i].Nom}={{self.{structure.Champs[i].Nom}}}");
                }
                sb.AppendLine("\"");
            }

            // Méthode __repr__
            sb.AppendLine();
            sb.AppendLine("    def __repr__(self):");
            sb.AppendLine("        return self.__str__()");

            return sb.ToString();
        }

        private string GenererFonctionPython(FonctionInfo fonction)
        {
            StringBuilder sb = new StringBuilder();

            // Signature avec typage (optionnel)
            var parametresAvecType = new List<string>();
            foreach (var param in fonction.Parametres)
            {
                string typePython = GetTypeAvecTyping(param.Type);
                parametresAvecType.Add($"{param.Nom}: {typePython}");
            }

            string listeParams = string.Join(", ", parametresAvecType);
            string retourAvecType = fonction.TypeRetour != "None" ? $" -> {GetTypeAvecTyping(fonction.TypeRetour)}" : "";

            // Définition
            sb.AppendLine($"def {fonction.Nom}({listeParams}){retourAvecType}:");

            // Docstring
            sb.AppendLine("    \"\"\"");
            sb.AppendLine($"    {(fonction.TypeRetour == "None" ? "Procédure" : "Fonction")} {fonction.Nom}");
            if (fonction.Parametres.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("    Paramètres:");
                foreach (var param in fonction.Parametres)
                {
                    sb.AppendLine($"        {param.Nom} ({param.Type}): Description");
                }
            }
            if (fonction.TypeRetour != "None")
            {
                sb.AppendLine();
                sb.AppendLine($"    Retourne: {fonction.TypeRetour}");
            }
            sb.AppendLine("    \"\"\"");

            // Corps de la fonction — traduire les lignes collectées
            if (fonction.Body.Count > 0)
            {
                var trad = new TraducteurLignesPython(new ResultatAnalysePython());
                foreach (var ligneFonction in fonction.Body)
                {
                    if (string.IsNullOrWhiteSpace(ligneFonction)) { sb.AppendLine("    "); continue; }
                    string traduite = trad.TraduireLigne(ligneFonction);
                    if (string.IsNullOrEmpty(traduite))
                        traduite = "# " + ligneFonction;
                    sb.AppendLine("    " + traduite);
                }
                // Assurer un return si la fonction en nécessite un et qu'il n'y en a pas
                if (fonction.TypeRetour != "None" &&
                    !fonction.Body.Any(l => Regex.IsMatch(l.Trim(), @"^Retour(ne)?\b", RegexOptions.IgnoreCase)))
                {
                    sb.AppendLine($"    return {GetValeurParDefautPython(fonction.TypeRetour)}");
                }
            }
            else if (fonction.TypeRetour != "None")
            {
                sb.AppendLine($"    return {GetValeurParDefautPython(fonction.TypeRetour)}");
            }
            else
            {
                sb.AppendLine("    pass");
            }

            return sb.ToString();
        }

        private string GenererCorpsPrincipal(string[] lignes, ResultatAnalysePython analyse)
        {
            StringBuilder corps = new StringBuilder();
            var traducteur = new TraducteurLignesPython(analyse);

            bool dansFonction = false;
            bool dansStructure = false;
            string fonctionCourante = null;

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

                if ((ligne.StartsWith("Fonction ") || ligne.StartsWith("Procedure ")) || dansFonction)
                {
                    if (ligne == "FinFonction" || ligne == "FinProcedure")
                    {
                        dansFonction = false;
                        fonctionCourante = null;
                    }
                    else if (ligne.StartsWith("Fonction ") || ligne.StartsWith("Procedure "))
                    {
                        dansFonction = true;
                        var match = Regex.Match(ligne, @"(?:Fonction|Procedure)\s+(\w+)");
                        if (match.Success) fonctionCourante = match.Groups[1].Value;
                    }
                    continue;
                }

                // Ignorer les directives d'algorithme
                if (ligne.StartsWith("Algorithme", StringComparison.OrdinalIgnoreCase) ||
                    ligne.Equals("Debut", StringComparison.OrdinalIgnoreCase) ||
                    ligne.Equals("Fin", StringComparison.OrdinalIgnoreCase) ||
                    ligne.Equals("Variables", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (string.IsNullOrWhiteSpace(ligne))
                {
                    corps.AppendLine("    ");
                    continue;
                }

                if (ligne.StartsWith("//"))
                {
                    corps.AppendLine("    # " + ligne.Substring(2).Trim());
                    continue;
                }

                // Traduire les lignes du programme principal
                string ligneTraduite = traducteur.TraduireLigne(ligne);
                if (string.IsNullOrEmpty(ligneTraduite))
                {
                    // Fallback minimal : affectation simple
                    if (ligne.Contains("<-"))
                    {
                        var parts = ligne.Split(new[] { "<-" }, 2, StringSplitOptions.None);
                        string gauche = parts[0].Trim();
                        string droite = parts[1].Trim();
                        ligneTraduite = $"{gauche} = {droite}";
                    }
                    else
                    {
                        ligneTraduite = "# " + ligne; // keep as comment in python if unsure
                    }
                }
                corps.AppendLine("    " + ligneTraduite);
            }

            return corps.ToString();
        }

        private string GetValeurParDefautPython(string type)
        {
            switch (type.ToLower())
            {
                case "int": return "0";
                case "float": return "0.0";
                case "bool": return "False";
                case "str": return "\"\"";
                case "list": return "[]";
                case "dict": return "{}";
                default: return "None";
            }
        }

        private string GetTypeAvecTyping(string type)
        {
            switch (type.ToLower())
            {
                case "int": return "int";
                case "float": return "float";
                case "bool": return "bool";
                case "str": return "str";
                case "list": return "List[Any]";
                case "dict": return "Dict[Any, Any]";
                default: return "Any";
            }
        }

        // Classe d'analyse spécialisée pour Python
        private class AnalyseurPython
        {
            public ResultatAnalysePython AnalyserCodeComplet(string[] lignes)
            {
                var resultat = new ResultatAnalysePython();
                StructureInfo structureCourante = null;
                FonctionInfo fonctionCourante = null;
                bool dansStructure = false;
                bool dansFonction = false;
                int niveauFonction = 0;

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

                    if (ligneTrim.Equals("FinStructure", StringComparison.OrdinalIgnoreCase))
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
                            string typePython = ConvertirTypePourPython(typeAlgo);
                            structureCourante.Champs.Add(new ChampStructure { Nom = nomChamp, Type = typePython });
                        }
                        continue;
                    }

                    // Fonctions et procédures
                    if (Regex.IsMatch(ligneTrim, @"^(Fonction|Procedure)\s+", RegexOptions.IgnoreCase))
                    {
                        dansFonction = true;
                        niveauFonction = 1;
                        fonctionCourante = AnalyserSignatureFonction(ligneTrim);
                        if (fonctionCourante != null)
                        {
                            resultat.Fonctions[fonctionCourante.Nom] = fonctionCourante;
                        }
                        continue;
                    }

                    if (Regex.IsMatch(ligneTrim, @"^Fin(Fonction|Procedure)$", RegexOptions.IgnoreCase))
                    {
                        niveauFonction--;
                        if (niveauFonction == 0)
                        {
                            dansFonction = false;
                            fonctionCourante = null;
                        }
                        continue;
                    }

                    // Détection des fonctions imbriquées
                    if (dansFonction && Regex.IsMatch(ligneTrim, @"^(Fonction|Procedure)\s+", RegexOptions.IgnoreCase))
                    {
                        niveauFonction++;
                        continue;
                    }

                    // Collecter les lignes du corps de la fonction courante
                    if (dansFonction && fonctionCourante != null)
                    {
                        // Ignorer les marqueurs DebutFonction/DebutProcedure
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
                               (typeFonction.Equals("Fonction", StringComparison.OrdinalIgnoreCase) ? "int" : "None");

                var fonction = new FonctionInfo
                {
                    Nom = nom,
                    TypeRetour = ConvertirTypePourPython(retour)
                };

                // Analyser les paramètres
                if (!string.IsNullOrWhiteSpace(parametres))
                {
                    var paramsList = SplitTopLevel(parametres, ',');
                    foreach (var param in paramsList)
                    {
                        var paramMatch = Regex.Match(param.Trim(),
                            @"^(\w+)\s*:\s*(\w+)$",
                            RegexOptions.IgnoreCase);

                        if (paramMatch.Success)
                        {
                            string nomParam = paramMatch.Groups[1].Value;
                            string typeParam = ConvertirTypePourPython(paramMatch.Groups[2].Value);

                            fonction.Parametres.Add(new ParametreFonction
                            {
                                Nom = nomParam,
                                Type = typeParam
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
                var matchSimple = Regex.Match(ligne, @"^(\w+)\s*:\s*(\w+)$");
                if (matchSimple.Success)
                {
                    string nom = matchSimple.Groups[1].Value;
                    string typeAlgo = matchSimple.Groups[2].Value;
                    string typePython = ConvertirTypePourPython(typeAlgo);

                    variables[nom] = new VariableInfo
                    {
                        Type = typePython,
                        EstStructure = structures.ContainsKey(typeAlgo)
                    };
                    return;
                }

                // Tableau 1D
                var matchTableau1D = Regex.Match(ligne,
                    @"^(\w+)\s*:\s*tableau\s*\[\s*(\w+)\s*\]\s*de\s*(\w+)$",
                    RegexOptions.IgnoreCase);
                if (matchTableau1D.Success)
                {
                    string nom = matchTableau1D.Groups[1].Value;
                    string taille = matchTableau1D.Groups[2].Value;
                    string typeAlgo = matchTableau1D.Groups[3].Value;
                    string typePython = ConvertirTypePourPython(typeAlgo);

                    variables[nom] = new VariableInfo
                    {
                        Type = "list",
                        TypeBase = typePython,
                        EstTableau = true,
                        TailleTableau = taille
                    };
                    return;
                }

                // Tableau 2D
                var matchTableau2D = Regex.Match(ligne,
                    @"^(\w+)\s*:\s*tableau\s*\[\s*(\w+)\s*,\s*(\w+)\s*\]\s*de\s*(\w+)$",
                    RegexOptions.IgnoreCase);
                if (matchTableau2D.Success)
                {
                    string nom = matchTableau2D.Groups[1].Value;
                    string taille1 = matchTableau2D.Groups[2].Value;
                    string taille2 = matchTableau2D.Groups[3].Value;
                    string typeAlgo = matchTableau2D.Groups[4].Value;
                    string typePython = ConvertirTypePourPython(typeAlgo);

                    variables[nom] = new VariableInfo
                    {
                        Type = "list", // Liste de listes pour 2D
                        TypeBase = typePython,
                        EstTableau2D = true,
                        TailleTableau = $"{taille1},{taille2}"
                    };
                }
            }

            private string ConvertirTypePourPython(string typeAlgo)
            {
                var types = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    {"entier", "int"}, {"reel", "float"}, {"chaine", "str"},
                    {"booleen", "bool"}, {"caractere", "str"}, {"void", "None"}
                };

                return types.ContainsKey(typeAlgo) ? types[typeAlgo] : typeAlgo;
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
                    if (c == separator && depth == 0)
                    {
                        res.Add(cur.ToString());
                        cur.Clear();
                    }
                    else cur.Append(c);
                }
                if (cur.Length > 0) res.Add(cur.ToString());
                return res;
            }
        }

        // Classe pour la traduction ligne par ligne avec gestion d'indentation
        private class TraducteurLignesPython
        {
            private readonly ResultatAnalysePython _analyse;
            private readonly Stack<string> _blocsOuverts = new Stack<string>();

            public TraducteurLignesPython(ResultatAnalysePython analyse)
            {
                _analyse = analyse;
            }

            public string TraduireLigne(string ligne)
            {
                if (string.IsNullOrWhiteSpace(ligne)) return "";
                if (ligne.StartsWith("//")) return "# " + ligne.Substring(2).Trim();

                string ligneTraduite = "";

                // Déclaration de variable
                if (ligne.Contains(":") && !ligne.Contains("(") && !ligne.Contains("<-"))
                {
                    ligneTraduite = TraduireDeclaration(ligne);
                }
                // Lire
                else if (ligne.StartsWith("Lire(", StringComparison.OrdinalIgnoreCase))
                {
                    ligneTraduite = TraduireLire(ligne);
                }
                // Ecrire
                else if (ligne.StartsWith("Ecrire(", StringComparison.OrdinalIgnoreCase))
                {
                    ligneTraduite = TraduireEcrire(ligne);
                }
                // Si...Alors
                else if (Regex.IsMatch(ligne, @"^Si\s+.*\s+Alors$", RegexOptions.IgnoreCase))
                {
                    _blocsOuverts.Push("si");
                    string condition = ExtraireConditionSi(ligne);
                    ligneTraduite = $"if {NormaliserCondition(condition)}:";
                }
                else if (ligne.Equals("Sinon", StringComparison.OrdinalIgnoreCase))
                {
                    ligneTraduite = "else:";
                }
                else if (ligne.Equals("FinSi", StringComparison.OrdinalIgnoreCase))
                {
                    if (_blocsOuverts.Count > 0 && _blocsOuverts.Peek() == "si")
                        _blocsOuverts.Pop();
                    ligneTraduite = "# Fin Si";
                }
                // Pour...Faire
                else if (Regex.IsMatch(ligne, @"^Pour\s+(\w+)\s*(?:<-\s*|allant\s+de\s+)(\w+)\s+à\s+(\w+)\s+Faire$", RegexOptions.IgnoreCase))
                {
                    _blocsOuverts.Push("pour");
                    var match = Regex.Match(ligne, @"^Pour\s+(\w+)\s*(?:<-\s*|allant\s+de\s+)(\w+)\s+à\s+(\w+)\s+Faire$", RegexOptions.IgnoreCase);
                    string variable = match.Groups[1].Value;
                    string debut = match.Groups[2].Value;
                    string fin = match.Groups[3].Value;

                    if (!_analyse.Variables.ContainsKey(variable))
                    {
                        _analyse.Variables[variable] = new VariableInfo { Type = "int" };
                    }

                    ligneTraduite = $"for {variable} in range({debut}, {fin} + 1):";
                }
                // Pour avec pas
                else if (Regex.IsMatch(ligne, @"^Pour\s+(\w+)\s*(?:<-\s*|allant\s+de\s+)(\w+)\s+à\s+(\w+)\s+Pas\s+(\w+)\s+Faire$", RegexOptions.IgnoreCase))
                {
                    _blocsOuverts.Push("pour");
                    var match = Regex.Match(ligne, @"^Pour\s+(\w+)\s*(?:<-\s*|allant\s+de\s+)(\w+)\s+à\s+(\w+)\s+Pas\s+(\w+)\s+Faire$", RegexOptions.IgnoreCase);
                    string variable = match.Groups[1].Value;
                    string debut = match.Groups[2].Value;
                    string fin = match.Groups[3].Value;
                    string pas = match.Groups[4].Value;

                    ligneTraduite = $"for {variable} in range({debut}, {fin} + 1, {pas}):";
                }
                else if (ligne.Equals("FinPour", StringComparison.OrdinalIgnoreCase))
                {
                    if (_blocsOuverts.Count > 0 && _blocsOuverts.Peek() == "pour")
                        _blocsOuverts.Pop();
                    ligneTraduite = "# Fin Pour";
                }
                // TantQue...Faire
                else if (Regex.IsMatch(ligne, @"^Tant\s*que\s+.*\s+Faire$", RegexOptions.IgnoreCase))
                {
                    _blocsOuverts.Push("tantque");
                    string condition = ExtraireConditionTantQue(ligne);
                    ligneTraduite = $"while {NormaliserCondition(condition)}:";
                }
                else if (ligne.Equals("FinTantQue", StringComparison.OrdinalIgnoreCase))
                {
                    if (_blocsOuverts.Count > 0 && _blocsOuverts.Peek() == "tantque")
                        _blocsOuverts.Pop();
                    ligneTraduite = "# Fin TantQue";
                }
                // Affectation simple
                else if (ligne.Contains("<-"))
                {
                    ligneTraduite = TraduireAffectation(ligne);
                }
                // Retourner
                else if (ligne.StartsWith("Retour", StringComparison.OrdinalIgnoreCase))
                {
                    ligneTraduite = TraduireRetour(ligne);
                }
                // Appel de fonction
                else
                {
                    var matchAppel = Regex.Match(ligne, @"^(\w+)\s*\((.*?)\)\s*;?$");
                    if (matchAppel.Success && _analyse.Fonctions.ContainsKey(matchAppel.Groups[1].Value))
                    {
                        string nomFonction = matchAppel.Groups[1].Value;
                        string args = matchAppel.Groups[2].Value;
                        ligneTraduite = $"{nomFonction}({args})";
                    }
                    else
                    {
                        var matchAppelAffectation = Regex.Match(ligne, @"^(\w+)\s*<-\s*(\w+)\s*\((.*?)\)$");
                        if (matchAppelAffectation.Success)
                        {
                            string variable = matchAppelAffectation.Groups[1].Value;
                            string nomFonction = matchAppelAffectation.Groups[2].Value;
                            string args = matchAppelAffectation.Groups[3].Value;
                            ligneTraduite = $"{variable} = {nomFonction}({args})";
                        }
                        else
                        {
                            ligneTraduite = $"# {ligne} (non traduit)";
                        }
                    }
                }

                return ligneTraduite;
            }

            private string TraduireDeclaration(string ligne)
            {
                // Variable simple
                var matchSimple = Regex.Match(ligne, @"^(\w+)\s*:\s*(\w+)$");
                if (matchSimple.Success)
                {
                    string nom = matchSimple.Groups[1].Value;
                    string typeAlgo = matchSimple.Groups[2].Value;
                    string typePython = ConvertirType(typeAlgo);

                    _analyse.Variables[nom] = new VariableInfo { Type = typePython };
                    return $"{nom} = {GetValeurParDefaut(typePython)}  # Type: {typePython}";
                }

                // Tableau 1D
                var matchTab1D = Regex.Match(ligne, @"^(\w+)\s*:\s*tableau\s*\[\s*(\d+)\s*\]\s*de\s*(\w+)$", RegexOptions.IgnoreCase);
                if (matchTab1D.Success)
                {
                    string nom = matchTab1D.Groups[1].Value;
                    string taille = matchTab1D.Groups[2].Value;
                    string typeAlgo = matchTab1D.Groups[3].Value;
                    string typePython = ConvertirType(typeAlgo);

                    _analyse.Variables[nom] = new VariableInfo { Type = "list", EstTableau = true };
                    return $"{nom} = [{GetValeurParDefaut(typePython)}] * {taille}  # Tableau de {taille} éléments";
                }

                // Structure
                var matchStruct = Regex.Match(ligne, @"^(\w+)\s*:\s*(\w+)$");
                if (matchStruct.Success && _analyse.Structures.ContainsKey(matchStruct.Groups[2].Value))
                {
                    string nom = matchStruct.Groups[1].Value;
                    string typeStruct = matchStruct.Groups[2].Value;
                    _analyse.Variables[nom] = new VariableInfo { Type = typeStruct, EstStructure = true };
                    return $"{nom} = {typeStruct}()  # Instance de structure";
                }

                return $"# Déclaration non reconnue: {ligne}";
            }

            private string TraduireLire(string ligne)
            {
                string contenu = ExtraireContenuParentheses(ligne);
                if (string.IsNullOrEmpty(contenu)) return "# Lire() sans paramètre";

                // Vérifier si c'est un élément de tableau
                if (contenu.Contains("["))
                {
                    return $"{contenu} = {GenererInputAvecConversion("str")}";
                }

                // Variable simple
                if (_analyse.Variables.ContainsKey(contenu))
                {
                    string type = _analyse.Variables[contenu].Type;
                    return $"{contenu} = {GenererInputAvecConversion(type)}";
                }

                // Nouvelle variable (par défaut str)
                _analyse.Variables[contenu] = new VariableInfo { Type = "str" };
                return $"{contenu} = {GenererInputAvecConversion("str")}";
            }

            private string GenererInputAvecConversion(string type)
            {
                switch (type.ToLower())
                {
                    case "int": return "int(input())";
                    case "float": return "float(input())";
                    case "bool": return "bool(input())";
                    default: return "input()";
                }
            }

            private string TraduireEcrire(string ligne)
            {
                string contenu = ExtraireContenuParentheses(ligne);
                if (string.IsNullOrEmpty(contenu)) return "print()";

                // Gérer les multiples arguments
                if (contenu.Contains(","))
                {
                    var elements = SplitTopLevel(contenu, ',');
                    return "print(" + string.Join(", ", elements.Select(e => e.Trim())) + ")";
                }

                return $"print({contenu})";
            }

            private string TraduireAffectation(string ligne)
            {
                var parts = ligne.Split(new[] { "<-" }, 2, StringSplitOptions.None);
                if (parts.Length == 2)
                {
                    string gauche = parts[0].Trim();
                    string droite = parts[1].Trim();

                    return $"{gauche} = {NormaliserExpression(droite)}";
                }
                return $"# Affectation non reconnue: {ligne}";
            }

            private string TraduireRetour(string ligne)
            {
                if (ligne.Equals("Retour", StringComparison.OrdinalIgnoreCase) ||
                    ligne.Equals("Retourne", StringComparison.OrdinalIgnoreCase))
                    return "return None";

                var mArrow = Regex.Match(ligne, @"^Retour(?:ne)?\s*<-\s*(.+)$", RegexOptions.IgnoreCase);
                if (mArrow.Success)
                    return "return " + NormaliserExpression(mArrow.Groups[1].Value.Trim());

                var match = Regex.Match(ligne, @"^Retour(?:ne)?\s+(.+)$", RegexOptions.IgnoreCase);
                if (match.Success)
                    return "return " + NormaliserExpression(match.Groups[1].Value.Trim());

                return "return";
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

                // Opérateurs logiques (mot entier uniquement)
                condition = Regex.Replace(condition, @"\bet\b", "and", RegexOptions.IgnoreCase);
                condition = Regex.Replace(condition, @"\bou\b", "or", RegexOptions.IgnoreCase);
                condition = Regex.Replace(condition, @"\bnon\b\s*", "not ", RegexOptions.IgnoreCase);
                condition = Regex.Replace(condition, @"\bmod\b", "%", RegexOptions.IgnoreCase);
                condition = Regex.Replace(condition, @"\bvrai\b", "True", RegexOptions.IgnoreCase);
                condition = Regex.Replace(condition, @"\bfaux\b", "False", RegexOptions.IgnoreCase);

                return condition;
            }

            private string NormaliserExpression(string expression)
            {
                if (string.IsNullOrWhiteSpace(expression)) return expression;
                expression = Regex.Replace(expression, @"\bet\b", "and", RegexOptions.IgnoreCase);
                expression = Regex.Replace(expression, @"\bou\b", "or", RegexOptions.IgnoreCase);
                expression = Regex.Replace(expression, @"\bmod\b", "%", RegexOptions.IgnoreCase);
                expression = Regex.Replace(expression, @"\bvrai\b", "True", RegexOptions.IgnoreCase);
                expression = Regex.Replace(expression, @"\bfaux\b", "False", RegexOptions.IgnoreCase);
                return expression;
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
                    if (c == separator && depth == 0)
                    {
                        res.Add(cur.ToString());
                        cur.Clear();
                    }
                    else cur.Append(c);
                }
                if (cur.Length > 0) res.Add(cur.ToString());
                return res;
            }

            private string ConvertirType(string typeAlgo)
            {
                var types = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    {"entier", "int"}, {"reel", "float"}, {"chaine", "str"},
                    {"booleen", "bool"}, {"caractere", "str"}
                };

                return types.ContainsKey(typeAlgo) ? types[typeAlgo] : typeAlgo;
            }

            private string GetValeurParDefaut(string type)
            {
                switch (type.ToLower())
                {
                    case "int": return "0";
                    case "float": return "0.0";
                    case "bool": return "False";
                    case "str": return "\"\"";
                    case "list": return "[]";
                    default: return "None";
                }
            }
        }

        // Classes de données pour l'analyse
        private class ResultatAnalysePython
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
            public string TypeBase { get; set; }
            public bool EstStructure { get; set; }
            public bool EstTableau { get; set; }
            public bool EstTableau2D { get; set; }
            public string TailleTableau { get; set; }
        }
    }
}
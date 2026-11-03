using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Compilation
{
    public class JavaScriptTraducteur : ILangageTraducteur
    {
        public string NomLangage { get { return "JavaScript"; } }
        public string ExtensionFichier { get { return ".js"; } }

        private readonly string _enteteCommentaire = "// Code généré automatiquement par AlgoCraft - Traducteur JavaScript";

        public string Traduire(string codeAlgo)
        {
            try
            {
                string codeNettoye = NormaliserCode(codeAlgo);
                string[] lignes = codeNettoye.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);

                var analyseur = new AnalyseurJs();
                var resultat = analyseur.Analyser(lignes);

                return GenererCodeJs(resultat, lignes);
            }
            catch (Exception ex)
            {
                return "// Erreur traduction JS: " + ex.Message + "\n// " + ex.StackTrace;
            }
        }

        private string NormaliserCode(string code)
        {
            return code.Replace("\r\n", "\n").Replace("\r", "\n").Replace("\t", "    ").Trim();
        }

        private string GenererCodeJs(ResultatAnalyseJs analyse, string[] lignes)
        {
            var sb = new StringBuilder();
            sb.AppendLine(_enteteCommentaire);
            sb.AppendLine("// Note: generated code uses prompt()/console.log(); adapt input method for Node.js if needed");
            sb.AppendLine();

            // Structures -> classes
            if (analyse.Structures.Count > 0)
            {
                foreach (var s in analyse.Structures.Values)
                {
                    sb.AppendLine("class " + s.Nom + " {");
                    sb.AppendLine("    constructor() {");
                    foreach (var c in s.Champs)
                    {
                        sb.AppendLine($"        this.{c.Nom} = {GetDefaultValue(c.Type)}; // {c.Type}");
                    }
                    sb.AppendLine("    }");
                    sb.AppendLine("}");
                    sb.AppendLine();
                }
            }

            // Functions: generate real JS bodies by translating collected function lines
            var tradForFunctions = new TraducteurLigneJs(analyse);
            if (analyse.Fonctions.Count > 0)
            {
                foreach (var f in analyse.Fonctions.Values)
                {
                    string args = string.Join(", ", f.Parametres.Select(p => p.Nom));
                    sb.AppendLine("function " + f.Nom + "(" + args + ") {");

                    if (f.Body != null && f.Body.Count > 0)
                    {
                        foreach (var bodyLine in f.Body)
                        {
                            string translated = tradForFunctions.TraduireLigne(bodyLine);
                            if (string.IsNullOrWhiteSpace(translated)) translated = "// " + bodyLine;
                            sb.AppendLine("    " + translated);
                        }
                    }
                    else
                    {
                        sb.AppendLine("    // TODO: implement");
                    }

                    // If the function has an explicit return type but no return in body, add a default
                    if (!string.IsNullOrEmpty(f.TypeRetour) && !string.Equals(f.TypeRetour, "None", StringComparison.OrdinalIgnoreCase))
                    {
                        bool hasReturn = f.Body != null && f.Body.Any(l => Regex.IsMatch(l, "^Retourne\\b", RegexOptions.IgnoreCase));
                        if (!hasReturn)
                        {
                            sb.AppendLine($"    return {GetDefaultValue(f.TypeRetour)};");
                        }
                    }

                    sb.AppendLine("}");
                    sb.AppendLine();
                }
            }

            // Main
            sb.AppendLine("function main() {");
            var trad = new TraducteurLigneJs(analyse);
            foreach (var raw in lignes)
            {
                var ligne = raw.Trim();
                if (string.IsNullOrWhiteSpace(ligne) || ligne.StartsWith("//"))
                {
                    if (!string.IsNullOrWhiteSpace(ligne)) sb.AppendLine("    " + "// " + ligne.TrimStart('/'));
                    else sb.AppendLine();
                    continue;
                }
                // skip structure and function definitions in main body
                if (ligne.StartsWith("Structure ") || Regex.IsMatch(ligne, "^(Fonction|Procedure)\\b", RegexOptions.IgnoreCase)
                    || ligne == "FinStructure" || ligne == "FinFonction" || ligne == "FinProcedure")
                {
                    continue;
                }

                string l = trad.TraduireLigne(ligne);
                if (string.IsNullOrWhiteSpace(l)) l = "// " + ligne;
                sb.AppendLine("    " + l);
            }
            sb.AppendLine("}");
            sb.AppendLine();
            sb.AppendLine("main();");

            return sb.ToString();
        }

        private string GetDefaultValue(string type)
        {
            if (string.IsNullOrWhiteSpace(type)) return "null";
            var t = type.ToLower();
            if (t == "int" || t == "number" || t == "double" || t == "float") return "0";
            if (t == "bool" || t == "boolean") return "false";
            if (t == "string" || t == "str") return "\"\"";
            if (t == "list" || t.EndsWith("[]")) return "[]";
            return "null";
        }

        // Analyzer
        private class AnalyseurJs
        {
            public Dictionary<string, StructureInfo> Structures { get; } = new Dictionary<string, StructureInfo>();
            public Dictionary<string, FonctionInfo> Fonctions { get; } = new Dictionary<string, FonctionInfo>();

            public ResultatAnalyseJs Analyser(string[] lignes)
            {
                var res = new ResultatAnalyseJs();
                StructureInfo curStruct = null;
                FonctionInfo curFunc = null;
                bool inStruct = false;
                bool inFunc = false;

                foreach (var raw in lignes)
                {
                    string ligne = raw.Trim();
                    if (string.IsNullOrWhiteSpace(ligne) || ligne.StartsWith("//")) continue;
                    if (ligne.StartsWith("Structure "))
                    {
                        inStruct = true; curStruct = new StructureInfo { Nom = ligne.Substring(9).Trim() }; res.Structures[curStruct.Nom] = curStruct; continue;
                    }
                    if (ligne == "FinStructure") { inStruct = false; curStruct = null; continue; }
                    if (inStruct && ligne.Contains(":"))
                    {
                        var p = ligne.Split(':'); curStruct.Champs.Add(new Champ { Nom = p[0].Trim(), Type = p[1].Trim() }); continue;
                    }
                    var mFunc = Regex.Match(ligne, "^(Fonction|Procedure)\\s+(\\w+)\\s*\\((.*?)\\)\\s*(?:\\:\\s*(\\w+))?", RegexOptions.IgnoreCase);
                    if (mFunc.Success)
                    {
                        // Start collecting a function/procedure and its body lines until FinFonction/FinProcedure
                        inFunc = true;
                        var fi = new FonctionInfo { Nom = mFunc.Groups[2].Value, TypeRetour = mFunc.Groups[4].Success ? mFunc.Groups[4].Value : null };
                        var pars = mFunc.Groups[3].Value;
                        if (!string.IsNullOrWhiteSpace(pars))
                        {
                            foreach (var param in pars.Split(','))
                            {
                                var pm = param.Trim();
                                var mm = Regex.Match(pm, "^(\\w+)\\s*:\\s*(\\w+)$");
                                if (mm.Success) fi.Parametres.Add(new Param { Nom = mm.Groups[1].Value, Type = mm.Groups[2].Value });
                            }
                        }
                        res.Fonctions[fi.Nom] = fi;
                        curFunc = fi;
                        continue;
                    }
                    if (ligne == "FinFonction" || ligne == "FinProcedure") { inFunc = false; curFunc = null; continue; }

                    // If we are inside a function body, collect the lines
                    if (inFunc && curFunc != null)
                    {
                        curFunc.Body.Add(ligne);
                        continue;
                    }
                }
                return res;
            }
        }

        // Line translator
        private class TraducteurLigneJs
        {
            private readonly ResultatAnalyseJs _analyse;
            public TraducteurLigneJs(ResultatAnalyseJs analyse) { _analyse = analyse ?? new ResultatAnalyseJs(); }

            public string TraduireLigne(string ligne)
            {
                if (string.IsNullOrWhiteSpace(ligne)) return "";
                if (ligne.StartsWith("//")) return "// " + ligne.Substring(2).Trim();

                var decl = Regex.Match(ligne, "^(\\w+)\\s*:\\s*(\\w+)$");
                if (decl.Success && !ligne.Contains("(") && !ligne.Contains("<-") )
                {
                    string name = decl.Groups[1].Value; string type = decl.Groups[2].Value; string def = GetDefault(type);
                    return $"let {name} = {def};";
                }

                if (ligne.StartsWith("Lire(", StringComparison.OrdinalIgnoreCase))
                {
                    var content = ExtraireContenuParentheses(ligne);
                    return $"{content} = prompt(\"Enter {content}: \" );";
                }

                if (ligne.StartsWith("Ecrire(", StringComparison.OrdinalIgnoreCase))
                {
                    var content = ExtraireContenuParentheses(ligne);
                    return $"console.log({content});";
                }

                if (Regex.IsMatch(ligne, "^Si\\s+.*\\s+Alors$", RegexOptions.IgnoreCase))
                {
                    var cond = ExtraireConditionSi(ligne);
                    return $"if ({NormaliserCondition(cond)}) {{";
                }
                if (ligne.Equals("Sinon", StringComparison.OrdinalIgnoreCase)) return "} else {";
                if (ligne.Equals("FinSi", StringComparison.OrdinalIgnoreCase)) return "}";

                // Pour variants: accept many forms:
                // "Pour i <- 1 à N Faire", "Pour i allant de 1 à N Faire", "Pour i de 1 à N Faire", optional Pas and expressions
                var mPour = Regex.Match(ligne, "^Pour\\s+(\\w+)\\s*(?:<-|<\\s*-|allant de|de)\\s*(.+?)\\s+(?:à|a)\\s+(.+?)(?:\\s+Pas\\s+(.+?))?\\s+Faire$", RegexOptions.IgnoreCase);
                if (mPour.Success)
                {
                    var v = mPour.Groups[1].Value;
                    var debutExpr = mPour.Groups[2].Value.Trim();
                    var finExpr = mPour.Groups[3].Value.Trim();
                    var pasExpr = mPour.Groups[4].Success ? mPour.Groups[4].Value.Trim() : null;

                    // Try to detect numeric start/end to choose direction when no step provided
                    double dVal = 0.0, fVal = 0.0;
                    bool haveNumeric = double.TryParse(debutExpr, out dVal) && double.TryParse(finExpr, out fVal);

                    if (!string.IsNullOrEmpty(pasExpr))
                    {
                        // If step is provided, use it directly (support negative step)
                        return $"for (let {v} = {debutExpr}; {v} <= {finExpr}; {v} += {pasExpr}) {{";
                    }
                    else if (haveNumeric && dVal > fVal)
                    {
                        // descending numeric range
                        return $"for (let {v} = {debutExpr}; {v} >= {finExpr}; {v}--) {{";
                    }
                    else
                    {
                        return $"for (let {v} = {debutExpr}; {v} <= {finExpr}; {v}++) {{";
                    }
                }
                if (ligne.Equals("FinPour", StringComparison.OrdinalIgnoreCase)) return "}";

                if (Regex.IsMatch(ligne, "^TantQue\\s+.*\\s+Faire$", RegexOptions.IgnoreCase)) { var c = ExtraireConditionTantQue(ligne); return $"while ({NormaliserCondition(c)}) {{"; }
                if (ligne.Equals("FinTantQue", StringComparison.OrdinalIgnoreCase)) return "}";

                // Repeter / Jusqu'a -> do { ... } while (!condition);
                if (Regex.IsMatch(ligne, "^Repeter$", RegexOptions.IgnoreCase))
                {
                    return "do {";
                }
                // Jusqu'a or Jusqu'à
                var mJusqu = Regex.Match(ligne, "^Jusqu(?:'|\\u00E0)?a\\s+(.+)$", RegexOptions.IgnoreCase);
                if (mJusqu.Success)
                {
                    var cond = mJusqu.Groups[1].Value.Trim();
                    // repeat until condition -> do { } while (!condition);
                    return "} while (!(" + NormaliserCondition(cond) + "));";
                }

                if (ligne.Contains("<-"))
                {
                    var parts = ligne.Split(new[] { "<-" }, 2, StringSplitOptions.None);
                    return parts[0].Trim() + " = " + parts[1].Trim() + ";";
                }

                var call = Regex.Match(ligne, "^(\\w+)\\s*\\((.*?)\\)\\s*;?$");
                if (call.Success) return call.Value.TrimEnd(';') + ";";

                return "// " + ligne;
            }

            private string GetDefault(string type)
            {
                if (string.IsNullOrWhiteSpace(type)) return "null";
                var t = type.ToLower();
                if (t == "entier" || t == "int" || t == "reel" || t == "double") return "0";
                if (t == "booleen" || t == "bool") return "false";
                if (t == "chaine" || t == "string") return "\"\"";
                return "null";
            }

            private string ExtraireContenuParentheses(string ligne)
            {
                int d = ligne.IndexOf('('); int f = ligne.LastIndexOf(')'); if (d >= 0 && f > d) return ligne.Substring(d + 1, f - d - 1).Trim(); return string.Empty;
            }

            private string ExtraireConditionSi(string ligne) => Regex.Replace(ligne, "^Si\\s+|\\s+Alors$", "", RegexOptions.IgnoreCase).Trim();
            private string ExtraireConditionTantQue(string ligne) => Regex.Replace(ligne, "^TantQue\\s+|\\s+Faire$", "", RegexOptions.IgnoreCase).Trim();

            private string NormaliserCondition(string cond)
            {
                if (string.IsNullOrWhiteSpace(cond)) return cond;

                // Normalize common comparisons
                cond = Regex.Replace(cond, "<>", "!=");

                // Avoid turning <= or >= into <== or >==: replace standalone '=' with '=='
                cond = Regex.Replace(cond, "(?<=[^<>=!])=(?=[^=])", "==");

                // Logical operators (French)
                cond = Regex.Replace(cond, "\\bet\\b", "&&", RegexOptions.IgnoreCase);
                cond = Regex.Replace(cond, "\\bou\\b", "||", RegexOptions.IgnoreCase);

                // Negation: 'non' as word -> '!'
                cond = Regex.Replace(cond, "\\bnon\\b", "!", RegexOptions.IgnoreCase);

                return cond;
            }
        }

        private class ResultatAnalyseJs
        {
            public Dictionary<string, StructureInfo> Structures { get; set; } = new Dictionary<string, StructureInfo>();
            public Dictionary<string, FonctionInfo> Fonctions { get; set; } = new Dictionary<string, FonctionInfo>();
        }

        private class StructureInfo { public string Nom; public List<Champ> Champs = new List<Champ>(); }
        private class Champ { public string Nom; public string Type; }
        private class FonctionInfo { public string Nom; public string TypeRetour; public List<Param> Parametres = new List<Param>(); public List<string> Body = new List<string>(); }
        private class Param { public string Nom; public string Type; }
    }
}

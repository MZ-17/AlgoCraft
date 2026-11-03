using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Compilation
{
    public class GestionnaireTraduction
    {
        private readonly Dictionary<string, ILangageTraducteur> _traducteurs;

        public GestionnaireTraduction()
        {
            _traducteurs = new Dictionary<string, ILangageTraducteur>(StringComparer.OrdinalIgnoreCase)
            {
                { "C", new CTraducteur() },
                    { "C++", new CppTraducteur() },
                { "Python", new PythonTraducteur() },
                { "Java", new JavaTraducteur() },
                { "C#", new CSharpTraducteur() },
                { "JavaScript", new JavaScriptTraducteur() }
            };
        }

        // Traduire chaque instruction séparément vers un langage cible (retourne original, traduction)
        public List<Tuple<string, string>> TraduireParInstructionVers(string codeAlgo, string langageCible)
        {
            var res = new List<Tuple<string, string>>();
            if (string.IsNullOrWhiteSpace(codeAlgo)) return res;

            // Extraire la section Variables si présente pour générer explicitement
            var variableLines = new List<string>();
            try
            {
                var all = codeAlgo.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');
                int start = -1;
                for (int i = 0; i < all.Length; i++)
                {
                    if (Regex.IsMatch(all[i].Trim(), "^Variables\\b", RegexOptions.IgnoreCase)) { start = i; break; }
                }
                if (start >= 0)
                {
                    for (int j = start + 1; j < all.Length; j++)
                    {
                        var t = all[j].Trim();
                        if (string.IsNullOrWhiteSpace(t)) continue;
                        // fin de la section variables
                        if (Regex.IsMatch(t, "^(Debut|Algorithme|Begin)\\b", RegexOptions.IgnoreCase)) break;
                        // ajouter la ligne de déclaration
                        variableLines.Add(t);
                    }
                }
            }
            catch (Exception exVars)
            {
                System.Diagnostics.Debug.WriteLine($"[GestionnaireTraduction] Extraction variables: {exVars.Message}");
            }

            // Si C utiliser l'implémentation existante qui gère le contexte
            if (string.Equals(langageCible, "C", StringComparison.OrdinalIgnoreCase))
            {
                var multi = TraduireParInstruction(codeAlgo);
                foreach (var t in multi)
                {
                    string traduit = string.Equals(langageCible, "C", StringComparison.OrdinalIgnoreCase) ? t.Item2 : t.Item3;
                    res.Add(Tuple.Create(t.Item1, traduit ?? string.Empty));
                }
                return res;
            }

            // Special-case: prefer block translation for Python (per-line often loses context)
            if (string.Equals(langageCible, "Python", StringComparison.OrdinalIgnoreCase))
            {
                if (_traducteurs.ContainsKey("Python"))
                {
                    var tradPython = _traducteurs["Python"];
                    string full = tradPython.Traduire(codeAlgo);
                    string processed = FunctionMapper.PostProcessGeneratedCode(full, "Python");
                    // Return as a single block so caller can display the full translated code
                    res.Add(Tuple.Create(string.Empty, processed));
                    return res;
                }
            }

            // Pour C++ préférer la traduction par bloc (Traduire) pour obtenir includes et formatting correct
            if (string.Equals(langageCible, "C++", StringComparison.OrdinalIgnoreCase))
            {
                if (_traducteurs.ContainsKey("C++"))
                {
                    var tradCpp = _traducteurs["C++"];
                    string full = tradCpp.Traduire(codeAlgo);
                    string processed = FunctionMapper.PostProcessGeneratedCode(full, "C++");
                    var headerLines = new List<string>();
                    var bodyLines = new List<string>();
                    foreach (var line in processed.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n'))
                    {
                        var t = line.Trim();
                        if (t.StartsWith("#include") || t.StartsWith("using ") || t.StartsWith("import ")) headerLines.Add(line);
                        else if (!string.IsNullOrWhiteSpace(line)) bodyLines.Add(line);
                    }
                    // ajouter les déclarations de variables traduites pour C++ (après les includes)
                    if (variableLines.Count > 0)
                    {
                        var varsCpp = new List<string>();
                        foreach (var vl in variableLines)
                        {
                            try { varsCpp.Add(TranslationUtils.TranslateVariableDeclaration(vl, "C++")); } catch (Exception exD) { System.Diagnostics.Debug.WriteLine($"[GestionnaireTraduction] Décl. var C++: {exD.Message}"); }
                        }
                        if (varsCpp.Count > 0)
                        {
                            // insérer comme bloc séparé après les includes
                            bodyLines.InsertRange(0, varsCpp);
                        }
                    }
                    if (headerLines.Count > 0) res.Add(Tuple.Create(string.Empty, string.Join("\n", headerLines)));
                    foreach (var bl in bodyLines) res.Add(Tuple.Create(string.Empty, bl));
                    return res;
                }
            }

            var trad = _traducteurs.ContainsKey(langageCible) ? _traducteurs[langageCible] : null;
            // If translator does not implement TraduireInstruction, fall back to block translation for whole code
            if (trad != null)
            {
                var miSimple = trad.GetType().GetMethod("TraduireInstruction", new Type[] { typeof(string) });
                var miWithContext = trad.GetType().GetMethod("TraduireInstruction", new Type[] { typeof(string), typeof(IDictionary<string, string>) });
                if (miSimple == null && miWithContext == null)
                {
                    // Block translation
                    string full = Traduire(codeAlgo, langageCible);
                    string processed = FunctionMapper.PostProcessGeneratedCode(full, langageCible);
                    var headerLines = new List<string>();
                    var bodyLines = new List<string>();
                    foreach (var line in processed.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n'))
                    {
                        var t = line.Trim();
                        if (t.StartsWith("#include") || t.StartsWith("using ") || t.StartsWith("import ")) headerLines.Add(line);
                        else if (!string.IsNullOrWhiteSpace(line)) bodyLines.Add(line);
                    }
                    // injecter déclarations de variables traduites pour la langue cible
                    if (variableLines.Count > 0)
                    {
                        var vars = new List<string>();
                        foreach (var vl in variableLines)
                        {
                            try { vars.Add(TranslationUtils.TranslateVariableDeclaration(vl, langageCible)); } catch (Exception exD) { System.Diagnostics.Debug.WriteLine($"[GestionnaireTraduction] Décl. var {langageCible}: {exD.Message}"); }
                        }
                        if (vars.Count > 0)
                        {
                            // insérer après les includes
                            bodyLines.InsertRange(0, vars);
                        }
                    }
                    if (headerLines.Count > 0)
                    {
                        res.Add(Tuple.Create(string.Empty, string.Join("\n", headerLines)));
                    }
                    foreach (var bl in bodyLines)
                    {
                        res.Add(Tuple.Create(string.Empty, bl));
                    }
                    return res;
                }
            }

            var lines = codeAlgo.Replace("\r\n", "\n").Replace("\r", "\n").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            var translations = new List<string>();

            foreach (var raw in lines)
            {
                var ligne = raw.Trim();
                if (string.IsNullOrWhiteSpace(ligne)) continue;
                try
                {
                    if (trad != null)
                    {
                        string t = string.Empty;
                        // try to call TraduireInstruction(string) via reflection if available
                        var mi = trad.GetType().GetMethod("TraduireInstruction", new Type[] { typeof(string) });
                        if (mi != null)
                        {
                            t = mi.Invoke(trad, new object[] { ligne }) as string;
                        }
                        else
                        {
                            // try overload TraduireInstruction(string, IDictionary<string,string>)
                            var mi2 = trad.GetType().GetMethod("TraduireInstruction", new Type[] { typeof(string), typeof(IDictionary<string, string>) });
                            if (mi2 != null)
                            {
                                t = mi2.Invoke(trad, new object[] { ligne, new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) }) as string;
                            }
                            else
                            {
                                // fallback to empty
                                t = string.Empty;
                            }
                        }
                        translations.Add(t ?? string.Empty);
                        res.Add(Tuple.Create(ligne, t ?? string.Empty));
                    }
                    else
                    {
                        res.Add(Tuple.Create(ligne, string.Empty));
                        translations.Add(string.Empty);
                    }
                }
                catch
                {
                    res.Add(Tuple.Create(ligne, string.Empty));
                    translations.Add(string.Empty);
                }
            }

            // Post-process to add headers/imports for the target language
            try
            {
                string full = string.Join("\n", translations).Trim();
                string processed = FunctionMapper.PostProcessGeneratedCode("// Code généré automatiquement par AlgoCraft\n" + full, langageCible);
                var headerLines = new List<string>();
                foreach (var line in processed.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n'))
                {
                    var t = line.Trim();
                    if (t.StartsWith("#include") || t.StartsWith("using ") || t.StartsWith("import ")) headerLines.Add(line);
                }
                if (headerLines.Count > 0)
                {
                    string hdr = string.Join("\n", headerLines);
                    // Si on a des variables, préfixer le header par les déclarations traduites
                    if (variableLines.Count > 0)
                    {
                        var vars = new List<string>();
                        foreach (var vl in variableLines)
                        {
                            try { vars.Add(TranslationUtils.TranslateVariableDeclaration(vl, langageCible)); } catch (Exception exD) { System.Diagnostics.Debug.WriteLine($"[GestionnaireTraduction] Décl. var {langageCible}: {exD.Message}"); }
                        }
                        if (vars.Count > 0)
                        {
                            hdr = hdr + "\n" + string.Join("\n", vars);
                        }
                    }
                    res.Insert(0, Tuple.Create(string.Empty, hdr));
                }
            }
            catch (Exception exHdr)
            {
                System.Diagnostics.Debug.WriteLine($"[GestionnaireTraduction] Construction en-tête: {exHdr.Message}");
            }

            // If per-line translations are essentially empty (no useful content), fall back to block translation
            bool hasUseful = res.Any(t => !string.IsNullOrWhiteSpace(t.Item2));
            if (!hasUseful)
            {
                try
                {
                    string full = Traduire(codeAlgo, langageCible);
                    string processed = FunctionMapper.PostProcessGeneratedCode(full, langageCible);
                    var headerLines = new List<string>();
                    var bodyLines = new List<string>();
                    foreach (var line in processed.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n'))
                    {
                        var tl = line.Trim();
                        if (tl.StartsWith("#include") || tl.StartsWith("using ") || tl.StartsWith("import ")) headerLines.Add(line);
                        else if (!string.IsNullOrWhiteSpace(line)) bodyLines.Add(line);
                    }
                    var outRes = new List<Tuple<string, string>>();
                    if (headerLines.Count > 0) outRes.Add(Tuple.Create(string.Empty, string.Join("\n", headerLines)));
                    foreach (var bl in bodyLines) outRes.Add(Tuple.Create(string.Empty, bl));
                    return outRes;
                }
                catch
                {
                    // if fallback fails, return the original per-line result
                }
            }

            return res;
        }

        public List<string> GetLangagesSupportes()
        {
            return _traducteurs.Keys.ToList();
        }

        public string Traduire(string codeAlgo, string langageCible)
        {
            if (_traducteurs.ContainsKey(langageCible))
            {
                var result = _traducteurs[langageCible].Traduire(codeAlgo);
                try
                {
                    // Post-process to ensure math functions and imports are correct for the target language
                    result = FunctionMapper.PostProcessGeneratedCode(result, langageCible);
                }
                catch { /* ignore post-processing errors and return original result */ }
                return result;
            }
            throw new Exception("Langage non supporté: " + langageCible);
        }

        // Traduire chaque instruction séparément en C et C++
        public List<Tuple<string, string, string>> TraduireParInstruction(string codeAlgo)
        {
            var res = new List<Tuple<string, string, string>>();
            if (string.IsNullOrWhiteSpace(codeAlgo)) return res;

            var lines = codeAlgo.Replace("\r\n", "\n").Replace("\r", "\n").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);

            // contexte simple pour garder les types des variables pendant la traduction ligne par ligne
            var varTypesForC = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var varTypesForCpp = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            // piles de blocs pour maintenir l'état d'ouverture/fermeture
            var varStackForC = new Stack<string>();
            var varStackForCpp = new Stack<string>();

            foreach (var raw in lines)
            {
                var ligne = raw.Trim();
                if (string.IsNullOrEmpty(ligne)) continue;

                string c = string.Empty;
                string cpp = string.Empty;

                // helper to normalize simple conditions (basic replacements)
                string NormalizeCondition(string cond)
                {
                    if (string.IsNullOrWhiteSpace(cond)) return cond;
                    string s = cond.Trim();
                    s = Regex.Replace(s, "\\bet\\b", " && ", RegexOptions.IgnoreCase);
                    s = Regex.Replace(s, "\\bou\\b", " || ", RegexOptions.IgnoreCase);
                    s = s.Replace("<>", "!=");
                    // replace single = with == when used as comparison (naive)
                    s = Regex.Replace(s, "(?<!=)=(?!=)", "==");
                    return s;
                }

                try
                {
                    if (_traducteurs.ContainsKey("C") && _traducteurs["C"] is CTraducteur ct)
                    {
                        // gérer ouvertures/fermetures de blocs ici pour garder cohérence
                        if (Regex.IsMatch(ligne, "^Pour\\b", RegexOptions.IgnoreCase))
                        {
                            c = ct.TraduireInstruction(ligne, varTypesForC);
                            varStackForC.Push("for");
                        }
                        else if (Regex.IsMatch(ligne, "^FinPour$", RegexOptions.IgnoreCase))
                        {
                            if (varStackForC.Count > 0 && varStackForC.Peek() == "for") { varStackForC.Pop(); c = "}"; }
                        }
                        else if (Regex.IsMatch(ligne, "^Tant que\\b", RegexOptions.IgnoreCase))
                        {
                            c = ct.TraduireInstruction(ligne, varTypesForC);
                            varStackForC.Push("while");
                        }
                        else if (Regex.IsMatch(ligne, "^FinTantQue$", RegexOptions.IgnoreCase))
                        {
                            if (varStackForC.Count > 0 && varStackForC.Peek() == "while") { varStackForC.Pop(); c = "}"; }
                        }
                        else if (Regex.IsMatch(ligne, "^Repeter$", RegexOptions.IgnoreCase))
                        {
                            c = ct.TraduireInstruction(ligne, varTypesForC);
                            varStackForC.Push("do");
                        }
                        else if (Regex.IsMatch(ligne, "^Jusqu", RegexOptions.IgnoreCase))
                        {
                            // extrait condition après le mot Jusqu'a ou Jusqu'à
                            var idx = ligne.IndexOf(" ");
                            string cond = idx >= 0 ? ligne.Substring(idx).Trim() : "";
                            cond = cond.TrimStart('\'', '\u00E0', '\u2019');
                            cond = cond.Trim();
                            cond = NormalizeCondition(cond);
                            if (varStackForC.Count > 0 && varStackForC.Peek() == "do") { varStackForC.Pop(); c = $"}} while (!({cond}));"; }
                        }
                        else
                        {
                            c = ct.TraduireInstruction(ligne, varTypesForC);
                        }
                        // si c est null, fallback empty
                        if (c == null) c = string.Empty;
                    }
                }
                catch { c = ""; }

                try
                {
                    if (_traducteurs.ContainsKey("C++") && _traducteurs["C++"] is CppTraducteur cpt)
                    {
                        if (Regex.IsMatch(ligne, "^Pour\\b", RegexOptions.IgnoreCase))
                        {
                            cpp = cpt.TraduireInstruction(ligne, varTypesForCpp);
                            varStackForCpp.Push("for");
                        }
                        else if (Regex.IsMatch(ligne, "^FinPour$", RegexOptions.IgnoreCase))
                        {
                            if (varStackForCpp.Count > 0 && varStackForCpp.Peek() == "for") { varStackForCpp.Pop(); cpp = "}"; }
                        }
                        else if (Regex.IsMatch(ligne, "^Tant que\\b", RegexOptions.IgnoreCase))
                        {
                            cpp = cpt.TraduireInstruction(ligne, varTypesForCpp);
                            varStackForCpp.Push("while");
                        }
                        else if (Regex.IsMatch(ligne, "^FinTantQue$", RegexOptions.IgnoreCase))
                        {
                            if (varStackForCpp.Count > 0 && varStackForCpp.Peek() == "while") { varStackForCpp.Pop(); cpp = "}"; }
                        }
                        else if (Regex.IsMatch(ligne, "^Repeter$", RegexOptions.IgnoreCase))
                        {
                            cpp = cpt.TraduireInstruction(ligne, varTypesForCpp);
                            varStackForCpp.Push("do");
                        }
                        else if (Regex.IsMatch(ligne, "^Jusqu", RegexOptions.IgnoreCase))
                        {
                            var idx = ligne.IndexOf(" ");
                            string cond = idx >= 0 ? ligne.Substring(idx).Trim() : "";
                            cond = cond.TrimStart('\'', '\u00E0', '\u2019');
                            cond = cond.Trim();
                            cond = NormalizeCondition(cond);
                            if (varStackForCpp.Count > 0 && varStackForCpp.Peek() == "do") { varStackForCpp.Pop(); cpp = $"}} while (!({cond}));"; }
                        }
                        else
                        {
                            cpp = cpt.TraduireInstruction(ligne, varTypesForCpp);
                        }
                        if (cpp == null) cpp = string.Empty;
                    }
                }
                catch { cpp = ""; }

                res.Add(Tuple.Create(ligne, c ?? string.Empty, cpp ?? string.Empty));
            }

            // Post-process to add required headers/includes for C and C++ when showing per-line translations
            try
            {
                // Build full code from per-line translations
                string fullC = string.Join("\n", res.Select(r => r.Item2)).Trim();
                string fullCpp = string.Join("\n", res.Select(r => r.Item3)).Trim();

                string processedC = FunctionMapper.PostProcessGeneratedCode("// Code généré automatiquement par AlgoCraft\n" + fullC, "C");
                string processedCpp = FunctionMapper.PostProcessGeneratedCode("// Code généré automatiquement par AlgoCraft\n" + fullCpp, "C++");

                // Extract header lines (includes/usings/imports) from processed results
                var headerLinesC = new List<string>();
                var headerLinesCpp = new List<string>();

                // Additional heuristic detection directly on generated code to ensure stdio/math/string/etc. are added
                var includesDetectedC = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var codeToInspectC = fullC + "\n" + processedC;
                if (Regex.IsMatch(codeToInspectC, "\\bprintf\\s*\\(")) includesDetectedC.Add("#include <stdio.h>");
                if (Regex.IsMatch(codeToInspectC, "\\bscanf\\s*\\(")) includesDetectedC.Add("#include <stdio.h>");
                if (Regex.IsMatch(codeToInspectC, "\\bstrlen\\b|\\bstrcpy\\b|\\bstrcat\\b")) includesDetectedC.Add("#include <string.h>");
                if (Regex.IsMatch(codeToInspectC, "\\bmalloc\\b|\\bfree\\b|\\batof\\b|\\batoi\\b")) includesDetectedC.Add("#include <stdlib.h>");
                if (Regex.IsMatch(codeToInspectC, "\\btrue\\b|\\bfalse\\b|\\bbool\\b")) includesDetectedC.Add("#include <stdbool.h>");
                if (Regex.IsMatch(codeToInspectC, "\\bsqrt\\b|\\bpow\\b|\\bcos\\b|\\bsin\\b|\\btan\\b|\\bfmax\\b|\\bfmin\\b|\\bexp\\b|\\blog\\b|\\bround\\b")) includesDetectedC.Add("#include <math.h>");

                // Ensure stdio if Ecrire/Lire translated to printf/scanf
                // (some translations may produce printf in processedC but not in fullC)
                if (Regex.IsMatch(processedC, "\\bprintf\\s*\\(") || Regex.IsMatch(processedC, "\\bscanf\\s*\\(")) includesDetectedC.Add("#include <stdio.h>");

                foreach (var line in processedC.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n'))
                {
                    var t = line.Trim();
                    if (t.StartsWith("#include") || t.StartsWith("using ") || t.StartsWith("import ")) headerLinesC.Add(line);
                }

                // Merge heuristic includes
                foreach (var inc in includesDetectedC)
                {
                    if (!headerLinesC.Any(h => h.Contains(inc))) headerLinesC.Insert(0, inc);
                }

                foreach (var line in processedCpp.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n'))
                {
                    var t = line.Trim();
                    if (t.StartsWith("#include") || t.StartsWith("using ") || t.StartsWith("import ")) headerLinesCpp.Add(line);
                }

                if (headerLinesC.Count > 0 || headerLinesCpp.Count > 0)
                {
                    string hdrC = headerLinesC.Count > 0 ? string.Join("\n", headerLinesC) : string.Empty;
                    string hdrCpp = headerLinesCpp.Count > 0 ? string.Join("\n", headerLinesCpp) : string.Empty;
                    // Insert at beginning so MainForm will display headers first
                    res.Insert(0, Tuple.Create(string.Empty, hdrC, hdrCpp));
                }
            }
            catch
            {
                // ignore post-processing errors for per-line flow
            }

            return res;
        }

        public string GetExtension(string langageCible)
        {
            return _traducteurs.ContainsKey(langageCible)
                ? _traducteurs[langageCible].ExtensionFichier
                : ".txt";
        }
    }
}
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Linq;

namespace Compilation
{
    public class CppTraducteur : ILangageTraducteur
    {
        public string NomLangage { get { return "C++"; } }
        public string ExtensionFichier { get { return ".cpp"; } }

        public string Traduire(string codeAlgo)
        {
            // Déléguer au traducteur C puis adapter quelques éléments pour le C++
            try
            {
                var cTrad = new CTraducteur();
                string ccode = cTrad.Traduire(codeAlgo);
                // Postprocess via FunctionMapper for C++ mapping (math functions, etc.)
                ccode = FunctionMapper.PostProcessGeneratedCode(ccode, "C++");

                // Ensure includes for iostream exist when needed
                if (ccode.Contains("scanf(") || ccode.Contains("printf(") || ccode.Contains("cout << "))
                {
                    // Replace stdio include with cstdio + iostream if present
                    if (ccode.Contains("#include <stdio.h>"))
                    {
                        ccode = ccode.Replace("#include <stdio.h>", "#include <cstdio>\n#include <iostream>");
                    }
                    else
                    {
                        if (!ccode.Contains("#include <iostream>"))
                        {
                            // insert iostream after last include or at top
                            int insertPos = -1;
                            var lines = ccode.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');
                            for (int i = 0; i < lines.Length; i++)
                            {
                                if (lines[i].Trim().StartsWith("#include")) insertPos = i;
                            }
                            var sb = new System.Text.StringBuilder();
                            for (int i = 0; i < lines.Length; i++)
                            {
                                sb.AppendLine(lines[i]);
                                if (i == insertPos)
                                {
                                    sb.AppendLine("#include <iostream>");
                                }
                            }
                            ccode = sb.ToString();
                        }
                    }

                    // Add using namespace std; for simpler output if not already present
                    if (ccode.Contains("#include <iostream>") && !ccode.Contains("using namespace std;"))
                    {
                        // insert after the include block
                        int lastInclude = ccode.LastIndexOf("#include");
                        if (lastInclude >= 0)
                        {
                            int nl = ccode.IndexOf('\n', lastInclude);
                            if (nl >= 0)
                            {
                                // find end of include block
                                int pos = ccode.IndexOf('\n', nl + 1);
                                // simple: just insert after last include line
                                // locate the line where last #include appears
                                int insertAt = ccode.LastIndexOf('\n', ccode.IndexOf("#include <iostream>")) + 1;
                                if (insertAt <= 0) insertAt = 0;
                                ccode = ccode.Insert(insertAt + ("#include <iostream>\n").Length, "using namespace std;\n");
                            }
                        }
                    }

                    // Convert scanf(...) => cin >> var1 >> var2;
                    try
                    {
                        var scanfRe = new Regex(@"scanf\s*\(\s*""[^""]*""\s*,\s*([^)]+)\)", RegexOptions.Compiled);
                        ccode = scanfRe.Replace(ccode, m =>
                        {
                            var args = m.Groups[1].Value;
                            var parts = args.Split(',').Select(p => p.Replace("&", string.Empty).Trim()).Where(p => !string.IsNullOrEmpty(p)).ToArray();
                            if (parts.Length == 0) return "";
                            return "cin >> " + string.Join(" >> ", parts) +";";
                        });
                    }
                    catch (Exception exScanf) { System.Diagnostics.Debug.WriteLine($"[CppTraducteur] Conversion scanf: {exScanf.Message}"); }

                    // Convert simple printf patterns to cout
                    try
                    {
                        var printfRe = new Regex(@"printf\s*\(\s*""(?<fmt>[^""]*)""\s*(?:,\s*(?<args>[^)]*))?\)", RegexOptions.Compiled);
                        ccode = printfRe.Replace(ccode, m =>
                        {
                            string fmt = m.Groups["fmt"].Value;
                            string args = m.Groups["args"].Success ? m.Groups["args"].Value : null;
                            // if no args and ends with newline
                            bool endsWithNewline = fmt.EndsWith("\\n");
                            string cleanFmt = fmt.Replace("\\n", "");
                            if (string.IsNullOrEmpty(args))
                            {
                                if (string.IsNullOrEmpty(cleanFmt)) return "cout << endl;";
                                return "cout << \"" + cleanFmt.Replace("\"", "\\\"") + "\"" + (endsWithNewline ? " << endl;" : ";");
                            }
                            // split args
                            var argList = args.Split(',').Select(a => a.Trim()).Where(a => !string.IsNullOrEmpty(a)).ToArray();
                            // find simple % specifiers
                            var specRe = new Regex("%[0-9\\.]*[difs]", RegexOptions.Compiled);
                            var parts = specRe.Split(cleanFmt);
                            var specs = specRe.Matches(cleanFmt).Cast<Match>().Select(mm => mm.Value).ToArray();
                            var outParts = new List<string>();
                            for (int i = 0; i < parts.Length; i++)
                            {
                                var text = parts[i];
                                if (!string.IsNullOrEmpty(text)) outParts.Add("\"" + text.Replace("\"", "\\\"") + "\"");
                                if (i < specs.Length)
                                {
                                    // take corresponding arg if exists
                                    string arg = i < argList.Length ? argList[i] : "/*missing*/";
                                    outParts.Add(arg);
                                }
                            }
                            string join = string.Join(" << ", outParts);
                            if (endsWithNewline) join += " << endl";
                            return "cout << " + join + ";";
                        });
                    }
                    catch { }
                }

                // Convert C-style char arrays (used for 'chaine') to C++ std::string
                try
                {
                    // patterns: char name[100];  or char name[100] = "";
                    ccode = Regex.Replace(ccode, @"char\s+(\w+)\s*\[\s*\d+\s*\]\s*;",
                        m =>
                        {
                            var name = m.Groups[1].Value;
                            return "std::string " + name + ";";
                        }, RegexOptions.Compiled);

                    // If we introduced std::string, ensure include <string>
                    if (ccode.Contains("std::string") && !ccode.Contains("#include <string>"))
                    {
                        int insertPos = -1;
                        var lines = ccode.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');
                        for (int i = 0; i < lines.Length; i++) if (lines[i].Trim().StartsWith("#include")) insertPos = i;
                        var sb2 = new System.Text.StringBuilder();
                        for (int i = 0; i < lines.Length; i++)
                        {
                            sb2.AppendLine(lines[i]);
                            if (i == insertPos)
                            {
                                sb2.AppendLine("#include <string>");
                            }
                        }
                        ccode = sb2.ToString();
                    }
                }
                catch (Exception exStr) { System.Diagnostics.Debug.WriteLine($"[CppTraducteur] Conversion string C++: {exStr.Message}"); }

                return ccode;
            }
            catch (Exception ex)
            {
                return "// Erreur de traduction C++: " + ex.Message + "\n" + ex.StackTrace;
            }
        }

        public string TraduireInstruction(string ligne)
        {
            return TraduireInstruction(ligne, new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase));
        }

        public string TraduireInstruction(string ligne, IDictionary<string, string> externalVarTypes)
        {
            if (string.IsNullOrWhiteSpace(ligne)) return string.Empty;
            // 1) déclarations spécifiques C++ (tableau/variable)
            try
            {
                var l = ligne.Trim();
                if (l.EndsWith(";")) l = l.Substring(0, l.Length - 1).TrimEnd();
                if (System.Text.RegularExpressions.Regex.IsMatch(l, @"^\w+\s*:\s*tableau", System.Text.RegularExpressions.RegexOptions.IgnoreCase)
                    || System.Text.RegularExpressions.Regex.IsMatch(l, @"^\w+\s*:\s*\w+$"))
                {
                    var decl = TranslationUtils.TranslateVariableDeclaration(l, "C++");
                    if (!string.IsNullOrWhiteSpace(decl) && !decl.StartsWith("// Déclaration non reconnue"))
                    {
                        var info = TranslationUtils.ParseDeclaration(l, "C++");
                        if (info.Item1 && !externalVarTypes.ContainsKey(info.Item2)) externalVarTypes[info.Item2] = info.Item3;
                        return decl;
                    }
                }

                // 2) boucles
                var loop = TranslationUtils.TranslateLoop(l, "C++");
                if (!string.IsNullOrEmpty(loop)) return loop;
            }
            catch (Exception exInstr) { System.Diagnostics.Debug.WriteLine($"[CppTraducteur] TraduireInstruction: {exInstr.Message}"); }

            // Fallback: déléguer au traducteur C avec contexte
            var ctrad = new CTraducteur();
            var cRes = ctrad.TraduireInstruction(ligne, externalVarTypes);
            // Ajuster types/includes si nécessaire via FunctionMapper
            cRes = FunctionMapper.PostProcessGeneratedCode(cRes, "C++");
            return cRes;
        }
    }
}

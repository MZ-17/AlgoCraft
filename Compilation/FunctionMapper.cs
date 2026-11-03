using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Text;

namespace Compilation
{
    internal static class FunctionMapper
    {
        // Mapage de fonctions algorithmique (FR) vers représentation par langage
        private static readonly Dictionary<string, Dictionary<string, string>> _map = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
        {
            { "C", new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase) {
                    { "absolu", "fabs" },
                    { "racine", "sqrt" },
                    { "cos", "cos" },
                    { "sin", "sin" },
                    { "tan", "tan" },
                    { "maximum", "fmax" },
                    { "minimum", "fmin" },
                    { "puissance", "pow" },
                    { "arrondi", "round" },
                    { "logarithme", "log" },
                    { "exponentielle", "exp" },
                    { "alea", "rand" }
                }
            },
            { "Python", new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase) {
                    { "absolu", "abs" },
                    { "racine", "math.sqrt" },
                    { "cos", "math.cos" },
                    { "sin", "math.sin" },
                    { "tan", "math.tan" },
                    { "maximum", "max" },
                    { "minimum", "min" },
                    { "puissance", "math.pow" },
                    { "arrondi", "round" },
                    { "logarithme", "math.log" },
                    { "exponentielle", "math.exp" },
                    { "alea", "random.random" }
                }
            },
            { "C#", new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase) {
                    { "absolu", "Math.Abs" },
                    { "racine", "Math.Sqrt" },
                    { "cos", "Math.Cos" },
                    { "sin", "Math.Sin" },
                    { "tan", "Math.Tan" },
                    { "maximum", "Math.Max" },
                    { "minimum", "Math.Min" },
                    { "puissance", "Math.Pow" },
                    { "arrondi", "Math.Round" },
                    { "logarithme", "Math.Log" },
                    { "exponentielle", "Math.Exp" },
                    { "alea", "new Random().NextDouble" }
                }
            },
            { "Java", new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase) {
                    { "absolu", "Math.abs" },
                    { "racine", "Math.sqrt" },
                    { "cos", "Math.cos" },
                    { "sin", "Math.sin" },
                    { "tan", "Math.tan" },
                    { "maximum", "Math.max" },
                    { "minimum", "Math.min" },
                    { "puissance", "Math.pow" },
                    { "arrondi", "Math.round" },
                    { "logarithme", "Math.log" },
                    { "exponentielle", "Math.exp" },
                    { "alea", "Math.random" }
                }
            }
        };

        // Detecte les fonctions utilisées (par mots clés simples)
        public static HashSet<string> DetectUsedFunctions(string code)
        {
            var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(code)) return found;

            foreach (var func in new[] { "absolu","racine","cos","sin","tan","maximum","minimum","puissance","arrondi","logarithme","exponentielle","alea" })
            {
                var rx = new Regex("\\b" + Regex.Escape(func) + "\\s*\\(", RegexOptions.IgnoreCase);
                if (rx.IsMatch(code)) found.Add(func);
            }
            return found;
        }

        // Appliquer le mapping sur un code déjà généré (remplace les appels de fonctions et ajoute imports simples)
        public static string PostProcessGeneratedCode(string code, string langage)
        {
            if (string.IsNullOrEmpty(code) || string.IsNullOrEmpty(langage)) return code;

            langage = langage.Trim();
            var used = DetectUsedFunctions(code);
            if (used.Count == 0) return code;

            if (!_map.ContainsKey(langage)) return code;

            var mapping = _map[langage];
            string result = code;

            // Remplacer les fonctions (mot suivi d'une parenthèse)
            foreach (var func in used)
            {
                if (!mapping.ContainsKey(func)) continue;
                string replacement = mapping[func];
                // Remplacer avec respect des parenthèses
                var rx = new Regex("\\b" + Regex.Escape(func) + "\\s*\\(", RegexOptions.IgnoreCase);
                result = rx.Replace(result, replacement + "(");
            }

            // Ajouter les imports / includes si nécessaire
            if (langage.Equals("C", StringComparison.OrdinalIgnoreCase))
            {
                if (used.Contains("racine") || used.Contains("puissance") || used.Contains("absolu") || used.Contains("cos") || used.Contains("sin") || used.Contains("tan") || used.Contains("logarithme") || used.Contains("exponentielle") )
                {
                    if (!result.Contains("#include <math.h>"))
                    {
                        result = result.Replace("// Code généré automatiquement par AlgoCraft", "// Code généré automatiquement par AlgoCraft\n#include <math.h>");
                    }
                }
            }

            // Always ensure common C headers if code looks like C generated code
            if (langage.Equals("C", StringComparison.OrdinalIgnoreCase))
            {
                // ensure stdio, string, stdlib, stdbool are present for typical generated code
                if (!result.Contains("#include <stdio.h>")) result = result.Replace("// Code généré automatiquement par AlgoCraft", "// Code généré automatiquement par AlgoCraft\n#include <stdio.h>");
                if (!result.Contains("#include <string.h>") && result.Contains("str")) result = result.Replace("#include <stdio.h>", "#include <stdio.h>\n#include <string.h>");
                if (!result.Contains("#include <stdlib.h>")) result = result.Replace("#include <stdio.h>", "#include <stdio.h>\n#include <stdlib.h>");
                if (!result.Contains("#include <stdbool.h>")) result = result.Replace("#include <stdio.h>", "#include <stdio.h>\n#include <stdbool.h>");
            }

            if (langage.Equals("Python", StringComparison.OrdinalIgnoreCase))
            {
                var sb = new StringBuilder();
                // Ensure import math and random if needed
                bool needMath = used.Overlaps(new[] { "racine","puissance","cos","sin","tan","logarithme","exponentielle","maximum","minimum" });
                bool needRandom = used.Contains("alea");

                if (needMath || needRandom)
                {
                    // Insert imports after any existing header lines
                    var lines = result.Split(new[] { '\n' }, StringSplitOptions.None);
                    int insertAt = 0;
                    for (int i = 0; i < lines.Length; i++)
                    {
                        if (!string.IsNullOrWhiteSpace(lines[i])) { insertAt = i; break; }
                    }
                    // prepend imports
                    var pre = new List<string>();
                    pre.Add("import sys");
                    if (needMath) pre.Add("import math");
                    if (needRandom) pre.Add("import random");
                    // rebuild
                    sb.AppendLine(string.Join("\n", pre));
                    for (int i = 0; i < lines.Length; i++) sb.AppendLine(lines[i]);
                    result = sb.ToString();
                }
            }

            if (langage.Equals("C#", StringComparison.OrdinalIgnoreCase))
            {
                // ensure using System; present
                if (!result.Contains("using System;"))
                {
                    result = result.Replace("// Code généré automatiquement par AlgoCraft", "// Code généré automatiquement par AlgoCraft\nusing System;");
                }
                // Add commonly used namespaces
                if (!result.Contains("using System.Collections.Generic;") && result.Contains("List<"))
                    result = result.Replace("using System;", "using System;\nusing System.Collections.Generic;");
            }

            if (langage.Equals("Java", StringComparison.OrdinalIgnoreCase))
            {
                // Add java.util if collections or Random are used
                if (result.Contains("Random") || result.Contains("List<") || result.Contains("ArrayList"))
                {
                    if (!result.Contains("import java.util.*;"))
                    {
                        result = result.Replace("// Code généré automatiquement par AlgoCraft", "// Code généré automatiquement par AlgoCraft\nimport java.util.*;");
                    }
                }
            }

            // C++: ensure common headers
            if (langage.Equals("C++", StringComparison.OrdinalIgnoreCase))
            {
                if (!result.Contains("#include <iostream>") && result.Contains("std::cout")) result = result.Replace("// Code généré automatiquement par AlgoCraft", "// Code généré automatiquement par AlgoCraft\n#include <iostream>");
                if (!result.Contains("#include <string>") && result.Contains("std::string")) result = result.Replace("#include <iostream>", "#include <iostream>\n#include <string>");
                if (!result.Contains("#include <cmath>") && (used.Contains("racine") || used.Contains("puissance") || used.Contains("cos") || used.Contains("sin") || used.Contains("tan"))) result = result.Replace("// Code généré automatiquement par AlgoCraft", "// Code généré automatiquement par AlgoCraft\n#include <cmath>");
            }

            return result;
        }
    }
}

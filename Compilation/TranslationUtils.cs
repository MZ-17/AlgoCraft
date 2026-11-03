using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Compilation
{
    internal static class TranslationUtils
    {
        private static readonly Dictionary<string, Dictionary<string, string>> TypeMap = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
        {
            { "C", new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){
                    {"entier","int"},{"reel","float"},{"chaine","char"},{"booleen","bool"}
                }
            },
            { "C++", new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){
                    {"entier","int"},{"reel","float"},{"chaine","std::string"},{"booleen","bool"}
                }
            },
            { "Java", new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){
                    {"entier","int"},{"reel","double"},{"chaine","String"},{"booleen","boolean"}
                }
            },
            { "Python", new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){
                    {"entier","int"},{"reel","float"},{"chaine","str"},{"booleen","bool"}
                }
            }
        };

        public static string MapType(string algoType, string langage)
        {
            if (string.IsNullOrWhiteSpace(algoType)) return algoType;
            if (string.IsNullOrWhiteSpace(langage)) return algoType;
            if (!TypeMap.ContainsKey(langage)) return algoType;
            var map = TypeMap[langage];
            return map.ContainsKey(algoType.ToLower()) ? map[algoType.ToLower()] : algoType;
        }

        // Traduire une déclaration simple de la forme: "nom : type" ou "nom : tableau[...] de type"
        public static string TranslateVariableDeclaration(string ligne, string langage)
        {
            if (string.IsNullOrWhiteSpace(ligne)) return "";
            // normaliser: enlever point-virgule final et espaces
            ligne = ligne.Trim();
            if (ligne.EndsWith(";")) ligne = ligne.Substring(0, ligne.Length - 1).TrimEnd();

            // tableau 1D
            var m1 = Regex.Match(ligne, @"^(\w+)\s*:\s*tableau\s*\[\s*(\d+)\s*\]\s*de\s*(\w+)$", RegexOptions.IgnoreCase);
            if (m1.Success)
            {
                string nom = m1.Groups[1].Value;
                string taille = m1.Groups[2].Value;
                string typeAlgo = m1.Groups[3].Value;
                string t = MapType(typeAlgo, langage);
                switch (langage.ToLower())
                {
                    case "c": return t + " " + nom + "[" + taille + "];";
                    case "c++": return t + " " + nom + "[" + taille + "];";
                    case "java": return t + "[] " + nom + " = new " + t + "[" + taille + "];";
                    case "python": return nom + " = [" + GetPythonDefault(typeAlgo) + "] * " + taille;
                }
            }

            // tableau 2D
            var m2 = Regex.Match(ligne, @"^(\w+)\s*:\s*tableau\s*\[\s*(\d+)\s*,\s*(\d+)\s*\]\s*de\s*(\w+)$", RegexOptions.IgnoreCase);
            if (m2.Success)
            {
                string nom = m2.Groups[1].Value;
                string t1 = m2.Groups[2].Value;
                string t2 = m2.Groups[3].Value;
                string typeAlgo = m2.Groups[4].Value;
                string t = MapType(typeAlgo, langage);
                switch (langage.ToLower())
                {
                    case "c": return t + " " + nom + "[" + t1 + "][" + t2 + "];";
                    case "c++": return t + " " + nom + "[" + t1 + "][" + t2 + "];";
                    case "java": return t + "[][] " + nom + " = new " + t + "[" + t1 + "][" + t2 + "];";
                    case "python": return nom + " = [[" + GetPythonDefault(typeAlgo) + "]*" + t2 + "]*" + t1;
                }
            }

            // variable simple
            var m = Regex.Match(ligne, "^(\\w+)\\s*:\\s*(\\w+)$");
            if (m.Success)
            {
                string nom = m.Groups[1].Value;
                string typeAlgo = m.Groups[2].Value;
                string t = MapType(typeAlgo, langage);
                switch (langage.ToLower())
                {
                    case "c":
                        if (t == "char") return $"{t} {nom}[100];"; else return $"{t} {nom};";
                    case "c++":
                        if (t == "std::string") return $"{t} {nom};"; else return $"{t} {nom};";
                    case "java":
                        if (t == "String") return $"{t} {nom} = \"\";"; else return $"{t} {nom} = {GetJavaDefault(t)};";
                    case "python":
                        return $"{nom} = {GetPythonDefault(typeAlgo)}";
                }
            }

            return "// Déclaration non reconnue: " + ligne;
        }

        private static string GetCDefault(string type)
        {
            switch (type)
            {
                case "int": return "0";
                case "double": return "0.0";
                case "float": return "0.0f";
                case "bool": return "false";
                case "char": return "'\\0'";
                default: return "0";
            }
        }

        private static string GetJavaDefault(string type)
        {
            switch (type)
            {
                case "int": return "0";
                case "double": return "0.0";
                case "boolean": return "false";
                case "String": return "\"\"";
                default: return "null";
            }
        }

        private static string GetPythonDefault(string typeAlgo)
        {
            switch (typeAlgo.ToLower())
            {
                case "entier": return "0";
                case "reel": return "0.0";
                case "chaine": return "\"\"";
                case "booleen": return "False";
                default: return "None";
            }
        }

        // Traduire les boucles 'Pour', 'Tant que', 'Repeter'
        public static string TranslateLoop(string ligne, string langage)
        {
            if (string.IsNullOrWhiteSpace(ligne)) return null;
            // Pour: Pour i allant de A à B Faire
            var m = Regex.Match(ligne, @"^\s*Pour\s+(\w+)\s*(?:allant de|<-|=|de)\s*(.+?)\s+à\s+(.+?)(?:\s+Faire)?\s*$", RegexOptions.IgnoreCase);
            if (m.Success)
            {
                string var = m.Groups[1].Value;
                string debut = m.Groups[2].Value.Trim();
                string fin = m.Groups[3].Value.Trim();
                switch (langage.ToLower())
                {
                    case "c":
                    case "c++":
                        return $"for (int {var} = {debut}; {var} <= {fin}; {var}++) {{";
                    case "java":
                        return $"for (int {var} = {debut}; {var} <= {fin}; {var}++) {{";
                    case "python":
                        return $"for {var} in range({debut}, {fin} + 1):";
                }
            }

            // Tant que: Tant que condition Faire
            m = Regex.Match(ligne, @"^\s*Tant\s*que\s+(.+?)\s+Faire\s*$", RegexOptions.IgnoreCase);
            if (m.Success)
            {
                string cond = m.Groups[1].Value.Trim();
                switch (langage.ToLower())
                {
                    case "c":
                    case "c++":
                    case "java":
                        return $"while ({cond}) {{";
                    case "python":
                        return $"while {cond}:";
                }
            }

            // Repeter ... Jusqu'a condition -> do/while
            if (ligne.Trim().Equals("Repeter", StringComparison.OrdinalIgnoreCase))
            {
                switch (langage.ToLower())
                {
                    case "c":
                    case "c++":
                    case "java":
                        return "do {";
                    case "python":
                        return "while True:"; // python will need special handling for Jusqu'a
                }
            }

            return null;
        }

        // Parser une déclaration et retourner les infos utiles
        // Retourne (success, nom, typeMappe, isArray, is2D, size1, size2)
        public static Tuple<bool, string, string, bool, bool, int, int> ParseDeclaration(string ligne, string langage)
        {
            if (string.IsNullOrWhiteSpace(ligne)) return Tuple.Create(false, (string)null, (string)null, false, false, 0, 0);
            ligne = ligne.Trim();
            if (ligne.EndsWith(";")) ligne = ligne.Substring(0, ligne.Length - 1).TrimEnd();

            // 1D tableau
            var m1 = Regex.Match(ligne, @"^(\w+)\s*:\s*tableau\s*\[\s*(\d+)\s*\]\s*de\s*(\w+)$", RegexOptions.IgnoreCase);
            if (m1.Success)
            {
                string nom = m1.Groups[1].Value;
                int taille = int.Parse(m1.Groups[2].Value);
                string typeAlgo = m1.Groups[3].Value;
                string t = MapType(typeAlgo, langage);
                return Tuple.Create(true, nom, t + "[]", true, false, taille, 0);
            }

            // 2D tableau
            var m2 = Regex.Match(ligne, @"^(\w+)\s*:\s*tableau\s*\[\s*(\d+)\s*,\s*(\d+)\s*\]\s*de\s*(\w+)$", RegexOptions.IgnoreCase);
            if (m2.Success)
            {
                string nom = m2.Groups[1].Value;
                int t1 = int.Parse(m2.Groups[2].Value);
                int t2 = int.Parse(m2.Groups[3].Value);
                string typeAlgo = m2.Groups[4].Value;
                string t = MapType(typeAlgo, langage);
                return Tuple.Create(true, nom, t + "[][]", false, true, t1, t2);
            }

            // variable simple
            var m = Regex.Match(ligne, "^(\\w+)\\s*:\\s*(\\w+)$");
            if (m.Success)
            {
                string nom = m.Groups[1].Value;
                string typeAlgo = m.Groups[2].Value;
                string t = MapType(typeAlgo, langage);
                return Tuple.Create(true, nom, t, false, false, 0, 0);
            }

            return Tuple.Create(false, (string)null, (string)null, false, false, 0, 0);
        }

        // Traduire une affectation sur un élément de tableau, ex: "tab[ i ] <- expr"
        // Retourne null si la ligne n'est pas une affectation de tableau.
        public static string TranslateArrayAssignment(string ligne, string langage)
        {
            if (string.IsNullOrWhiteSpace(ligne)) return null;
            // Pattern général: name [ index ] <- expr
            // 3D or 2D or 1D patterns
            var m3 = Regex.Match(ligne.Trim(), @"^(\w+)\s*\[\s*(.+?)\s*,\s*(.+?)\s*,\s*(.+?)\s*\]\s*<-\s*(.+)$");
            if (m3.Success)
            {
                string name = m3.Groups[1].Value;
                string i1 = m3.Groups[2].Value.Trim();
                string i2 = m3.Groups[3].Value.Trim();
                string i3 = m3.Groups[4].Value.Trim();
                string expr = m3.Groups[5].Value.Trim();
                switch ((langage ?? "").ToLower())
                {
                    case "c":
                    case "c++":
                        return name + "[" + i1 + "][" + i2 + "][" + i3 + "] = " + expr + ";";
                    case "java":
                        return name + "[" + i1 + "][" + i2 + "][" + i3 + "] = " + expr + ";";
                    case "python":
                        return name + "[" + i1 + "][" + i2 + "][" + i3 + "] = " + expr;
                    default:
                        return name + "[" + i1 + "][" + i2 + "][" + i3 + "] = " + expr + ";";
                }
            }

            var m2 = Regex.Match(ligne.Trim(), @"^(\w+)\s*\[\s*(.+?)\s*,\s*(.+?)\s*\]\s*<-\s*(.+)$");
            if (m2.Success)
            {
                string name = m2.Groups[1].Value;
                string i1 = m2.Groups[2].Value.Trim();
                string i2 = m2.Groups[3].Value.Trim();
                string expr = m2.Groups[4].Value.Trim();
                switch ((langage ?? "").ToLower())
                {
                    case "c":
                    case "c++":
                        return name + "[" + i1 + "][" + i2 + "] = " + expr + ";";
                    case "java":
                        return name + "[" + i1 + "][" + i2 + "] = " + expr + ";";
                    case "python":
                        return name + "[" + i1 + "][" + i2 + "] = " + expr;
                    default:
                        return name + "[" + i1 + "][" + i2 + "] = " + expr + ";";
                }
            }

            var m1 = Regex.Match(ligne.Trim(), @"^(\w+)\s*\[\s*(.+?)\s*\]\s*<-\s*(.+)$");
            if (m1.Success)
            {
                string name = m1.Groups[1].Value;
                string index = m1.Groups[2].Value.Trim();
                string expr = m1.Groups[3].Value.Trim();
                switch ((langage ?? "").ToLower())
                {
                    case "c":
                    case "c++":
                        return name + "[" + index + "] = " + expr + ";";
                    case "java":
                        return name + "[" + index + "] = " + expr + ";";
                    case "python":
                        return name + "[" + index + "] = " + expr;
                    default:
                        return name + "[" + index + "] = " + expr + ";";
                }
            }

            return null;
        }

        // Traduire un accès à un élément de tableau dans une expression : reste identique pour la plupart
        public static string TranslateArrayAccessExpression(string expr, string langage)
        {
            if (string.IsNullOrWhiteSpace(expr)) return expr;
            // Pour l'instant, on renvoie tel quel. Les traducteurs peuvent appeler cette méthode
            // pour centraliser d'éventuelles adaptations futures (ex: conversion d'indices ou fonctions).
            return expr;
        }
    }
}

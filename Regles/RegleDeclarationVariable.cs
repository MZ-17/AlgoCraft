using System;
using System.Text.RegularExpressions;
using Models;

namespace Regles
{
    public class RegleDeclarationVariable : RegleTraduction
    {
        public override string Nom => "DeclarationVariable";

        public override bool EstApplicable(string ligne, ContexteTraduction contexte)
        {
            return Regex.IsMatch(ligne.Trim(), @"^\w+\s*:\s*\w+$");
        }

        public override string Appliquer(string ligne, ContexteTraduction contexte)
        {
            var parties = ligne.Split(':');
            var nom = parties[0].Trim();
            var typeAlgo = parties[1].Trim().ToLower();

            contexte.AjouterVariable(nom, typeAlgo);

            switch (contexte.LangageCible)
            {
                case "C":
                    return ConvertirTypeC(typeAlgo) + " " + nom + ";";
                case "C#":
                    return ConvertirTypeCSharp(typeAlgo) + " " + nom + ";";
                case "Java":
                    return ConvertirTypeJava(typeAlgo) + " " + nom + ";";
                case "Python":
                    return nom + " = " + GetValeurParDefaut(typeAlgo);
                default:
                    return "// " + ligne;
            }
        }

        private string ConvertirTypeC(string typeAlgo)
        {
            switch (typeAlgo)
            {
                case "entier": return "int";
                case "reel": return "double";
                case "chaine": return "char[100]";
                case "booleen": return "int";
                default: return "int";
            }
        }

        private string ConvertirTypeCSharp(string typeAlgo)
        {
            switch (typeAlgo)
            {
                case "entier": return "int";
                case "reel": return "double";
                case "chaine": return "string";
                case "booleen": return "bool";
                default: return "object";
            }
        }

        private string ConvertirTypeJava(string typeAlgo)
        {
            switch (typeAlgo)
            {
                case "entier": return "int";
                case "reel": return "double";
                case "chaine": return "String";
                case "booleen": return "boolean";
                default: return "Object";
            }
        }

        private string GetValeurParDefaut(string typeAlgo)
        {
            switch (typeAlgo)
            {
                case "entier":
                    return "0";
                case "reel":
                    return "0.0";
                case "chaine":
                    return "\"\"";
                case "booleen":
                    return "False";
                default:
                    return "None";
            }
        }
    }
}
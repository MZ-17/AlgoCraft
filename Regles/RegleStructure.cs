using Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Regles
{
    public class RegleStructure : RegleTraduction
    {
        public override string Nom => "Structure";

        public override bool EstApplicable(string ligne, ContexteTraduction contexte)
        {
            return ligne.Trim().StartsWith("Structure ");
        }

        public override string Appliquer(string ligne, ContexteTraduction contexte)
        {
            var nomStructure = ligne.Replace("Structure", "").Trim();

            contexte.AjouterStructure(nomStructure, GetTypeStructure(contexte.LangageCible));

            switch (contexte.LangageCible)
            {
                case "C":
                    return "struct " + nomStructure;
                case "C#":
                    return "public class " + nomStructure;
                case "Java":
                    return "public class " + nomStructure;
                case "Python":
                    return "class " + nomStructure + ":";
                default:
                    return "// Structure " + nomStructure;
            }
        }

        private string GetTypeStructure(string langage)
        {
            switch (langage)
            {
                case "C":
                    return "struct";
                case "C#":
                    return "class";
                case "Java":
                    return "class";
                case "Python":
                    return "class";
                default:
                    return "unknown";
            }
        }
    }

    }

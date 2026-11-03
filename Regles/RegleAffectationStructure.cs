using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Models;

namespace Regles
{
    public class RegleAffectationStructure : RegleTraduction
    {
        public override string Nom => "AffectationStructure";

        public override bool EstApplicable(string ligne, ContexteTraduction contexte)
        {
            return ligne.Contains(".") && ligne.Contains("<-");
        }

        public override string Appliquer(string ligne, ContexteTraduction contexte)
        {
            var parties = ligne.Split(new[] { "<-" }, 2, StringSplitOptions.None);
            var gauche = parties[0].Trim();
            var droite = parties[1].Trim();

            // Traduire l'opérateur d'affectation selon le langage cible
            string operateur;
            switch (contexte.LangageCible)
            {
                case "Python":
                    operateur = "=";
                    break;
                default:
                    operateur = "=";
                    break;
            }

            return gauche + " " + operateur + " " + droite;
        }
    }
}

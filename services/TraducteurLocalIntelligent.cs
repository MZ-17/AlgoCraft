using System;
using System.Collections.Generic;
using System.Linq; // 🔥 AJOUTER
using System.Text; // 🔥 AJOUTER
using Models;
using Regles;

namespace Services
{
    public class TraducteurLocalIntelligent
    {
        private readonly List<RegleTraduction> _regles;
        private readonly CacheTraduction _cache;

        public TraducteurLocalIntelligent()
        {
            _regles = ChargerRegles();
            _cache = new CacheTraduction();
        }

        public ResultatTraduction Traduire(string codeAlgo, string langageCible)
        {
            var chrono = System.Diagnostics.Stopwatch.StartNew();

            try
            {
                var contexte = new ContexteTraduction { LangageCible = langageCible };
                var lignes = codeAlgo.Split('\n');
                var resultat = new StringBuilder();

                // En-tête selon le langage
                resultat.AppendLine(GenererEnTete(langageCible));

                foreach (var ligne in lignes)
                {
                    var ligneTraduite = TraduireLigne(ligne, contexte);
                    if (!string.IsNullOrEmpty(ligneTraduite))
                    {
                        resultat.AppendLine(ligneTraduite);
                    }
                }

                // Pied de page selon le langage
                resultat.AppendLine(GenererPied(langageCible));

                var codeTraduit = resultat.ToString();

                chrono.Stop();

                return new ResultatTraduction
                {
                    CodeTraduit = codeTraduit,
                    Source = "Local",
                    Reussi = true,
                    Duree = chrono.Elapsed
                };
            }
            catch (Exception ex)
            {
                chrono.Stop();
                return new ResultatTraduction
                {
                    CodeTraduit = $"// Erreur de traduction: {ex.Message}",
                    Source = "Local",
                    Reussi = false,
                    Duree = chrono.Elapsed,
                    Avertissements = { $"Erreur: {ex.Message}" }
                };
            }
        }

        private string TraduireLigne(string ligne, ContexteTraduction contexte)
        {
            var ligneTrim = ligne.Trim();

            if (string.IsNullOrWhiteSpace(ligneTrim))
                return ligne;

            if (ligneTrim.StartsWith("//"))
                return TraduireCommentaire(ligneTrim, contexte.LangageCible);

            // Appliquer les règles dans l'ordre de priorité
            var reglesApplicables = _regles
                .Where(r => r.EstApplicable(ligneTrim, contexte))
                .OrderBy(r => r.Priorite)
                .ToList();

            if (reglesApplicables.Any())
            {
                var ligneTraduite = ligneTrim;
                foreach (var regle in reglesApplicables)
                {
                    ligneTraduite = regle.Appliquer(ligneTraduite, contexte);
                }
                return AjouterIndentation(ligne, ligneTraduite);
            }

            // Fallback - ligne non reconnue
            return $"// {ligneTrim} (non traduit)";
        }

        private string TraduireCommentaire(string commentaire, string langageCible)
        {
            switch (langageCible)
            {
                case "Python":
                    return "#" + commentaire.Substring(2);
                default:
                    return commentaire;
            }
        }

        private string AjouterIndentation(string ligneOriginale, string ligneTraduite)
        {
            var indentation = "";
            foreach (char c in ligneOriginale)
            {
                if (c == ' ' || c == '\t')
                    indentation += c;
                else
                    break;
            }
            return indentation + ligneTraduite;
        }

        private List<RegleTraduction> ChargerRegles()
        {
            return new List<RegleTraduction>
            {
                new RegleStructure(),
                new RegleDeclarationVariable(),
                new RegleAffectationStructure()
                // Les autres règles seront ajoutées plus tard
            };
        }

        private string GenererEnTete(string langageCible)
        {
            switch (langageCible)
            {
                case "C":
                    return "// Code généré par AlgoCraft\n#include <stdio.h>\n#include <math.h>\n\nint main()\n{";
                case "C#":
                    return "// Code généré par AlgoCraft\nusing System;\n\nclass Programme\n{\n    static void Main()\n    {";
                case "Java":
                    return "// Code généré par AlgoCraft\nimport java.util.Scanner;\n\npublic class Programme {\n    public static void main(String[] args) {";
                case "Python":
                    return "# Code généré par AlgoCraft";
                default:
                    return "// Code généré par AlgoCraft - Langage: " + langageCible;
            }
        }

        private string GenererPied(string langageCible)
        {
            switch (langageCible)
            {
                case "C":
                    return "    return 0;\n}";
                case "C#":
                    return "    }\n}";
                case "Java":
                    return "    }\n}";
                case "Python":
                    return "# Fin du programme";
                default:
                    return "// Fin";
            }
        }
    }
}
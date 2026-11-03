using System;
using System.Collections.Generic;
using System.Linq;
using DAL;
using Models;

namespace BLL
{
    public class SuggestionBLL : ISuggestionBLL
    {
        private readonly ISuggestionDAL _suggestionDAL;
        private bool _estEnAnglais = false;

        public SuggestionBLL()
        {
            _suggestionDAL = new SuggestionDAL();
        }

        public void ChangerLangue(bool estEnAnglais)
        {
            _estEnAnglais = estEnAnglais;
        }


        public SuggestionBLL(ISuggestionDAL suggestionDAL)
        {
            _suggestionDAL = suggestionDAL;
        }

        public List<Suggestion> GetSuggestions(string codeActuel)
        {
            // Appelez directement la méthode existante au lieu de GetSuggestionsBase
            var suggestions = GetSuggestionsFiltrees(GetMotCourant(codeActuel));

            if (_estEnAnglais)
            {
                return TraduireSuggestions(suggestions);
            }

            return suggestions;
        }



        private static readonly Dictionary<string, string> _traductionsMots =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "Algorithme",     "Algorithm"      },
                { "Variables",      "Variables"      },
                { "Debut",          "Begin"          },
                { "Fin",            "End"            },
                { "Structure",      "Structure"      },
                { "FinStructure",   "EndStructure"   },
                { "Ecrire",         "Print"          },
                { "Lire",           "Read"           },
                { "Si",             "If"             },
                { "Alors",          "Then"           },
                { "Sinon",          "Else"           },
                { "FinSi",          "EndIf"          },
                { "Pour",           "For"            },
                { "FinPour",        "EndFor"         },
                { "Faire",          "Do"             },
                { "Tant",           "While"          },
                { "FinTantQue",     "EndWhile"       },
                { "Repeter",        "Repeat"         },
                { "Jusqua",         "Until"          },
                { "Procedure",      "Procedure"      },
                { "Fonction",       "Function"       },
                { "DebutProcedure", "BeginProcedure" },
                { "FinProcedure",   "EndProcedure"   },
                { "DebutFonction",  "BeginFunction"  },
                { "FinFonction",    "EndFunction"    },
                { "Retourne",       "Return"         },
                { "Absolu",         "Abs"            },
                { "Racine",         "Sqrt"           },
                { "Puissance",      "Power"          },
                { "Maximum",        "Max"            },
                { "Minimum",        "Min"            },
                { "Modulo",         "Modulo"         },
                { "Signe",          "Sign"           },
                { "entier",         "integer"        },
                { "reel",           "real"           },
                { "chaine",         "string"         },
                { "booleen",        "boolean"        },
                { "Tableau",        "Array"          },
            };

        private static readonly Dictionary<string, string> _traductionsDescriptions =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "Début d'un algorithme",          "Start of an algorithm"          },
                { "Section des variables",           "Variables section"              },
                { "Début du programme",              "Program start"                  },
                { "Fin du programme",                "Program end"                    },
                { "Afficher un message",             "Display a message"              },
                { "Lire une variable",               "Read a variable"                },
                { "Condition SI",                    "IF condition"                   },
                { "Bloc alors",                      "Then block"                     },
                { "Bloc sinon",                      "Else block"                     },
                { "Fin condition",                   "End condition"                  },
                { "Boucle POUR",                     "FOR loop"                       },
                { "Fin boucle POUR",                 "End FOR loop"                   },
                { "Boucle TANT QUE",                 "WHILE loop"                     },
                { "Début boucle",                    "Loop start"                     },
                { "Fin boucle TANT QUE",             "End WHILE loop"                 },
                { "Boucle REPETER",                  "REPEAT loop"                    },
                { "Condition JUSQU'À",               "UNTIL condition"                },
                { "Déclarer une procédure",          "Declare a procedure"            },
                { "Déclarer une fonction",           "Declare a function"             },
                { "Début procédure",                 "Procedure start"                },
                { "Fin procédure",                   "Procedure end"                  },
                { "Début fonction",                  "Function start"                 },
                { "Fin fonction",                    "Function end"                   },
                { "Retourner valeur",                "Return value"                   },
                { "Valeur absolue",                  "Absolute value"                 },
                { "Racine carrée",                   "Square root"                    },
                { "Puissance",                       "Power"                          },
                { "Maximum de deux valeurs",         "Maximum of two values"          },
                { "Minimum de deux valeurs",         "Minimum of two values"          },
                { "Reste de la division",            "Division remainder"             },
                { "Signe d'un nombre",               "Sign of a number"               },
                { "Type entier",                     "Integer type"                   },
                { "Type réel",                       "Real type"                      },
                { "Type chaîne",                     "String type"                    },
                { "Type booléen",                    "Boolean type"                   },
                { "Type Tableau",                    "Array type"                     },
                { "Affectation",                     "Assignment"                     },
                { "Déclarer une structure",          "Declare a structure"            },
                { "Fin de structure",                "End structure"                  },
            };

        private List<Suggestion> TraduireSuggestions(List<Suggestion> suggestions)
        {
            foreach (var suggestion in suggestions)
            {
                if (_traductionsMots.TryGetValue(suggestion.Mot, out string motTraduit))
                    suggestion.Mot = motTraduit;

                if (_traductionsDescriptions.TryGetValue(suggestion.Description, out string descTraduite))
                    suggestion.Description = descTraduite;
            }
            return suggestions;
        }


        public List<Suggestion> GetSuggestionsFiltrees(string prefix)
        {
            return _suggestionDAL.GetSuggestionsByPrefix(prefix);
        }

        public void AjouterSuggestionPersonnalisee(Suggestion suggestion)
        {
            _suggestionDAL.AddSuggestion(suggestion);
        }

        private string GetDerniereLigne(string code)
        {
            if (string.IsNullOrEmpty(code))
                return "";

            var lignes = code.Split('\n');
            return lignes.Last().Trim();
        }

        private string GetMotCourant(string ligne)
        {
            if (string.IsNullOrEmpty(ligne))
                return "";

            // Trouve le dernier mot en cours de frappe
            var parties = ligne.Split(' ', '\t', '(', ')', '<', '-');
            return parties.Last().Trim();
        }

        private List<Suggestion> GetSuggestionsContextuelles(string code)
        {
            var suggestions = new List<Suggestion>();

            // Analyse le contexte pour des suggestions intelligentes
            if (code.Contains("Si") && !code.Contains("Alors"))
            {
                suggestions.Add(new Suggestion("Alors", "Contexte", "Compléter la condition SI"));
            }

            if (code.Contains("Pour") && !code.Contains("Faire"))
            {
                suggestions.Add(new Suggestion("Faire", "Contexte", "Compléter la boucle POUR"));
            }

            if (code.Contains("Tant") && !code.Contains("Faire"))
            {
                suggestions.Add(new Suggestion("Faire", "Contexte", "Compléter la boucle TANT QUE"));
            }

            if (suggestions.Count == 0)
            {
                // Retourne les suggestions les plus courantes
                suggestions = _suggestionDAL.GetAllSuggestions()
                    .Where(s => s.Categorie == "Structure" || s.Categorie == "ES")
                    .Take(10)
                    .ToList();
            }

            return suggestions;
        }
    }
}
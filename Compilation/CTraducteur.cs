using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace Compilation
{
    public class CTraducteur : ILangageTraducteur
    {
        public string NomLangage { get { return "C"; } }
        public string ExtensionFichier { get { return ".c"; } }

        private readonly Dictionary<string, string> _typesAlgoVersC = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            {"entier", "int"},
            {"reel", "float"},
            {"chaine", "char"},
            {"booleen", "bool"},
            {"caractere", "char"},
            {"void", "void"},
            {"vide", "void"}
        };

        private readonly Dictionary<string, string> _fonctionsStandard = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            {"longueur", "strlen"},
            {"concatener", "strcat"},
            {"copier", "strcpy"},
            {"convertirenentier", "atoi"},
            {"convertirenreel", "atof"}
        };

        public string Traduire(string codeAlgo)
        {
            try
            {
                string[] lignes = codeAlgo.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
                StringBuilder resultat = new StringBuilder();
                ContexteCompilation contexte = new ContexteCompilation();

                // Analyse préliminaire complète
                AnalyserCodeComplet(lignes, contexte);

                // Génération du code C
                GenererEnTetes(resultat, contexte);
                GenererStructures(resultat, contexte);
                GenererPrototypes(resultat, contexte);
                GenererFonctions(resultat, contexte);
                GenererMain(resultat, contexte, lignes);

                return resultat.ToString();
            }
            catch (Exception ex)
            {
                return "// Erreur de traduction C: " + ex.Message + "\n" + ex.StackTrace;
            }
        }

        private void AnalyserCodeComplet(string[] lignes, ContexteCompilation contexte)
        {
            BlogueCourant blocCourant = null;
            StructureInfo structureCourante = null;
            bool dansAlgorithmePrincipal = true;

            for (int i = 0; i < lignes.Length; i++)
            {
                string ligne = lignes[i].Trim();
                if (string.IsNullOrEmpty(ligne)) continue;

                // Détection du début de l'algorithme principal
                if (ligne.Equals("Algorithme", StringComparison.OrdinalIgnoreCase) ||
                    ligne.Equals("Debut", StringComparison.OrdinalIgnoreCase))
                {
                    dansAlgorithmePrincipal = true;
                    continue;
                }

                // Détection de la fin de l'algorithme principal
                if (ligne.Equals("Fin", StringComparison.OrdinalIgnoreCase))
                {
                    dansAlgorithmePrincipal = false;
                    continue;
                }

                // ── Fin d'une définition de structure ────────────────────────
                if (ligne.Equals("FinStructure", StringComparison.OrdinalIgnoreCase))
                {
                    structureCourante = null;
                    continue;
                }

                // ── Début d'une définition de structure ──────────────────────
                if (ligne.StartsWith("Structure ", StringComparison.OrdinalIgnoreCase))
                {
                    structureCourante = AnalyserStructure(ligne, contexte);
                    continue;
                }

                // ── Champ d'une structure en cours ────────────────────────────
                if (structureCourante != null)
                {
                    // Format attendu : nomChamp : type  ou  nomChamp : tableau[n] de type
                    var matchChamp = System.Text.RegularExpressions.Regex.Match(
                        ligne,
                        @"^(\w+)\s*:\s*(?:tableau\s*\[\s*(\d+)\s*\]\s*de\s*)?(\w+)$",
                        System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                    if (matchChamp.Success)
                    {
                        string nomChamp  = matchChamp.Groups[1].Value;
                        string tailleStr = matchChamp.Groups[2].Value;
                        string typeAlgo  = matchChamp.Groups[3].Value;
                        string typeC     = _typesAlgoVersC.ContainsKey(typeAlgo) ? _typesAlgoVersC[typeAlgo] : typeAlgo;
                        bool estTab = !string.IsNullOrEmpty(tailleStr);
                        int taille = estTab ? int.Parse(tailleStr) : 0;
                        structureCourante.Champs.Add(new ChampStructure
                        {
                            Nom           = nomChamp,
                            Type          = estTab ? "char" == typeC ? "char" : typeC : typeC,
                            EstTableau    = estTab,
                            TailleTableau = taille
                        });
                    }
                    continue;
                }

                // Analyse des fonctions et procédures
                if (ligne.StartsWith("Fonction ", StringComparison.OrdinalIgnoreCase) ||
                    ligne.StartsWith("Procedure ", StringComparison.OrdinalIgnoreCase))
                {
                    blocCourant = AnalyserFonction(ligne, contexte);
                    continue;
                }

                if (ligne.Equals("FinFonction", StringComparison.OrdinalIgnoreCase) ||
                    ligne.Equals("FinProcedure", StringComparison.OrdinalIgnoreCase))
                {
                    blocCourant = null;
                    continue;
                }

                // Si nous sommes dans un bloc fonction/procédure
                if (blocCourant != null)
                {
                    AnalyserLigneDansFonction(ligne, blocCourant, contexte);
                }
                // Sinon, nous sommes dans l'algorithme principal
                else if (dansAlgorithmePrincipal)
                {
                    AnalyserLignePrincipale(ligne, contexte);
                }
            }
        }

        private StructureInfo AnalyserStructure(string ligne, ContexteCompilation contexte)
        {
            string nomStructure = ligne.Substring(9).Trim();
            var structure = new StructureInfo { Nom = nomStructure };
            contexte.Structures[nomStructure] = structure;
            return structure;
        }

        private BlogueCourant AnalyserFonction(string ligne, ContexteCompilation contexte)
        {
            bool estProcedure = ligne.StartsWith("Procedure ", StringComparison.OrdinalIgnoreCase);
            string signature = ligne.Substring(estProcedure ? 9 : 8).Trim();

            var fonction = new FonctionInfo
            {
                EstProcedure = estProcedure,
                TypeRetour = estProcedure ? "void" : "int" // Valeur par défaut
            };

            // Pattern complet pour analyser la signature
            var match = Regex.Match(signature,
                @"(\w+)\s*\((.*?)\)\s*(:\s*(\w+))?",
                RegexOptions.IgnoreCase);

            if (match.Success)
            {
                fonction.Nom = match.Groups[1].Value;

                // Gestion du type de retour
                if (!estProcedure && match.Groups[4].Success)
                {
                    string typeRetourAlgo = match.Groups[4].Value;
                    fonction.TypeRetour = _typesAlgoVersC.ContainsKey(typeRetourAlgo) ?
                        _typesAlgoVersC[typeRetourAlgo] : typeRetourAlgo;
                }

                // Analyse des paramètres
                string paramsStr = match.Groups[2].Value;
                if (!string.IsNullOrWhiteSpace(paramsStr))
                {
                    string[] parametres = paramsStr.Split(',');
                    foreach (string param in parametres)
                    {
                        string paramTrim = param.Trim();
                        if (string.IsNullOrEmpty(paramTrim)) continue;

                        // Support pour passage par référence avec @
                        bool parReference = paramTrim.StartsWith("@");
                        if (parReference) paramTrim = paramTrim.Substring(1).Trim();

                        string[] parties = paramTrim.Split(':');
                        if (parties.Length == 2)
                        {
                            string nomParam = parties[0].Trim();
                            string typeParamAlgo = parties[1].Trim();
                            string typeParamC = _typesAlgoVersC.ContainsKey(typeParamAlgo) ?
                                _typesAlgoVersC[typeParamAlgo] : typeParamAlgo;

                            // Adaptation pour passage par référence
                            if (parReference)
                            {
                                if (typeParamC == "char")
                                    typeParamC += "*"; // Tableau de caractères
                                else
                                    typeParamC += "*"; // Pointeur pour les autres types
                            }

                            fonction.Parametres.Add(new ParametreFonction
                            {
                                Nom = nomParam,
                                Type = typeParamC,
                                ParReference = parReference
                            });

                            // Ajouter aux variables de la fonction
                            fonction.VariablesLocales[nomParam] = new VariableInfo
                            {
                                Type = typeParamC,
                                EstParametre = true
                            };
                        }
                    }
                }
            }

            contexte.Fonctions.Add(fonction);
            return new BlogueCourant { Type = "fonction", Nom = fonction.Nom };
        }

        private void AnalyserLigneDansFonction(string ligne, BlogueCourant bloc, ContexteCompilation contexte)
        {
            // Ignorer les marqueurs de début de bloc (non exécutables)
            if (ligne.Equals("DebutFonction", StringComparison.OrdinalIgnoreCase) ||
                ligne.Equals("DebutProcedure", StringComparison.OrdinalIgnoreCase))
                return;

            // Analyse des déclarations de variables locales
            if (Regex.IsMatch(ligne, @"^\w+\s*:\s*\w+$"))
            {
                AnalyserDeclarationVariable(ligne, contexte.Fonctions[contexte.Fonctions.Count - 1].VariablesLocales, contexte);
            }
            // Analyse des tableaux
            else if (Regex.IsMatch(ligne, @"^\w+\s*:\s*tableau", RegexOptions.IgnoreCase))
            {
                AnalyserDeclarationTableau(ligne, contexte.Fonctions[contexte.Fonctions.Count - 1].VariablesLocales, contexte);
            }
            else
            {
                // Stocker les lignes non déclaratives pour génération ultérieure
                contexte.Fonctions[contexte.Fonctions.Count - 1].Body.Add(ligne);
            }
        }

        private void AnalyserLignePrincipale(string ligne, ContexteCompilation contexte)
        {
            // Analyse des déclarations de variables globales
            if (Regex.IsMatch(ligne, @"^\w+\s*:\s*\w+$"))
            {
                AnalyserDeclarationVariable(ligne, contexte.VariablesGlobales, contexte);
            }
            // Analyse des tableaux globaux
            else if (Regex.IsMatch(ligne, @"^\w+\s*:\s*tableau", RegexOptions.IgnoreCase))
            {
                AnalyserDeclarationTableau(ligne, contexte.VariablesGlobales, contexte);
            }
        }

        private void AnalyserDeclarationVariable(string ligne, Dictionary<string, VariableInfo> variables, ContexteCompilation contexte)
        {
            string[] parties = ligne.Split(':');
            if (parties.Length == 2)
            {
                string nom = parties[0].Trim();
                string typeAlgo = parties[1].Trim();

                if (_typesAlgoVersC.ContainsKey(typeAlgo))
                {
                    variables[nom] = new VariableInfo
                    {
                        Type = _typesAlgoVersC[typeAlgo],
                        TypeBase = _typesAlgoVersC[typeAlgo]
                    };
                }
                else if (contexte.Structures.ContainsKey(typeAlgo))
                {
                    variables[nom] = new VariableInfo
                    {
                        Type = typeAlgo,
                        EstStructure = true
                    };
                }
            }
        }

        private void AnalyserDeclarationTableau(string ligne, Dictionary<string, VariableInfo> variables, ContexteCompilation contexte)
        {
            // Tableau 1D
            var match1D = Regex.Match(ligne,
                @"^(\w+)\s*:\s*tableau\s*\[\s*(\d+)\s*\]\s*de\s*(\w+)$",
                RegexOptions.IgnoreCase);

            if (match1D.Success)
            {
                string nom = match1D.Groups[1].Value;
                int taille = int.Parse(match1D.Groups[2].Value);
                string typeAlgo = match1D.Groups[3].Value;

                if (_typesAlgoVersC.ContainsKey(typeAlgo))
                {
                    string typeC = _typesAlgoVersC[typeAlgo];
                    variables[nom] = new VariableInfo
                    {
                        Type = typeC + "[]",
                        TypeBase = typeC,
                        EstTableau = true,
                        TailleTableau = taille
                    };
                }
                return;
            }

            // Tableau 2D
            var match2D = Regex.Match(ligne,
                @"^(\w+)\s*:\s*tableau\s*\[\s*(\d+)\s*,\s*(\d+)\s*\]\s*de\s*(\w+)$",
                RegexOptions.IgnoreCase);

            if (match2D.Success)
            {
                string nom = match2D.Groups[1].Value;
                int taille1 = int.Parse(match2D.Groups[2].Value);
                int taille2 = int.Parse(match2D.Groups[3].Value);
                string typeAlgo = match2D.Groups[4].Value;

                if (_typesAlgoVersC.ContainsKey(typeAlgo))
                {
                    string typeC = _typesAlgoVersC[typeAlgo];
                    variables[nom] = new VariableInfo
                    {
                        Type = typeC + "[][]",
                        TypeBase = typeC,
                        EstTableau2D = true,
                        TailleTableau = taille1,
                        TailleTableau2 = taille2
                    };
                }
            }
        }

        private void GenererEnTetes(StringBuilder resultat, ContexteCompilation contexte)
        {
            resultat.AppendLine("// Code généré automatiquement par AlgoCraft");
            resultat.AppendLine("// Traduction C améliorée - Version 2.0");
            resultat.AppendLine();
            resultat.AppendLine("#include <stdio.h>");
            resultat.AppendLine("#include <string.h>");
            resultat.AppendLine("#include <stdbool.h>");
            resultat.AppendLine("#include <stdlib.h>");
            resultat.AppendLine("#include <math.h>");

            // Inclure les headers personnalisés si nécessaire
            foreach (var structure in contexte.Structures.Values)
            {
                resultat.AppendLine($"// Structure: {structure.Nom}");
            }

            resultat.AppendLine();
        }

        private void GenererStructures(StringBuilder resultat, ContexteCompilation contexte)
        {
            foreach (StructureInfo structure in contexte.Structures.Values)
            {
                resultat.AppendLine($"// Définition de la structure {structure.Nom}");
                resultat.AppendLine("typedef struct {");

                foreach (ChampStructure champ in structure.Champs)
                {
                    if (champ.EstTableau && champ.TailleTableau > 0)
                    {
                        if (champ.Type == "char")
                            resultat.AppendLine($"    {champ.Type} {champ.Nom}[{champ.TailleTableau}];");
                        else
                            resultat.AppendLine($"    {champ.Type} {champ.Nom}[{champ.TailleTableau}];");
                    }
                    else
                    {
                        resultat.AppendLine($"    {champ.Type} {champ.Nom};");
                    }
                }

                resultat.AppendLine($"}} {structure.Nom};");
                resultat.AppendLine();
            }
        }

        private void GenererPrototypes(StringBuilder resultat, ContexteCompilation contexte)
        {
            if (contexte.Fonctions.Count > 0)
            {
                resultat.AppendLine("// Prototypes des fonctions");
                foreach (FonctionInfo fonction in contexte.Fonctions)
                {
                    string paramStr = GenererListeParametres(fonction.Parametres);
                    resultat.AppendLine($"{fonction.TypeRetour} {fonction.Nom}({paramStr});");
                }
                resultat.AppendLine();
            }
        }

        private void GenererFonctions(StringBuilder resultat, ContexteCompilation contexte)
        {
            foreach (FonctionInfo fonction in contexte.Fonctions)
            {
                resultat.AppendLine($"// Implémentation de {fonction.Nom}");
                string paramStr = GenererListeParametres(fonction.Parametres);
                resultat.AppendLine($"{fonction.TypeRetour} {fonction.Nom}({paramStr})");
                resultat.AppendLine("{");

                // Déclarations des variables locales
                foreach (var variable in fonction.VariablesLocales.Values)
                {
                    if (!variable.EstParametre)
                    {
                        resultat.AppendLine($"    {GenererDeclarationVariable(variable)}");
                    }
                }

                // Indentation pour le corps de la fonction
                int indent = 1;

                // Corps de la fonction (à implémenter avec l'analyse du corps réel)
                // Traduire et générer chaque ligne stockée dans le Body de la fonction
                foreach (var bodyLine in fonction.Body)
                {
                    try
                    {
                        var ligneTr = TraduireLigne(bodyLine, contexte, ref indent, new Stack<string>());
                        if (!string.IsNullOrEmpty(ligneTr))
                        {
                            resultat.AppendLine(new string(' ', indent * 4) + ligneTr);
                        }
                    }
                    catch
                    {
                        // En cas d'erreur, inscrire la ligne en commentaire pour diagnostic
                        resultat.AppendLine(new string(' ', indent * 4) + "// " + bodyLine + " (non traduit)");
                    }
                }

                // N'ajouter le return par défaut que si le corps ne se termine pas déjà par un return
                bool dejaRetour = fonction.Body.Count > 0 &&
                    Regex.IsMatch(fonction.Body[fonction.Body.Count - 1].Trim(),
                                  @"^(Retour|Retourne)\b", RegexOptions.IgnoreCase);
                if (fonction.TypeRetour != "void" && !dejaRetour)
                {
                    resultat.AppendLine($"    return {GetValeurParDefaut(fonction.TypeRetour)};");
                }

                resultat.AppendLine("}");
                resultat.AppendLine();
            }
        }

        private void GenererMain(StringBuilder resultat, ContexteCompilation contexte, string[] lignes)
        {
            resultat.AppendLine("// Fonction principale");
            resultat.AppendLine("int main()");
            resultat.AppendLine("{");

            // Déclarations des variables globales dans le main
            foreach (var variable in contexte.VariablesGlobales)
            {
                resultat.AppendLine($"    {GenererDeclarationVariable(variable.Value)}");
            }

            // Traduction du corps de l'algorithme principal
            int indent = 1;
            bool dansAlgorithmePrincipal = false; // activé seulement entre Debut et Fin
            bool dansFonctionOuProcedure = false; // pour ignorer les corps de fonctions/procédures
            Stack<string> blocs = new Stack<string>();

            foreach (string ligne in lignes)
            {
                string ligneTrim = ligne.Trim();
                if (string.IsNullOrWhiteSpace(ligneTrim)) continue;

                // Début / fin d'un bloc fonction ou procédure
                if (ligneTrim.StartsWith("Fonction ", StringComparison.OrdinalIgnoreCase) ||
                    ligneTrim.StartsWith("Procedure ", StringComparison.OrdinalIgnoreCase))
                {
                    dansFonctionOuProcedure = true;
                    continue;
                }
                if (ligneTrim.Equals("FinFonction", StringComparison.OrdinalIgnoreCase) ||
                    ligneTrim.Equals("FinProcedure", StringComparison.OrdinalIgnoreCase))
                {
                    dansFonctionOuProcedure = false;
                    continue;
                }
                if (dansFonctionOuProcedure) continue; // ignorer tout le corps de la fonction/procédure

                // Ignorer Structure (déjà traitée séparément)
                if (ligneTrim.StartsWith("Structure ", StringComparison.OrdinalIgnoreCase) ||
                    ligneTrim.Equals("FinStructure", StringComparison.OrdinalIgnoreCase))
                    continue;

                // "Algorithme NomQuelconque" → début du fichier, ignorer
                if (ligneTrim.StartsWith("Algorithme", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (ligneTrim.Equals("Debut", StringComparison.OrdinalIgnoreCase))
                {
                    dansAlgorithmePrincipal = true;
                    continue;
                }

                if (ligneTrim.Equals("Fin", StringComparison.OrdinalIgnoreCase))
                {
                    dansAlgorithmePrincipal = false;
                    continue;
                }

                // Ignorer la section Variables (déclarations déjà gérées par GenererDeclarationVariable)
                if (ligneTrim.Equals("Variables", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (dansAlgorithmePrincipal)
                {
                        string ligneTraduite = TraduireLigne(ligneTrim, contexte, ref indent, blocs);
                        if (string.IsNullOrEmpty(ligneTraduite))
                        {
                            // Try array assignment translation
                            var arr = Compilation.TranslationUtils.TranslateArrayAssignment(ligneTrim, "c");
                            if (!string.IsNullOrEmpty(arr)) ligneTraduite = arr;
                            else if (ligneTrim.Contains("<-"))
                            {
                                var parts = ligneTrim.Split(new[] { "<-" }, 2, StringSplitOptions.None);
                                string gauche = parts[0].Trim();
                                string droite = parts[1].Trim();
                                ligneTraduite = $"{gauche} = {droite};";
                            }
                            else
                            {
                                ligneTraduite = "// " + ligneTrim;
                            }
                        }
                    if (!string.IsNullOrEmpty(ligneTraduite))
                    {
                        resultat.AppendLine(new string(' ', indent * 4) + ligneTraduite);
                    }
                }
            }

            resultat.AppendLine(new string(' ', indent * 4) + "return 0;");
            resultat.AppendLine("}");
        }

        // Génère la liste de paramètres C à partir d'une chaîne "x:entier, y:reel"
        private string GenererParamsInline(string paramsStr)
        {
            if (string.IsNullOrWhiteSpace(paramsStr)) return "void";
            var parts = paramsStr.Split(',');
            var items = new List<string>();
            foreach (var p in parts)
            {
                var kv = p.Trim().Split(':');
                if (kv.Length == 2)
                {
                    string nom = kv[0].Trim();
                    string typeAlgo = kv[1].Trim();
                    string typeC = _typesAlgoVersC.ContainsKey(typeAlgo) ? _typesAlgoVersC[typeAlgo] : typeAlgo;
                    items.Add($"{typeC} {nom}");
                }
            }
            return items.Count > 0 ? string.Join(", ", items) : "void";
        }

        private string GenererListeParametres(List<ParametreFonction> parametres)
        {
            if (parametres.Count == 0) return "void";

            List<string> paramsList = new List<string>();
            foreach (var param in parametres)
            {
                paramsList.Add($"{param.Type} {param.Nom}");
            }
            return string.Join(", ", paramsList);
        }

        private string GenererDeclarationVariable(VariableInfo variable)
        {
            if (variable.EstTableau)
            {
                if (variable.TypeBase == "char")
                    return $"{variable.TypeBase} {variable.Nom}[{variable.TailleTableau}];";
                else
                    return $"{variable.TypeBase} {variable.Nom}[{variable.TailleTableau}];";
            }
            else if (variable.EstTableau2D)
            {
                return $"{variable.TypeBase} {variable.Nom}[{variable.TailleTableau}][{variable.TailleTableau2}];";
            }
            else if (variable.EstStructure)
            {
                return $"{variable.Type} {variable.Nom};";
            }
            else
            {
                string valeurDefaut = GetValeurParDefaut(variable.Type);
                if (variable.Type == "char")
                    return $"{variable.Type} {variable.Nom}[100] = \"\";";
                else
                    return $"{variable.Type} {variable.Nom} = {valeurDefaut};";
            }
        }

        private string TraduireLigne(string ligne, ContexteCompilation contexte, ref int indent, Stack<string> blocs)
        {
            if (string.IsNullOrWhiteSpace(ligne)) return null;
            if (ligne.StartsWith("//")) return "// " + ligne.Substring(2).Trim();

            // RETOUR <- expression  (dans le corps d'une fonction)
            if (Regex.IsMatch(ligne, @"^(Retour|Retourne)\b", RegexOptions.IgnoreCase))
            {
                var m = Regex.Match(ligne, @"^(?:Retour|Retourne)\s*(?:<-)?\s*(.+)$", RegexOptions.IgnoreCase);
                if (m.Success)
                {
                    string expr = TraduireExpression(m.Groups[1].Value.Trim(), contexte);
                    return $"return {expr};";
                }
                return "return;";
            }

            // APPEL DE FONCTION
            if (Regex.IsMatch(ligne, @"^\w+\s*\(.*\)$") && !ligne.StartsWith("Ecrire") && !ligne.StartsWith("Lire"))
            {
                return TraduireAppelFonction(ligne, contexte) + ";";
            }

            // ECRIRE amélioré
            if (ligne.StartsWith("Ecrire("))
            {
                return TraduireEcrire(ligne, contexte);
            }

            // LIRE amélioré
            if (ligne.StartsWith("Lire("))
            {
                return TraduireLire(ligne, contexte);
            }

            // STRUCTURE (déjà géré dans l'analyse)
            if (ligne.StartsWith("Structure "))
            {
                return null;
            }

            // DÉCLARATION TABLEAU 1D
            if (Regex.IsMatch(ligne, @"^\w+\s*:\s*tableau\s*\[\s*(\d+)\s*\]\s*de\s*(\w+)$", RegexOptions.IgnoreCase))
            {
                var match = Regex.Match(ligne, @"^(\w+)\s*:\s*tableau\s*\[\s*(\d+)\s*\]\s*de\s*(\w+)$", RegexOptions.IgnoreCase);
                string nom = match.Groups[1].Value;
                int taille = int.Parse(match.Groups[2].Value);
                string typeAlgo = match.Groups[3].Value;

                if (_typesAlgoVersC.ContainsKey(typeAlgo))
                {
                    string typeC = _typesAlgoVersC[typeAlgo];
                    if (typeC == "char")
                        return $"{typeC} {nom}[{taille}];";
                    else
                        return $"{typeC} {nom}[{taille}];";
                }
                return "// Erreur: type non supporté pour le tableau";
            }

            // DÉCLARATION TABLEAU 2D
            if (Regex.IsMatch(ligne, @"^\w+\s*:\s*tableau\s*\[\s*(\d+)\s*,\s*(\d+)\s*\]\s*de\s*(\w+)$", RegexOptions.IgnoreCase))
            {
                var match = Regex.Match(ligne, @"^(\w+)\s*:\s*tableau\s*\[\s*(\d+)\s*,\s*(\d+)\s*\]\s*de\s*(\w+)$", RegexOptions.IgnoreCase);
                string nom = match.Groups[1].Value;
                int taille1 = int.Parse(match.Groups[2].Value);
                int taille2 = int.Parse(match.Groups[3].Value);
                string typeAlgo = match.Groups[4].Value;

                if (_typesAlgoVersC.ContainsKey(typeAlgo))
                {
                    string typeC = _typesAlgoVersC[typeAlgo];
                    return $"{typeC} {nom}[{taille1}][{taille2}];";
                }
                return "// Erreur: type non supporté pour le tableau 2D";
            }

            // AFFECTATION TABLEAU 1D
            if (Regex.IsMatch(ligne, @"^\w+\s*\[\s*(\w+)\s*\]\s*<-\s*(.+)$"))
            {
                var match = Regex.Match(ligne, @"^(\w+)\s*\[\s*(\w+)\s*\]\s*<-\s*(.+)$");
                string nomTableau = match.Groups[1].Value;
                string index = match.Groups[2].Value;
                string valeur = TraduireExpression(match.Groups[3].Value, contexte);
                return $"{nomTableau}[{index}] = {valeur};";
            }

            // AFFECTATION TABLEAU 2D
            if (Regex.IsMatch(ligne, @"^\w+\s*\[\s*(\w+)\s*,\s*(\w+)\s*\]\s*<-\s*(.+)$"))
            {
                var match = Regex.Match(ligne, @"^(\w+)\s*\[\s*(\w+)\s*,\s*(\w+)\s*\]\s*<-\s*(.+)$");
                string nomTableau = match.Groups[1].Value;
                string index1 = match.Groups[2].Value;
                string index2 = match.Groups[3].Value;
                string valeur = TraduireExpression(match.Groups[4].Value, contexte);
                return $"{nomTableau}[{index1}][{index2}] = {valeur};";
            }

            // DÉCLARATION STRUCTURE
            if (Regex.IsMatch(ligne, @"^\w+\s*:\s*\w+$") && contexte.Structures.ContainsKey(ligne.Split(':')[1].Trim()))
            {
                string[] parties = ligne.Split(':');
                string nom = parties[0].Trim();
                string typeStructure = parties[1].Trim();
                return $"{typeStructure} {nom};";
            }

            // AFFECTATION CHAMP STRUCTURE
            if (ligne.Contains(".") && ligne.Contains("<-"))
            {
                var parties = ligne.Split(new[] { "<-" }, 2, StringSplitOptions.None);
                string gauche = parties[0].Trim();
                string droite = TraduireExpression(parties[1].Trim(), contexte);
                return $"{gauche} = {droite};";
            }

            // DÉCLARATION VARIABLE SIMPLE
            if (Regex.IsMatch(ligne, @"^\w+\s*:\s*\w+$"))
            {
                return TranslationUtils.TranslateVariableDeclaration(ligne, "C");
            }

            // SI - TANT QUE - POUR (gestion améliorée)
            if (ligne.StartsWith("Si ") && ligne.EndsWith("Alors"))
            {
                string condition = ligne.Substring(3, ligne.Length - 8).Trim();
                condition = NormaliserCondition(condition, contexte);
                blocs.Push("if");
                indent++;
                return $"if ({condition}) {{";
            }

            if (ligne.Equals("Sinon", StringComparison.OrdinalIgnoreCase))
            {
                if (blocs.Count > 0 && blocs.Peek() == "if")
                {
                    indent--;
                    string result = "} else {";
                    blocs.Pop();
                    blocs.Push("else");
                    indent++;
                    return result;
                }
                return "// Erreur: Sinon sans Si";
            }

            if (ligne.Equals("FinSi", StringComparison.OrdinalIgnoreCase))
            {
                if (blocs.Count > 0 && (blocs.Peek() == "if" || blocs.Peek() == "else"))
                {
                    indent--;
                    blocs.Pop();
                    return "}";
                }
                return "// Erreur: FinSi sans Si";
            }

            // POUR avec gestion améliorée
            if (ligne.StartsWith("Pour "))
            {
                // accept both "<-" and "allant de" forms
                var match = Regex.Match(ligne, @"Pour\s+(\w+)\s*(?:<-\s*|allant\s+de\s+)(\w+)\s+à\s+(\w+)\s+Faire", RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    string variable = match.Groups[1].Value;
                    string debut = match.Groups[2].Value;
                    string fin = match.Groups[3].Value;

                    blocs.Push("for");
                    indent++;
                    return $"for (int {variable} = {debut}; {variable} <= {fin}; {variable}++) {{";
                }

                // POUR avec pas
                // pour avec pas: accept both "<-" and "allant de"
                match = Regex.Match(ligne, @"Pour\s+(\w+)\s*(?:<-\s*|allant\s+de\s+)(\w+)\s+à\s+(\w+)\s+pas\s+(\w+)\s+Faire", RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    string variable = match.Groups[1].Value;
                    string debut = match.Groups[2].Value;
                    string fin = match.Groups[3].Value;
                    string pas = match.Groups[4].Value;

                    blocs.Push("for");
                    indent++;
                    return $"for (int {variable} = {debut}; {variable} <= {fin}; {variable} += {pas}) {{";
                }
            }

            if (ligne.Equals("FinPour", StringComparison.OrdinalIgnoreCase))
            {
                if (blocs.Count > 0 && blocs.Peek() == "for")
                {
                    indent--;
                    blocs.Pop();
                    return "}";
                }
                return "// Erreur: FinPour sans Pour";
            }

            // TANT QUE
            if (ligne.StartsWith("Tant que ", StringComparison.OrdinalIgnoreCase))
            {
                string condition = ligne.Substring(8).Trim();
                condition = NormaliserCondition(condition, contexte);
                blocs.Push("while");
                indent++;
                return $"while ({condition}) {{";
            }

            if (ligne.Equals("FinTantQue", StringComparison.OrdinalIgnoreCase))
            {
                if (blocs.Count > 0 && blocs.Peek() == "while")
                {
                    indent--;
                    blocs.Pop();
                    return "}";
                }
                return "// Erreur: FinTantQue sans TantQue";
            }

            // REPETER (nouveau)
            if (ligne.Equals("Repeter", StringComparison.OrdinalIgnoreCase))
            {
                blocs.Push("do");
                indent++;
                return "do {";
            }

            if (ligne.StartsWith("Jusqu'a ", StringComparison.OrdinalIgnoreCase))
            {
                if (blocs.Count > 0 && blocs.Peek() == "do")
                {
                    string condition = ligne.Substring(7).Trim();
                    condition = NormaliserCondition(condition, contexte);
                    indent--;
                    blocs.Pop();
                    return $"}} while (!({condition}));";
                }
                return "// Erreur: Jusqu'a sans Repeter";
            }

            // AFFECTATION SIMPLE
            if (ligne.Contains("<-"))
            {
                var parties = ligne.Split(new[] { "<-" }, 2, StringSplitOptions.None);
                if (parties.Length == 2)
                {
                    string gauche = parties[0].Trim();
                    string droite = TraduireExpression(parties[1].Trim(), contexte);
                    return $"{gauche} = {droite};";
                }
            }

            // Fallback générique : tenter une traduction minimale avant de commenter
            try
            {
                if (ligne.Contains("<-"))
                {
                    var parts = ligne.Split(new[] { "<-" }, 2, StringSplitOptions.None);
                    string gauche = parts[0].Trim();
                    string droite = TraduireExpression(parts[1].Trim(), contexte);
                    return $"{gauche} = {droite};";
                }

                // Si c'est une instruction sans traduction spécifique, ajouter un point-virgule
                if (!ligne.EndsWith(";") && !ligne.EndsWith("}") && !ligne.StartsWith("//"))
                {
                    return ligne + ";";
                }

                return ligne;
            }
            catch
            {
                return "// " + ligne + " (non traduit)";
            }

        }

        // Traduire une seule instruction indépendamment du contexte complet (wrapper sans contexte externe)
        public string TraduireInstruction(string ligne)
        {
            return TraduireInstruction(ligne, new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase));
        }

        // Surcharge: accepter un dictionnaire de types externes (nom -> typeC)
        public string TraduireInstruction(string ligne, IDictionary<string, string> externalVarTypes)
        {
            if (string.IsNullOrWhiteSpace(ligne)) return string.Empty;
            var trim = ligne.Trim();
            if (trim.StartsWith("//")) return string.Empty;
            if (string.Equals(trim, "Variables", StringComparison.OrdinalIgnoreCase)) return string.Empty;
            // "Algorithme NomQuelconque" → ignorer (le nom peut suivre le mot-clé)
            if (trim.StartsWith("Algorithme", StringComparison.OrdinalIgnoreCase)) return string.Empty;
            if (string.Equals(trim, "Debut", StringComparison.OrdinalIgnoreCase))
                return "int main() {";
            if (string.Equals(trim, "Fin", StringComparison.OrdinalIgnoreCase))
                return "}";

            // Déclarations de fonctions/procédures
            if (trim.StartsWith("Fonction ", StringComparison.OrdinalIgnoreCase))
            {
                var m = Regex.Match(trim.Substring(8).Trim(),
                    @"(\w+)\s*\((.*?)\)\s*:\s*(\w+)", RegexOptions.IgnoreCase);
                if (m.Success)
                {
                    string nom = m.Groups[1].Value;
                    string typeRet = _typesAlgoVersC.ContainsKey(m.Groups[3].Value) ? _typesAlgoVersC[m.Groups[3].Value] : m.Groups[3].Value;
                    string parms = GenererParamsInline(m.Groups[2].Value);
                    return $"{typeRet} {nom}({parms}) {{";
                }
                return string.Empty;
            }
            if (trim.StartsWith("Procedure ", StringComparison.OrdinalIgnoreCase))
            {
                var m = Regex.Match(trim.Substring(9).Trim(), @"(\w+)\s*\((.*?)\)", RegexOptions.IgnoreCase);
                if (m.Success)
                {
                    string nom = m.Groups[1].Value;
                    string parms = GenererParamsInline(m.Groups[2].Value);
                    return $"void {nom}({parms}) {{";
                }
                return string.Empty;
            }
            if (string.Equals(trim, "DebutFonction", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(trim, "DebutProcedure", StringComparison.OrdinalIgnoreCase))
                return string.Empty;
            if (string.Equals(trim, "FinFonction", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(trim, "FinProcedure", StringComparison.OrdinalIgnoreCase))
                return "}";

            try
            {
                // Normaliser ligne sans ;
                var ligneSansPointVirgule = trim;
                if (ligneSansPointVirgule.EndsWith(";")) ligneSansPointVirgule = ligneSansPointVirgule.Substring(0, ligneSansPointVirgule.Length - 1).TrimEnd();

                // Si c'est une déclaration, ajouter au contexte externe et retourner la déclaration traduite
                var decl = TranslationUtils.ParseDeclaration(ligneSansPointVirgule, "C");
                if (decl.Item1)
                {
                    string nom = decl.Item2;
                    string typeMap = decl.Item3;
                    if (!externalVarTypes.ContainsKey(nom)) externalVarTypes[nom] = typeMap;
                    return TranslationUtils.TranslateVariableDeclaration(ligneSansPointVirgule, "C");
                }

                // Boucles
                var loop = TranslationUtils.TranslateLoop(trim, "C");
                if (!string.IsNullOrEmpty(loop)) return loop;

                // Construire un contexte local basé sur externalVarTypes
                var contexte = new ContexteCompilation();
                foreach (var kv in externalVarTypes)
                {
                    var vi = new VariableInfo { Nom = kv.Key, Type = kv.Value, TypeBase = kv.Value };
                    if (kv.Value.EndsWith("[]")) { vi.EstTableau = true; vi.TypeBase = kv.Value.Replace("[]", ""); }
                    if (kv.Value.EndsWith("[][]")) { vi.EstTableau2D = true; vi.TypeBase = kv.Value.Replace("[][]", ""); }
                    contexte.VariablesGlobales[kv.Key] = vi;
                }

                int indent = 0;
                var blocs = new Stack<string>();
                var res = TraduireLigne(trim, contexte, ref indent, blocs);
                if (!string.IsNullOrEmpty(res)) return res;

                // fallback assignment
                if (ligne.Contains("<-"))
                {
                    var parts = ligne.Split(new[] { "<-" }, 2, StringSplitOptions.None);
                    return parts[0].Trim() + " = " + parts[1].Trim() + ";";
                }

                return string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        private string TraduireAppelFonction(string ligne, ContexteCompilation contexte)
        {
            var match = Regex.Match(ligne, @"^(\w+)\s*\((.*?)\)$");
            if (match.Success)
            {
                string nomFonction = match.Groups[1].Value;
                string argsStr = match.Groups[2].Value;

                // Vérifier si c'est une fonction standard
                if (_fonctionsStandard.ContainsKey(nomFonction))
                {
                    nomFonction = _fonctionsStandard[nomFonction];
                }

                // Traduire les arguments
                string[] args = argsStr.Split(',');
                List<string> argsTraduits = new List<string>();
                foreach (string arg in args)
                {
                    argsTraduits.Add(TraduireExpression(arg.Trim(), contexte));
                }

                return $"{nomFonction}({string.Join(", ", argsTraduits)})";
            }
            return ligne;
        }

        private string TraduireEcrire(string ligne, ContexteCompilation contexte)
        {
            string contenu = ExtraireContenuParentheses(ligne);
            if (string.IsNullOrEmpty(contenu)) return "printf(\"\\n\");";

            // Séparer les arguments au niveau supérieur (virgule hors chaînes/parenthèses)
            var elements = SplitTopLevelComma(contenu);

            // Construire le format printf et la liste des arguments variables
            var format = new StringBuilder();
            var args   = new List<string>();

            foreach (string rawElem in elements)
            {
                string elem = rawElem.Trim();
                if (elem.StartsWith("\"") && elem.EndsWith("\""))
                {
                    // Chaîne littérale : insérer telle quelle dans le format
                    string inner = elem.Substring(1, elem.Length - 2);
                    format.Append(inner);
                }
                else
                {
                    // Expression : insérer un spécificateur de format
                    string spec = DeterminerFormatSpecifier(elem, contexte);
                    format.Append(spec);
                    args.Add(elem);
                }
            }

            format.Append("\\n");

            if (args.Count == 0)
                return $"printf(\"{format}\");";
            else
                return $"printf(\"{format}\", {string.Join(", ", args)});";
        }

        // Découpe une liste d'arguments séparés par des virgules au niveau supérieur
        // (ne coupe pas à l'intérieur des chaînes ni des parenthèses imbriquées).
        private static List<string> SplitTopLevelComma(string s)
        {
            var parts = new List<string>();
            int depth = 0;
            bool inStr = false;
            var cur = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '"') { inStr = !inStr; cur.Append(c); continue; }
                if (inStr) { cur.Append(c); continue; }
                if (c == '(' || c == '[') { depth++; cur.Append(c); continue; }
                if (c == ')' || c == ']') { depth--; cur.Append(c); continue; }
                if (c == ',' && depth == 0) { parts.Add(cur.ToString()); cur.Clear(); continue; }
                cur.Append(c);
            }
            if (cur.Length > 0) parts.Add(cur.ToString());
            return parts;
        }

        private string TraduireLire(string ligne, ContexteCompilation contexte)
        {
            string contenu = ExtraireContenuParentheses(ligne);
            if (string.IsNullOrEmpty(contenu)) return "// Erreur: Lire() sans paramètre";

            // Déterminer le format scanf selon le type
            string format = DeterminerScanfFormat(contenu, contexte);

            if (contenu.Contains("[")) // Tableau
            {
                return $"scanf(\"{format}\", {contenu});";
            }
            else // Variable simple
            {
                return $"scanf(\"{format}\", &{contenu});";
            }
        }

        private string TraduireExpression(string expression, ContexteCompilation contexte)
        {
            // Remplacer les opérateurs algorithmiques par ceux du C
            expression = expression.Replace("<>", "!=");
            // Remplacer = isolé par == sans toucher <=, >=, ==, !=
            expression = Regex.Replace(expression, @"(?<![<>!=])=(?!=)", "==");
            expression = Regex.Replace(expression, @"\bet\b", "&&", RegexOptions.IgnoreCase);
            expression = Regex.Replace(expression, @"\bou\b", "||", RegexOptions.IgnoreCase);
            expression = Regex.Replace(expression, @"\bnon\b\s*", "!", RegexOptions.IgnoreCase);
            expression = Regex.Replace(expression, @"\bmod\b", "%", RegexOptions.IgnoreCase);
            expression = Regex.Replace(expression, @"\bvrai\b", "1", RegexOptions.IgnoreCase);
            expression = Regex.Replace(expression, @"\bfaux\b", "0", RegexOptions.IgnoreCase);

            // Gérer les fonctions mathématiques
            expression = Regex.Replace(expression, @"racine\((.+?)\)", "sqrt($1)", RegexOptions.IgnoreCase);
            expression = Regex.Replace(expression, @"puissance\((.+?),\s*(.+?)\)", "pow($1, $2)", RegexOptions.IgnoreCase);

            return expression;
        }

        private string NormaliserCondition(string condition, ContexteCompilation contexte)
        {
            return TraduireExpression(condition, contexte);
        }

        private string DeterminerFormatSpecifier(string expression, ContexteCompilation contexte)
        {
            // Supprimer les espaces pour l'analyse
            string exprClean = expression.Trim();

            double _;
            // Vérifier si c'est un littéral numérique
            if (double.TryParse(exprClean, out _)) return "%f";

            // Vérifier si c'est une chaîne littérale
            if (exprClean.StartsWith("\"") && exprClean.EndsWith("\"")) return "%s";

            // Chercher dans les variables
            if (contexte.VariablesGlobales.ContainsKey(exprClean))
            {
                var variable = contexte.VariablesGlobales[exprClean];
                return GetFormatSpecifierForType(variable.TypeBase ?? variable.Type);
            }

            // Par défaut
            return "%d";
        }

        private string DeterminerScanfFormat(string expression, ContexteCompilation contexte)
        {
            if (contexte.VariablesGlobales.ContainsKey(expression))
            {
                var variable = contexte.VariablesGlobales[expression];
                return GetScanfFormatForType(variable.TypeBase ?? variable.Type);
            }

            // Par défaut pour les tableaux (supposés être des chaînes)
            if (expression.Contains("[")) return "%s";

            return "%d"; // Par défaut
        }

        private string GetFormatSpecifierForType(string type)
        {
            switch (type)
            {
                case "int": return "%d";
                case "double": return "%f";
                case "float": return "%f";
                case "bool": return "%d";
                case "char": return "%c";
                default: return "%s";
            }
        }

        private string GetScanfFormatForType(string type)
        {
            switch (type)
            {
                case "int": return "%d";
                case "double": return "%lf";
                case "float": return "%f";
                case "bool": return "%d";
                case "char": return "%c";
                default: return "%s";
            }
        }

        private string GetValeurParDefaut(string type)
        {
            switch (type)
            {
                case "int": return "0";
                case "double": return "0.0";
                case "float": return "0.0f";
                case "bool": return "false";
                case "char": return "'\\0'";
                case "void": return "";
                default: return "NULL";
            }
        }

        private string ExtraireContenuParentheses(string ligne)
        {
            int debut = ligne.IndexOf('(');
            int fin = ligne.LastIndexOf(')');
            if (debut >= 0 && fin > debut)
                return ligne.Substring(debut + 1, fin - debut - 1).Trim();
            return "";
        }

        // Classes internes améliorées
        private class ContexteCompilation
        {
            public Dictionary<string, VariableInfo> VariablesGlobales = new Dictionary<string, VariableInfo>();
            public Dictionary<string, StructureInfo> Structures = new Dictionary<string, StructureInfo>();
            public List<FonctionInfo> Fonctions = new List<FonctionInfo>();
        }

        private class BlogueCourant
        {
            public string Type; // "fonction", "procedure", "si", "pour", etc.
            public string Nom;
        }

        private class VariableInfo
        {
            public string Nom;
            public string Type;
            public string TypeBase;
            public bool EstTableau;
            public bool EstTableau2D;
            public bool EstStructure;
            public bool EstParametre;
            public int TailleTableau;
            public int TailleTableau2;
        }

        private class StructureInfo
        {
            public string Nom;
            public List<ChampStructure> Champs = new List<ChampStructure>();
        }

        private class ChampStructure
        {
            public string Nom;
            public string Type;
            public bool EstTableau;
            public int TailleTableau;
        }

        private class FonctionInfo
        {
            public string Nom;
            public string TypeRetour;
            public bool EstProcedure;
            public List<ParametreFonction> Parametres = new List<ParametreFonction>();
            public Dictionary<string, VariableInfo> VariablesLocales = new Dictionary<string, VariableInfo>();
            // Contenu réel de la fonction/procédure (lignes pseudo-code)
            public List<string> Body = new List<string>();
        }

        private class ParametreFonction
        {
            public string Nom;
            public string Type;
            public bool ParReference;
        }
    }
}
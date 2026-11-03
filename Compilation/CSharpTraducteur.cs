// Fichier : CSharpTraducteur_v4.cs
// Version complète restaurée avec toutes les fonctionnalités
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Compilation
{
    public class CSharpTraducteur : ILangageTraducteur
    {
        public string NomLangage { get { return "C#"; } }
        public string ExtensionFichier { get { return ".cs"; } }

        private readonly Dictionary<string, string> _typesAlgoVersCSharp = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            {"entier", "int"}, {"int", "int"},
            {"reel", "double"}, {"double", "double"},
            {"chaine", "string"}, {"string", "string"},
            {"booleen", "bool"}, {"bool", "bool"},
            {"caractere", "char"}, {"char", "char"},
            {"void", "void"},
        };

        private readonly bool _genererRegions = true;
        private readonly string _programmeClasse = "Programme";
        private readonly string _enteteCommentaire = "// Code généré automatiquement par AlgoCraft - version complète";

        public string Traduire(string codeAlgo)
        {
            try
            {
                string[] lignes = NormalizeNewlines(codeAlgo).Split(new[] { '\n' }, StringSplitOptions.None);
                Dictionary<string, VariableInfo> variables = new Dictionary<string, VariableInfo>(StringComparer.OrdinalIgnoreCase);
                Dictionary<string, StructureInfo> structures = new Dictionary<string, StructureInfo>(StringComparer.OrdinalIgnoreCase);
                Dictionary<string, FonctionInfo> fonctions = new Dictionary<string, FonctionInfo>(StringComparer.OrdinalIgnoreCase);
                List<string> headerLignes = new List<string>();

                AnalyserStructuresEtFonctions(lignes, structures, fonctions, variables, headerLignes);

                StringBuilder resultat = new StringBuilder();

                resultat.AppendLine(_enteteCommentaire);
                resultat.AppendLine("using System;");
                resultat.AppendLine("using System.Collections.Generic;");
                resultat.AppendLine("using System.Linq;");
                resultat.AppendLine("using System.Text;");
                resultat.AppendLine();

                resultat.AppendLine("namespace AlgoCraftGenerated");
                resultat.AppendLine("{");

                foreach (var s in structures.Values)
                {
                    resultat.Append(GenererClasseStructure(s));
                }

                if (_genererRegions) resultat.AppendLine("    #region Fonctions et Procédures générées");
                foreach (var f in fonctions.Values)
                {
                    resultat.AppendLine(GenererMethodePourFonction(f));
                }
                if (_genererRegions) resultat.AppendLine("    #endregion");
                resultat.AppendLine();

                resultat.AppendLine($"    public static class {_programmeClasse}");
                resultat.AppendLine("    {");
                resultat.AppendLine("        public static void Main(string[] args)");
                resultat.AppendLine("        {");

                string corpsPrincipal = GenererCorpsPrincipal(lignes, variables, structures, fonctions);
                if (!string.IsNullOrEmpty(corpsPrincipal))
                {
                    string[] lignesCorps = corpsPrincipal.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (string ligneCorps in lignesCorps)
                    {
                        if (!string.IsNullOrWhiteSpace(ligneCorps))
                        {
                            resultat.AppendLine("            " + ligneCorps);
                        }
                    }
                }

                resultat.AppendLine("            Console.WriteLine(\"--- Fin du programme généré. Appuyez sur Entrée pour fermer.\");");
                resultat.AppendLine("            Console.ReadLine();");
                resultat.AppendLine("        }");
                resultat.AppendLine("    }");
                resultat.AppendLine("}");

                return resultat.ToString();
            }
            catch (Exception ex)
            {
                return "// Erreur de traduction C#: " + ex.Message + "\n" + ex.StackTrace;
            }
        }

        #region Utilities & Helpers

        private string NormalizeNewlines(string s)
        {
            if (s == null) return string.Empty;
            return s.Replace("\r\n", "\n").Replace("\r", "\n");
        }

        private string Indent(int niveau, string ligne)
        {
            return new string(' ', niveau * 4) + ligne;
        }

        private string ExtraireContenuParentheses(string ligne)
        {
            int debut = ligne.IndexOf('(');
            int fin = ligne.LastIndexOf(')');
            if (debut >= 0 && fin > debut) return ligne.Substring(debut + 1, fin - debut - 1).Trim();
            return string.Empty;
        }

        #endregion

        #region Analyse préalable

        private void AnalyserStructuresEtFonctions(string[] lignes,
                                                  Dictionary<string, StructureInfo> structures,
                                                  Dictionary<string, FonctionInfo> fonctions,
                                                  Dictionary<string, VariableInfo> variables,
                                                  List<string> headerLignes)
        {
            StructureInfo structCourante = null;
            FonctionInfo fonctionCourante = null;
            bool dansStructure = false;
            int numeroLigne = 0;

            foreach (var raw in lignes)
            {
                numeroLigne++;
                string ligne = raw.Trim();

                if (string.IsNullOrWhiteSpace(ligne) || ligne.StartsWith("//")) continue;

                if (Regex.IsMatch(ligne, @"^Structure\s+\w+", RegexOptions.IgnoreCase))
                {
                    dansStructure = true;
                    string nom = ligne.Substring(9).Trim();
                    structCourante = new StructureInfo { Nom = nom };
                    structures[nom] = structCourante;
                    continue;
                }
                if (Regex.IsMatch(ligne, @"^FinStructure$", RegexOptions.IgnoreCase))
                {
                    dansStructure = false;
                    structCourante = null;
                    continue;
                }
                if (dansStructure && structCourante != null)
                {
                    if (ligne.Contains(":"))
                    {
                        var parts = ligne.Split(new[] { ':' }, 2);
                        string champNom = parts[0].Trim();
                        string champTypeAlgo = parts[1].Trim();
                        string champTypeCSharp = _typesAlgoVersCSharp.ContainsKey(champTypeAlgo) ? _typesAlgoVersCSharp[champTypeAlgo] : champTypeAlgo;
                        structCourante.Champs.Add(new ChampStructure { Nom = champNom, Type = champTypeCSharp });
                    }
                    continue;
                }

                if (Regex.IsMatch(ligne, @"^(Fonction|Procedure)\s+", RegexOptions.IgnoreCase))
                {
                    fonctionCourante = ParseSignatureFonction(ligne);
                    if (fonctionCourante != null)
                    {
                        fonctionCourante.LigneDebut = numeroLigne;
                        fonctions[fonctionCourante.Nom] = fonctionCourante;
                    }
                    continue;
                }
                if (Regex.IsMatch(ligne, @"^FinFonction$|^FinProcedure$", RegexOptions.IgnoreCase))
                {
                    if (fonctionCourante != null) fonctionCourante.LigneFin = numeroLigne;
                    fonctionCourante = null;
                    continue;
                }

                if (Regex.IsMatch(ligne, @"^\w+\s*:\s*(?:\w+|\w+\s*\[\s*\d+\s*\])$", RegexOptions.IgnoreCase))
                {
                    var p = ligne.Split(':');
                    string nom = p[0].Trim();
                    string typeAlgo = p[1].Trim();
                    if (_typesAlgoVersCSharp.ContainsKey(typeAlgo))
                    {
                        string t = _typesAlgoVersCSharp[typeAlgo];
                        variables[nom] = new VariableInfo { Type = t, TypeBase = t };
                    }
                    else if (structures.ContainsKey(typeAlgo))
                    {
                        variables[nom] = new VariableInfo { Type = typeAlgo, EstStructure = true };
                    }
                    else
                    {
                        variables[nom] = new VariableInfo { Type = "var", TypeBase = null };
                    }
                    continue;
                }

                if (ligne.StartsWith("Algorithme") || ligne.StartsWith("But") || ligne.StartsWith("Auteur"))
                {
                    headerLignes.Add(ligne);
                    continue;
                }
            }
        }

        private FonctionInfo ParseSignatureFonction(string ligneSignature)
        {
            string sig = Regex.Replace(ligneSignature.Trim(), @"\s+", " ");
            var match = Regex.Match(sig, @"^(Fonction|Procedure)\s+(\w+)\s*\((.*?)\)\s*(?:\:\s*(\w+))?$", RegexOptions.IgnoreCase);
            if (!match.Success)
            {
                var match2 = Regex.Match(sig, @"^(Fonction|Procedure)\s+(\w+)\s*(?:\:\s*(\w+))?$", RegexOptions.IgnoreCase);
                if (match2.Success)
                {
                    var f2 = new FonctionInfo
                    {
                        Nom = match2.Groups[2].Value,
                        TypeRetour = match2.Groups[3].Success ? (_typesAlgoVersCSharp.ContainsKey(match2.Groups[3].Value) ? _typesAlgoVersCSharp[match2.Groups[3].Value] : match2.Groups[3].Value) : "void"
                    };
                    return f2;
                }
                return null;
            }

            string genre = match.Groups[1].Value;
            string nom = match.Groups[2].Value;
            string paramsRaw = match.Groups[3].Value;
            string typeRetourAlgo = match.Groups[4].Success ? match.Groups[4].Value : (genre.Equals("Fonction", StringComparison.OrdinalIgnoreCase) ? "int" : "void");
            string typeRetour = _typesAlgoVersCSharp.ContainsKey(typeRetourAlgo) ? _typesAlgoVersCSharp[typeRetourAlgo] : typeRetourAlgo;

            var fonction = new FonctionInfo
            {
                Nom = nom,
                TypeRetour = typeRetour
            };

            if (!string.IsNullOrWhiteSpace(paramsRaw))
            {
                var parts = SplitTopLevel(paramsRaw, ',');
                foreach (var p in parts)
                {
                    var trimmed = p.Trim();
                    var outMatch = Regex.Match(trimmed, @"^(inout|out|in)\s+(\w+)\s*:\s*(\w+)$", RegexOptions.IgnoreCase);
                    if (outMatch.Success)
                    {
                        string mode = outMatch.Groups[1].Value.ToLower();
                        string nomParam = outMatch.Groups[2].Value;
                        string typeParamAlgo = outMatch.Groups[3].Value;
                        string typeParam = _typesAlgoVersCSharp.ContainsKey(typeParamAlgo) ? _typesAlgoVersCSharp[typeParamAlgo] : typeParamAlgo;
                        fonction.Parametres.Add(new ParametreFonction { Nom = nomParam, Type = typeParam, Mode = mode });
                    }
                    else
                    {
                        var simpleMatch = Regex.Match(trimmed, @"^(\w+)\s*:\s*(\w+)$", RegexOptions.IgnoreCase);
                        if (simpleMatch.Success)
                        {
                            string nomParam = simpleMatch.Groups[1].Value;
                            string typeParamAlgo = simpleMatch.Groups[2].Value;
                            string typeParam = _typesAlgoVersCSharp.ContainsKey(typeParamAlgo) ? _typesAlgoVersCSharp[typeParamAlgo] : typeParamAlgo;
                            fonction.Parametres.Add(new ParametreFonction { Nom = nomParam, Type = typeParam, Mode = "in" });
                        }
                        else
                        {
                            fonction.Parametres.Add(new ParametreFonction { Nom = trimmed, Type = "var", Mode = "in" });
                        }
                    }
                }
            }

            return fonction;
        }

        private List<string> SplitTopLevel(string s, char separator)
        {
            var res = new List<string>();
            if (string.IsNullOrEmpty(s)) return res;
            int depth = 0;
            StringBuilder cur = new StringBuilder();
            foreach (char c in s)
            {
                if (c == '(') depth++;
                else if (c == ')') depth = Math.Max(0, depth - 1);
                if (c == separator && depth == 0)
                {
                    res.Add(cur.ToString());
                    cur.Clear();
                }
                else cur.Append(c);
            }
            if (cur.Length > 0) res.Add(cur.ToString());
            return res;
        }

        #endregion

        #region Génération des classes Structure

        private string GenererClasseStructure(StructureInfo s)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"    // Structure convertie en classe : {s.Nom}");
            sb.AppendLine($"    public class {s.Nom}");
            sb.AppendLine("    {");

            foreach (var champ in s.Champs)
            {
                string type = champ.Type;
                if (string.IsNullOrWhiteSpace(type)) type = "object";
                sb.AppendLine($"        public {type} {champ.Nom} {{ get; set; }}");
            }

            sb.AppendLine();
            sb.AppendLine($"        public {s.Nom}()");
            sb.AppendLine("        {");
            foreach (var champ in s.Champs)
            {
                sb.AppendLine($"            this.{champ.Nom} = {GetValeurParDefaut(champ.Type)};");
            }
            sb.AppendLine("        }");
            sb.AppendLine();

            if (s.Champs.Count > 0)
            {
                string paramList = string.Join(", ", s.Champs.Select(c => $"{c.Type} {LowerFirst(c.Nom)}"));
                sb.AppendLine($"        public {s.Nom}({paramList})");
                sb.AppendLine("        {");
                foreach (var champ in s.Champs)
                {
                    sb.AppendLine($"            this.{champ.Nom} = {LowerFirst(champ.Nom)};");
                }
                sb.AppendLine("        }");
                sb.AppendLine();
            }

            sb.AppendLine("        public override string ToString()");
            sb.AppendLine("        {");
            if (s.Champs.Count == 0)
            {
                sb.AppendLine("            return base.ToString();");
            }
            else
            {
                var join = string.Join(" + \", \" + ", s.Champs.Select(c => $"\"{c.Nom}: \" + Convert.ToString(this.{c.Nom})"));
                sb.AppendLine($"            return {join};");
            }
            sb.AppendLine("        }");

            sb.AppendLine("    }");
            sb.AppendLine();
            return sb.ToString();
        }

        private string LowerFirst(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            return char.ToLowerInvariant(s[0]) + s.Substring(1);
        }

        #endregion

        #region Génération des fonctions/procédures

        private string GenererMethodePourFonction(FonctionInfo f)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"    // Méthode générée pour : {f.Nom}");
            string retour = string.IsNullOrWhiteSpace(f.TypeRetour) ? "void" : f.TypeRetour;
            string paramList = string.Join(", ", f.Parametres.Select(p =>
            {
                string mode = p.Mode?.ToLower();
                if (mode == "out" || mode == "inout")
                {
                    string outKeyword = mode == "out" ? "out " : "ref ";
                    return outKeyword + p.Type + " " + p.Nom;
                }
                else
                {
                    return p.Type + " " + p.Nom;
                }
            }));

            sb.AppendLine($"    public static {retour} {f.Nom}({paramList})");
            sb.AppendLine("    {");
            sb.AppendLine("        // Implémentation automatique générée - à compléter");

            foreach (var p in f.Parametres)
            {
                if (p.Mode != null && (p.Mode.Equals("out", StringComparison.OrdinalIgnoreCase) || p.Mode.Equals("inout", StringComparison.OrdinalIgnoreCase)))
                {
                    sb.AppendLine($"        {p.Nom} = {GetValeurParDefaut(p.Type)};");
                }
            }
            if (!retour.Equals("void", StringComparison.OrdinalIgnoreCase))
            {
                sb.AppendLine($"        return {GetValeurParDefaut(retour)};");
            }
            sb.AppendLine("    }");
            sb.AppendLine();
            return sb.ToString();
        }

        #endregion

        #region Traduction du corps principal

        private string GenererCorpsPrincipal(string[] lignes,
                                             Dictionary<string, VariableInfo> variables,
                                             Dictionary<string, StructureInfo> structures,
                                             Dictionary<string, FonctionInfo> fonctions)
        {
            StringBuilder sb = new StringBuilder();
            int indent = 0;
            Stack<string> blocs = new Stack<string>();
            bool dansFonction = false;
            bool dansStructure = false;

            for (int i = 0; i < lignes.Length; i++)
            {
                string ligne = lignes[i];
                string trimmed = ligne.Trim();

                if (Regex.IsMatch(trimmed, @"^Structure\s+\w+", RegexOptions.IgnoreCase)) { dansStructure = true; continue; }
                if (Regex.IsMatch(trimmed, @"^FinStructure$", RegexOptions.IgnoreCase)) { dansStructure = false; continue; }
                if (Regex.IsMatch(trimmed, @"^(Fonction|Procedure)\s+", RegexOptions.IgnoreCase)) { dansFonction = true; continue; }
                if (Regex.IsMatch(trimmed, @"^FinFonction$|^FinProcedure$", RegexOptions.IgnoreCase)) { dansFonction = false; continue; }
                if (dansStructure || dansFonction) continue;

                if (string.IsNullOrWhiteSpace(trimmed))
                {
                    sb.AppendLine();
                    continue;
                }

                if (trimmed.StartsWith("//"))
                {
                    sb.AppendLine(Indent(indent, trimmed));
                    continue;
                }

                string trad = TraduireLigneAvancee(trimmed, variables, structures, fonctions, ref indent, blocs);

                if (!string.IsNullOrEmpty(trad))
                {
                    string[] lignesTrad = trad.Split('\n');
                    foreach (string lt in lignesTrad)
                    {
                        if (!string.IsNullOrWhiteSpace(lt))
                        {
                            sb.AppendLine(Indent(indent, lt.Trim()));
                        }
                    }
                }
            }

            while (blocs.Count > 0)
            {
                string b = blocs.Pop();
                if (b == "if" || b == "else" || b == "for" || b == "while" || b == "do")
                {
                    indent--;
                    sb.AppendLine(Indent(indent, "}"));
                }
            }

            return sb.ToString();
        }

        #endregion

        #region Traduction avancée d'une ligne

        private string TraduireLigneAvancee(string ligne,
                                            Dictionary<string, VariableInfo> variables,
                                            Dictionary<string, StructureInfo> structures,
                                            Dictionary<string, FonctionInfo> fonctions,
                                            ref int indent,
                                            Stack<string> blocs)
        {
            if (string.IsNullOrWhiteSpace(ligne)) return "";

            if (ligne.StartsWith("Algorithme", StringComparison.OrdinalIgnoreCase) ||
                ligne.Equals("Debut", StringComparison.OrdinalIgnoreCase) ||
                ligne.Equals("Fin", StringComparison.OrdinalIgnoreCase) ||
                ligne.Equals("Variables", StringComparison.OrdinalIgnoreCase) ||
                ligne.StartsWith("But", StringComparison.OrdinalIgnoreCase) ||
                ligne.StartsWith("Auteur", StringComparison.OrdinalIgnoreCase))
                return "";

            if (ligne.StartsWith("//")) return ligne;

            // Déclarations de tableau
            var matchTab1 = Regex.Match(ligne, @"^(\w+)\s*:\s*tableau\s*\[\s*(\w+)\s*\]\s*de\s*(\w+)$", RegexOptions.IgnoreCase);
            if (matchTab1.Success)
            {
                string nom = matchTab1.Groups[1].Value;
                string taille = matchTab1.Groups[2].Value;
                string typeAlgo = matchTab1.Groups[3].Value;
                if (_typesAlgoVersCSharp.ContainsKey(typeAlgo))
                {
                    string t = _typesAlgoVersCSharp[typeAlgo];
                    variables[nom] = new VariableInfo { Type = t + "[]", EstTableau = true, TypeBase = t };
                    return $"{t}[] {nom} = new {t}[{taille}];";
                }
            }

            var matchTab2 = Regex.Match(ligne, @"^(\w+)\s*:\s*tableau\s*\[\s*(\w+)\s*,\s*(\w+)\s*\]\s*de\s*(\w+)$", RegexOptions.IgnoreCase);
            if (matchTab2.Success)
            {
                string nom = matchTab2.Groups[1].Value;
                string t1 = matchTab2.Groups[2].Value;
                string t2 = matchTab2.Groups[3].Value;
                string typeAlgo = matchTab2.Groups[4].Value;
                if (_typesAlgoVersCSharp.ContainsKey(typeAlgo))
                {
                    string t = _typesAlgoVersCSharp[typeAlgo];
                    variables[nom] = new VariableInfo { Type = t + "[,]", EstTableau2D = true, TypeBase = t };
                    return $"{t}[,] {nom} = new {t}[{t1}, {t2}];";
                }
            }

            // Déclaration simple
            var matchDeclSimple = Regex.Match(ligne, @"^(\w+)\s*:\s*(\w+)$");
            if (matchDeclSimple.Success)
            {
                string nom = matchDeclSimple.Groups[1].Value;
                string typeAlgo = matchDeclSimple.Groups[2].Value;
                if (_typesAlgoVersCSharp.ContainsKey(typeAlgo))
                {
                    string t = _typesAlgoVersCSharp[typeAlgo];
                    variables[nom] = new VariableInfo { Type = t, TypeBase = t };
                    return $"{t} {nom} = {GetValeurParDefaut(t)};";
                }
                else if (structures.ContainsKey(typeAlgo))
                {
                    variables[nom] = new VariableInfo { Type = typeAlgo, EstStructure = true };
                    return $"{typeAlgo} {nom} = new {typeAlgo}();";
                }
                else
                {
                    variables[nom] = new VariableInfo { Type = "var", TypeBase = null };
                    return $"var {nom} = default(object);";
                }
            }

            // Affectation tableau
            var matchAffectTab1 = Regex.Match(ligne, @"^(\w+)\s*\[\s*(.+?)\s*\]\s*<-\s*(.+)$");
            if (matchAffectTab1.Success)
            {
                string nom = matchAffectTab1.Groups[1].Value;
                string index = matchAffectTab1.Groups[2].Value;
                string valeur = matchAffectTab1.Groups[3].Value;
                return $"{nom}[{index}] = {ConvertExpression(valeur)};";
            }
            var matchAffectTab2 = Regex.Match(ligne, @"^(\w+)\s*\[\s*(.+?)\s*,\s*(.+?)\s*\]\s*<-\s*(.+)$");
            if (matchAffectTab2.Success)
            {
                string nom = matchAffectTab2.Groups[1].Value;
                string i1 = matchAffectTab2.Groups[2].Value;
                string i2 = matchAffectTab2.Groups[3].Value;
                string valeur = matchAffectTab2.Groups[4].Value;
                return $"{nom}[{i1}, {i2}] = {ConvertExpression(valeur)};";
            }

            // Affectation sur champ de structure
            var matchChamp = Regex.Match(ligne, @"^(\w+\.\w+)\s*<-\s*(.+)$");
            if (matchChamp.Success)
            {
                string gauche = matchChamp.Groups[1].Value.Replace("<-", "").Trim();
                string valeur = matchChamp.Groups[2].Value;
                return $"{gauche} = {ConvertExpression(valeur)};";
            }

            // Lire
            if (ligne.StartsWith("Lire(", StringComparison.OrdinalIgnoreCase))
            {
                string contenu = ExtraireContenuParentheses(ligne);
                return TraduireLire(contenu, variables, structures);
            }

            // Ecrire
            if (ligne.StartsWith("Ecrire(", StringComparison.OrdinalIgnoreCase))
            {
                string contenu = ExtraireContenuParentheses(ligne);
                return TraduireEcrire(contenu, variables);
            }

            // Si ... Alors
            if (Regex.IsMatch(ligne, @"^Si\s+.*\s+Alors$", RegexOptions.IgnoreCase))
            {
                string cond = Regex.Replace(ligne, @"^Si\s+", "", RegexOptions.IgnoreCase);
                cond = Regex.Replace(cond, @"\s+Alors$", "", RegexOptions.IgnoreCase);
                cond = NormaliserCondition(cond);
                blocs.Push("if");
                indent++;
                return $"if ({cond})\n" + "{";
            }
            if (ligne.Equals("Sinon", StringComparison.OrdinalIgnoreCase))
            {
                if (blocs.Count > 0 && blocs.Peek() == "if")
                {
                    indent--;
                    blocs.Pop();
                    blocs.Push("else");
                    indent++;
                    return "}\n" + "else\n" + "{";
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

            // Pour
            var matchPour = Regex.Match(ligne, @"^Pour\s+(\w+)\s*<-\s*(.+?)\s+à\s+(.+?)(?:\s+Pas\s+(.+?))?\s+Faire$", RegexOptions.IgnoreCase);
            if (matchPour.Success)
            {
                string var = matchPour.Groups[1].Value;
                string debut = matchPour.Groups[2].Value;
                string fin = matchPour.Groups[3].Value;
                string pas = matchPour.Groups[4].Success ? matchPour.Groups[4].Value : "1";

                if (!variables.ContainsKey(var))
                {
                    variables[var] = new VariableInfo { Type = "int", TypeBase = "int" };
                }

                blocs.Push("for");
                indent++;
                return $"for (int {var} = {ConvertExpression(debut)}; {var} <= {ConvertExpression(fin)}; {var} += {ConvertExpression(pas)})\n" + "{";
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

            // Tant que
            if (Regex.IsMatch(ligne, @"^Tant\s+que\s+.+$", RegexOptions.IgnoreCase))
            {
                string cond = Regex.Replace(ligne, @"^Tant\s+que\s+", "", RegexOptions.IgnoreCase);
                cond = NormaliserCondition(cond);
                blocs.Push("while");
                indent++;
                return $"while ({cond})\n" + "{";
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

            // Repeter
            if (ligne.Equals("Repeter", StringComparison.OrdinalIgnoreCase))
            {
                blocs.Push("do");
                indent++;
                return "do\n" + "{";
            }
            if (Regex.IsMatch(ligne, @"^Jusqu'?a\s+.+$", RegexOptions.IgnoreCase))
            {
                if (blocs.Count > 0 && blocs.Peek() == "do")
                {
                    string cond = Regex.Replace(ligne, @"^Jusqu'?a\s+", "", RegexOptions.IgnoreCase);
                    cond = NormaliserCondition(cond);
                    indent--;
                    blocs.Pop();
                    return "} while (!(" + cond + "));";
                }
                return "// Erreur: Jusqu'a sans Repeter";
            }

            // Retour <- expr  ou  Retourne expr
            if (Regex.IsMatch(ligne, @"^Retour(?:ne)?\b", RegexOptions.IgnoreCase))
            {
                var mRet = Regex.Match(ligne, @"^Retour(?:ne)?\s*<-\s*(.+)$", RegexOptions.IgnoreCase);
                if (mRet.Success) return $"return {ConvertExpression(mRet.Groups[1].Value.Trim())};";
                var mRet2 = Regex.Match(ligne, @"^Retour(?:ne)?\s+(.+)$", RegexOptions.IgnoreCase);
                if (mRet2.Success) return $"return {ConvertExpression(mRet2.Groups[1].Value.Trim())};";
                return "return;";
            }

            // Affectation simple
            if (ligne.Contains("<-"))
            {
                var parts = ligne.Split(new[] { "<-" }, 2, StringSplitOptions.None);
                string g = parts[0].Trim();
                string d = parts[1].Trim();

                if (!variables.ContainsKey(g) && !g.Contains(".") && !g.Contains("["))
                {
                    string t = DevinerType(d);
                    variables[g] = new VariableInfo { Type = t, TypeBase = t };
                    return $"{t} {g} = {ConvertExpression(d)};";
                }
                else
                {
                    return $"{g} = {ConvertExpression(d)};";
                }
            }

            // Appel de fonction
            var matchCall = Regex.Match(ligne, @"^(\w+)\s*\((.*?)\)\s*;?$");
            if (matchCall.Success)
            {
                string nom = matchCall.Groups[1].Value;
                string args = matchCall.Groups[2].Value;
                return $"{nom}({ConvertArguments(args)});";
            }

            // Appel de fonction avec affectation
            var matchCallAssign = Regex.Match(ligne, @"^(\w+)\s*<-\s*(\w+)\s*\((.*?)\)\s*$");
            if (matchCallAssign.Success)
            {
                string cible = matchCallAssign.Groups[1].Value;
                string nomf = matchCallAssign.Groups[2].Value;
                string args = matchCallAssign.Groups[3].Value;
                if (!variables.ContainsKey(cible))
                {
                    variables[cible] = new VariableInfo { Type = "var", TypeBase = null };
                    return $"var {cible} = {nomf}({ConvertArguments(args)});";
                }
                return $"{cible} = {nomf}({ConvertArguments(args)});";
            }

            return $"// non traduit: {ligne}";
        }

        #endregion

        #region Traduire Ecrire / Lire / Expression conversion

        private string TraduireEcrire(string contenu, Dictionary<string, VariableInfo> variables)
        {
            if (string.IsNullOrWhiteSpace(contenu)) return "Console.WriteLine();";
            var parts = SplitTopLevel(contenu, ',').Select(s => s.Trim()).ToArray();
            if (parts.Length == 1)
            {
                return $"Console.WriteLine({ConvertExpression(parts[0])});";
            }
            else
            {
                var sb = new StringBuilder();
                sb.Append("Console.WriteLine(");
                for (int i = 0; i < parts.Length; i++)
                {
                    if (i > 0) sb.Append(" + \" \" + ");
                    sb.Append($"Convert.ToString({ConvertExpression(parts[i])})");
                }
                sb.Append(");");
                return sb.ToString();
            }
        }

        private string TraduireLire(string contenu, Dictionary<string, VariableInfo> variables, Dictionary<string, StructureInfo> structures)
        {
            if (string.IsNullOrWhiteSpace(contenu)) return "// Erreur: Lire() sans paramètre";

            var matchTab2 = Regex.Match(contenu, @"^(\w+)\s*\[\s*(\w+)\s*,\s*(\w+)\s*\]$");
            if (matchTab2.Success)
            {
                string nom = matchTab2.Groups[1].Value;
                string i = matchTab2.Groups[2].Value;
                string j = matchTab2.Groups[3].Value;
                if (variables.ContainsKey(nom) && variables[nom].EstTableau2D)
                {
                    string baseType = variables[nom].TypeBase ?? "string";
                    return LireParseExpressionForType($"{nom}[{i}, {j}]", baseType);
                }
                else
                {
                    return $"// Erreur: tableau 2D '{nom}' non déclaré";
                }
            }

            var matchTab1 = Regex.Match(contenu, @"^(\w+)\s*\[\s*(\w+)\s*\]$");
            if (matchTab1.Success)
            {
                string nom = matchTab1.Groups[1].Value;
                string i = matchTab1.Groups[2].Value;
                if (variables.ContainsKey(nom) && variables[nom].EstTableau)
                {
                    string baseType = variables[nom].TypeBase ?? "string";
                    return LireParseExpressionForType($"{nom}[{i}]", baseType);
                }
                else
                {
                    return $"// Erreur: tableau '{nom}' non déclaré";
                }
            }

            var matchChamp = Regex.Match(contenu, @"^(\w+)\.(\w+)$");
            if (matchChamp.Success)
            {
                string obj = matchChamp.Groups[1].Value;
                string champ = matchChamp.Groups[2].Value;
                if (variables.ContainsKey(obj) && variables[obj].EstStructure)
                {
                    var structType = variables[obj].Type;
                    if (structType != null && structures.ContainsKey(structType))
                    {
                        var champInfo = structures[structType].Champs.FirstOrDefault(c => c.Nom.Equals(champ, StringComparison.OrdinalIgnoreCase));
                        if (champInfo != null)
                        {
                            return LireParseExpressionForType($"{obj}.{champ}", champInfo.Type);
                        }
                        else
                        {
                            return LireParseExpressionForType($"{obj}.{champ}", "string") + " // champ non trouvé";
                        }
                    }
                }
                return $"// Erreur: structure '{obj}' non déclarée";
            }

            if (variables.ContainsKey(contenu))
            {
                string type = variables[contenu].TypeBase ?? variables[contenu].Type;
                return LireParseExpressionForType(contenu, type);
            }
            else
            {
                variables[contenu] = new VariableInfo { Type = "string", TypeBase = "string" };
                return $"string {contenu} = Console.ReadLine();";
            }
        }

        private string LireParseExpressionForType(string lhsExpression, string type)
        {
            if (string.IsNullOrWhiteSpace(type)) type = "string";
            switch (type.ToLower())
            {
                case "int":
                case "integer":
                    return $"int.TryParse(Console.ReadLine(), out var __tmp_int) ? ({lhsExpression} = __tmp_int) : ({lhsExpression} = 0);";
                case "double":
                case "reel":
                    return $"double.TryParse(Console.ReadLine(), out var __tmp_double) ? ({lhsExpression} = __tmp_double) : ({lhsExpression} = 0.0);";
                case "bool":
                case "booleen":
                    return $"bool.TryParse(Console.ReadLine(), out var __tmp_bool) ? ({lhsExpression} = __tmp_bool) : ({lhsExpression} = false);";
                case "char":
                case "caractere":
                    return $"{lhsExpression} = (Console.ReadLine() ?? \"\")[0];";
                case "string":
                default:
                    return $"{lhsExpression} = Console.ReadLine();";
            }
        }

        private string ConvertExpression(string expr)
        {
            if (string.IsNullOrWhiteSpace(expr)) return expr;
            string e = expr.Trim();
            e = e.Replace("<>", "!=");
            // Remplacer = isolé par == sans toucher <=, >=, ==, !=
            e = Regex.Replace(e, @"(?<![<>!=])=(?!=)", "==");
            e = Regex.Replace(e, @"\bmod\b", "%", RegexOptions.IgnoreCase);
            e = Regex.Replace(e, @"\bet\b", "&&", RegexOptions.IgnoreCase);
            e = Regex.Replace(e, @"\bou\b", "||", RegexOptions.IgnoreCase);
            e = Regex.Replace(e, @"\bnon\b\s*", "!", RegexOptions.IgnoreCase);
            e = Regex.Replace(e, @"\bvrai\b", "true", RegexOptions.IgnoreCase);
            e = Regex.Replace(e, @"\bfaux\b", "false", RegexOptions.IgnoreCase);
            return e;
        }

        private string ConvertArguments(string argsRaw)
        {
            if (string.IsNullOrWhiteSpace(argsRaw)) return "";
            var parts = SplitTopLevel(argsRaw, ',').Select(p => ConvertExpression(p.Trim()));
            return string.Join(", ", parts);
        }

        #endregion

        #region Utilitaires de types et valeurs par défaut

        private string DevinerType(string valeur)
        {
            if (string.IsNullOrWhiteSpace(valeur)) return "string";
            string v = valeur.Trim().Trim('"');
            if (Regex.IsMatch(valeur, @"^"".*""$")) return "string";
            if (Regex.IsMatch(valeur, @"^\d+$")) return "int";
            if (Regex.IsMatch(valeur, @"^\d+\.\d+$")) return "double";
            if (valeur.Equals("vrai", StringComparison.OrdinalIgnoreCase) || valeur.Equals("true", StringComparison.OrdinalIgnoreCase)) return "bool";
            if (valeur.Equals("faux", StringComparison.OrdinalIgnoreCase) || valeur.Equals("false", StringComparison.OrdinalIgnoreCase)) return "bool";
            if (valeur.Length == 1 && valeur.StartsWith("'") && valeur.EndsWith("'")) return "char";
            return "var";
        }

        private string NormaliserCondition(string condition)
        {
            if (condition == null) return "";
            string result = condition;
            result = Regex.Replace(result, @"\s+", " ").Trim();
            result = Regex.Replace(result, @"(?<![<>!=])=(?![=<>])", "==");
            result = result.Replace("<>", "!=");
            result = result.Replace("≤", "<=");
            result = result.Replace("≥", ">=");
            result = Regex.Replace(result, @"\bET\b", "&&", RegexOptions.IgnoreCase);
            result = Regex.Replace(result, @"\bOU\b", "||", RegexOptions.IgnoreCase);
            result = Regex.Replace(result, @"\bNON\b", "!", RegexOptions.IgnoreCase);
            result = Regex.Replace(result, @"\s*([=!<>]+)\s*", " $1 ");
            result = Regex.Replace(result, @"\s*(\&\&|\|\|)\s*", " $1 ");
            return result.Trim();
        }

        private string GetValeurParDefaut(string type)
        {
            if (string.IsNullOrWhiteSpace(type)) return "null";
            var t = type.ToLower();
            switch (t)
            {
                case "int": return "0";
                case "double": return "0.0";
                case "float": return "0.0f";
                case "bool": return "false";
                case "string": return "\"\"";
                case "char": return "'\\0'";
                case "var": return "default";
                default: return "null";
            }
        }

        #endregion

        #region Classes de données internes

        private class VariableInfo
        {
            public string Type;
            public string TypeBase;
            public bool EstTableau;
            public bool EstTableau2D;
            public bool EstStructure;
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
        }

        private class FonctionInfo
        {
            public string Nom;
            public string TypeRetour;
            public List<ParametreFonction> Parametres = new List<ParametreFonction>();
            public int LigneDebut;
            public int LigneFin;
        }

        private class ParametreFonction
        {
            public string Nom;
            public string Type;
            public string Mode;
        }

        #endregion
    }


}
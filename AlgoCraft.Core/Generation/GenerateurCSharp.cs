using System.Collections.Generic;
using System.Linq;
using AlgoCraft.Core.Semantique;
using AlgoCraft.Core.Syntaxe;

namespace AlgoCraft.Core.Generation
{
    /// <summary>Traduction vers C# (classe Program, compatible .NET 6 et plus récent).</summary>
    public sealed class GenerateurCSharp : GenerateurAccolades
    {
        public override string Langage => "C#";
        public override string Extension => ".cs";

        private static readonly HashSet<string> _reserves = new HashSet<string>
        {
            "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked", "class", "const", "continue",
            "decimal", "default", "delegate", "do", "double", "else", "enum", "event", "explicit", "extern", "false", "finally",
            "fixed", "float", "for", "foreach", "goto", "if", "implicit", "in", "int", "interface", "internal", "is", "lock",
            "long", "namespace", "new", "null", "object", "operator", "out", "override", "params", "private", "protected",
            "public", "readonly", "ref", "return", "sbyte", "sealed", "short", "sizeof", "stackalloc", "static", "string",
            "struct", "switch", "this", "throw", "true", "try", "typeof", "uint", "ulong", "unchecked", "unsafe", "ushort",
            "using", "virtual", "void", "volatile", "while", "var", "dynamic", "async", "await", "value",
            "Program", "Main", "Console", "Math", "String", "Random", "CultureInfo", "System", "hasard"
        };
        protected override ISet<string> MotsReserves => _reserves;
        protected override ISet<string> NomsAides => new HashSet<string> { "Texte", "LireEntier", "LireReel", "LireChaine", "LireBooleen", "Depiler", "Defiler", "List", "File" };

        private string Type(TypeAlgo t) => t.Genre switch
        {
            GenreType.Entier => "int",
            GenreType.Reel => "double",
            GenreType.Chaine => "string",
            GenreType.Booleen => "bool",
            GenreType.Structure => Nom(t.Structure),
            GenreType.Tableau => t.EstListe ? $"List<{Type(t.Element)}>" : Type(t.Element) + "[" + new string(',', t.NbDimensions - 1) + "]",
            _ => "void"
        };

        private string Defaut(TypeAlgo t) => t.Genre switch
        {
            GenreType.Entier => "0",
            GenreType.Reel => "0.0",
            GenreType.Chaine => "\"\"",
            GenreType.Booleen => "false",
            GenreType.Structure => $"new {Nom(t.Structure)}()",
            _ => "null"
        };

        protected override void GenererProgramme()
        {
            string contenu = Capturer(() => Indenter(GenererClasse));
            L("// " + EnTete);
            L("using System;");
            if (Aides.Contains("listes")) L("using System.Collections.Generic;");
            if (Aides.Contains("fichiers")) L("using System.IO;");
            if (Aides.Contains("culture")) L("using System.Globalization;");
            L();
            L("class Program");
            L("{");
            Indenter(() => { if (Aides.Contains("hasard")) { L("static readonly Random hasard = new Random();"); L(); } });
            Brut(contenu);
            Indenter(GenererAides);
            Indenter(() => EcrireBibliotheque(Bibliotheque.Langue.CSharp));
            L("}");
        }

        private void GenererClasse()
        {
            foreach (var s in Prog.Structures)
            {
                L($"class {Nom(s)}");
                L("{");
                Indenter(() =>
                {
                    for (int k = 0; k < s.Champs.Count; k++) L($"public {Type(s.Champs[k].Type)} {NomChamp(s, k)} = {Defaut(s.Champs[k].Type)};");
                    L();
                    // Copie complète : les champs structures sont copiés eux aussi (comme dans AlgoCraft)
                    var imbriquees = Enumerable.Range(0, s.Champs.Count).Where(k => s.Champs[k].Type.EstStructure).ToList();
                    if (imbriquees.Count == 0) L($"public {Nom(s)} Copier() => ({Nom(s)})MemberwiseClone();");
                    else
                    {
                        L($"public {Nom(s)} Copier()");
                        L("{");
                        Indenter(() =>
                        {
                            L($"var copie = ({Nom(s)})MemberwiseClone();");
                            foreach (int k in imbriquees) L($"copie.{NomChamp(s, k)} = {NomChamp(s, k)}.Copier();");
                            L("return copie;");
                        });
                        L("}");
                    }
                });
                L("}");
                L();
            }
            foreach (var c in Prog.Constantes) L($"const {Type(c.Symbole.Type)} {Nom(c.Symbole)} = {E(c.Valeur)};");
            if (Prog.Constantes.Count > 0) L();
            foreach (var s in Prog.Globales) L(Declarer(s, true));
            if (Prog.Globales.Count > 0) L();

            foreach (var r in Prog.Routines)
            {
                RoutineCourante = r;
                string retour = r.EstFonction ? Type(r.TypeRetour) : "void";
                string ps = string.Join(", ", r.Parametres.Select(p => $"{(p.ParReference && !r.EstFonction && !p.Type.EstTableau ? "ref " : "")}{Type(p.Type)} {Nom(p.Symbole)}"));
                L($"static {retour} {Nom(r)}({ps})");
                L("{");
                Indenter(() =>
                {
                    var locales = r.Symboles.Where(s => s.Genre == GenreSymbole.Locale).ToList();
                    foreach (var s in locales)
                    {
                        L(Declarer(s, false));
                        if (s.Type.EstTableau && !TailleVariable(s) && ValeurDeclaree(s) == null) foreach (var l in Remplir(s)) L(l);
                    }
                    Corps(r.Corps, locales);
                    if (r.EstFonction && !AnalyseurSemantique.TerminePartout(r.Corps))
                        L($"throw new InvalidOperationException(\"La fonction {r.Nom} s'est terminée sans Retourne\");");
                });
                L("}");
                L();
                RoutineCourante = null;
            }

            L("static void Main()");
            L("{");
            Indenter(() =>
            {
                foreach (var s in Prog.Globales.Where(s => s.Type.EstTableau && !TailleVariable(s) && ValeurDeclaree(s) == null))
                    foreach (var l in CreerTableau(s)) L(l);
                Corps(Prog.Corps, Prog.Globales);
            });
            L("}");
        }

        protected override string Declarer(Symbole s, bool global)
        {
            string prefixe = global ? "static " : "";
            if (ValeurDeclaree(s) is Expression v)
            {
                if (s.Type.EstListe) Aides.Add("listes");
                return $"{prefixe}{Type(s.Type)} {Nom(s)} = {(!(v is TableauExpr t) ? Converti(v, s.Type) : s.Type.EstListe ? NouveauTableau(t, s.Type) : Accolades(t, s.Type))};";
            }
            if (s.Type.EstListe) { Aides.Add("listes"); return $"{prefixe}{Type(s.Type)} {Nom(s)} = new {Type(s.Type)}();"; }
            if (s.Type.EstTableau)
            {
                if (global || TailleVariable(s)) return $"{prefixe}{Type(s.Type)} {Nom(s)};";
                return $"{Type(s.Type)} {Nom(s)} = {Allocation(s.Type)};";
            }
            return $"{prefixe}{Type(s.Type)} {Nom(s)} = {Defaut(s.Type)};";
        }

        protected override string NouveauTableau(TableauExpr t, TypeAlgo type) =>
            t.Elements.Count == 0 ? $"new {Type(type)}()" : $"new {Type(type)} {Accolades(t, type)}";

        private string Allocation(TypeAlgo t) => $"new {Type(t.Element)}[{string.Join(", ", t.Dimensions.Select(E))}]";

        protected override IEnumerable<string> CreerTableau(Symbole s)
        {
            if (s.Type.EstListe) yield break;   // liste : créée dans sa déclaration
            yield return $"{Nom(s)} = {Allocation(s.Type)};";
            foreach (var l in Remplir(s)) yield return l;
        }

        private IEnumerable<string> Remplir(Symbole s)
        {
            var el = s.Type.Element;
            if (el.Genre != GenreType.Chaine && !el.EstStructure) yield break;
            var dims = s.Type.Dimensions;
            string boucles = string.Concat(dims.Select((d, k) => $"for (int k{k} = 0; k{k} < {E(d)}; k{k}++) "));
            yield return $"{boucles}{Nom(s)}[{string.Join(", ", dims.Select((d, k) => $"k{k}"))}] = {Defaut(el)};";
        }

        private void GenererAides()
        {
            // Version 5 : retirer et renvoyer le sommet d'une pile / la tête d'une file
            if (Aides.Contains("Depiler"))
            {
                L();
                L("static T Depiler<T>(List<T> pile) { T x = pile[pile.Count - 1]; pile.RemoveAt(pile.Count - 1); return x; }");
            }
            if (Aides.Contains("Defiler"))
            {
                L();
                L("static T Defiler<T>(List<T> file) { T x = file[0]; file.RemoveAt(0); return x; }");
            }
            if (Aides.Contains("Texte"))
            {
                L();
                L("// Affichage comme AlgoCraft : réels sans zéros inutiles (10 décimales au plus), Vrai / Faux");
                L("static string Texte(double x)");
                L("{");
                Indenter(() =>
                {
                    L("string s = Math.Round(x, 10).ToString(\"F10\", CultureInfo.InvariantCulture).TrimEnd('0').TrimEnd('.');");
                    L("return s == \"-0\" ? \"0\" : s;");
                });
                L("}");
                L();
                L("static string Texte(bool b) => b ? \"Vrai\" : \"Faux\";");
            }
            void Lecture(string nom, string type, string corps)
            {
                if (!Aides.Contains(nom)) return;
                L();
                L($"static {type} {nom}() => {corps};");
            }
            Lecture("LireEntier", "int", "int.Parse(Console.ReadLine().Trim())");
            Lecture("LireReel", "double", "double.Parse(Console.ReadLine().Trim().Replace(',', '.'), CultureInfo.InvariantCulture)");
            Lecture("LireChaine", "string", "Console.ReadLine()");
            Lecture("LireBooleen", "bool", "Console.ReadLine().Trim().ToLower() is \"vrai\" or \"true\" or \"1\" or \"oui\"");
        }

        // ── Spécificités C# ──────────────────────────────────────────────────

        private string Aide(string nom)
        {
            Aides.Add(nom);
            if (nom is "Texte" or "LireReel") Aides.Add("culture");
            return nom;
        }

        protected override string Ecrire(List<Expression> morceaux)
        {
            if (morceaux.Count == 0) return "Console.WriteLine();";
            var parties = morceaux.Select((m, k) =>
                EstChaine(m) ? Par(Expr(m), P_ADD + 1)
                : EstEntier(m) && k > 0 ? Par(Expr(m), P_ADD + 1)
                : Texte(m)).ToList();
            return $"Console.WriteLine({string.Join(" + ", parties)});";
        }

        protected override IEnumerable<string> Lire(Expression c)
        {
            string f = c.Type.Genre switch { GenreType.Entier => "LireEntier", GenreType.Reel => "LireReel", GenreType.Booleen => "LireBooleen", _ => "LireChaine" };
            yield return $"{E(c)} = {Aide(f)}();";
        }

        protected override string Texte(Expression e) =>
            EstChaine(e) ? E(e)
            : EstEntier(e) ? $"{Par(Expr(e), P_ATOME)}.ToString()"
            : $"{Aide("Texte")}({E(e)})";

        protected override string Index(IndexExpr ix) =>
            ix.Objet.Type.Genre == GenreType.Chaine
                ? CaractereDe(ix)
                : $"{Par(Expr(ix.Objet), P_ATOME)}[{string.Join(", ", ix.Indices.Select(E))}]";

        protected override string ArgumentReference(Expression arg) => "ref " + E(arg);
        protected override string CopieStructure(string expr) => $"{expr}.Copier()";

        /// <summary>Copie d'un tableau passé par valeur : Clone suffit pour les nombres et les textes (immuables),
        /// les cases structures sont copiées une à une.</summary>
        protected override string CopieTableau(string expr, TypeAlgo t) =>
            t.EstListe ? (t.Element.EstStructure ? $"{expr}.ConvertAll(_c => _c.Copier())" : $"new {Type(t)}({expr})")
            : t.Element.EstStructure && t.NbDimensions == 1
                ? $"Array.ConvertAll({expr}, _c => _c.Copier())"
                : $"({Type(t)}) {expr}.Clone()";
        protected override string EnEntier(Expression reel) => $"(int) {Par(Expr(reel), P_ATOME)}";
        private bool _dansChecked;
        /// <summary>« checked(a * b + c) » : un seul checked pour tout le calcul.</summary>
        protected override string CalculVerifie(string op, Expression g, Expression d)
        {
            int p = op == "*" ? P_MUL : P_ADD;
            if (_dansChecked) return null;
            _dansChecked = true;
            try { return $"checked({Par(Expr(g), p)} {op} {Par(Expr(d), p + 1)})"; } finally { _dansChecked = false; }
        }
        protected override string Puissance(Expression g, Expression d) => $"Math.Pow({E(g)}, {E(d)})";
        protected override string CaractereDe(IndexExpr ix) => $"{Par(Expr(ix.Objet), P_ATOME)}[{E(ix.Indices[0])}].ToString()";
        protected override string ComparerChaines(Expression g, Expression d, string op) =>
            op is "==" or "!=" ? $"{Par(Expr(g), P_ADD)} {op} {Par(Expr(d), P_ADD)}"
            : $"string.CompareOrdinal({E(g)}, {E(d)}) {op} 0";

        protected override IEnumerable<string> Pause()
        {
            yield return $"Console.WriteLine(\"{MessagePause}\");";
            yield return "Console.ReadLine();";
        }

        /// <summary>Version 5 — listes (List&lt;T&gt;) et fichiers texte (System.IO.File).</summary>
        private string ListeOuFichier(AppelExpr a, List<string> x)
        {
            string L0 = Par(Expr(a.Arguments[0]), P_ATOME);
            if (a.Integree.SurListe) Aides.Add("listes");
            if (a.Integree.SurFichier) Aides.Add("fichiers");
            switch (a.Integree.Nom)
            {
                case "Ajouter": case "Empiler": case "Enfiler": return $"{L0}.Add({ElementListe(a, 1)})";
                case "Inserer": return $"{L0}.Insert({x[1]}, {ElementListe(a, 2)})";
                case "Supprimer": return $"{L0}.RemoveAt({x[1]})";
                case "Vider": return $"{L0}.Clear()";
                case "Depiler": Aides.Add("Depiler"); return $"Depiler({x[0]})";
                case "Sommet": return $"{L0}[{L0}.Count - 1]";
                case "Defiler": Aides.Add("Defiler"); return $"Defiler({x[0]})";
                case "Tete": return $"{L0}[0]";
                case "EstVide": return $"({L0}.Count == 0)";
                case "IndiceDe": return $"{L0}.IndexOf({ElementListe(a, 1)})";
                case "LireFichier": return $"File.ReadAllText({x[0]}).Replace(\"\\r\\n\", \"\\n\")";
                case "LignesFichier": Aides.Add("listes"); return $"new List<string>(File.ReadAllLines({x[0]}))";
                case "EcrireFichier": return $"File.WriteAllText({x[0]}, {Converti(a.Arguments[1], TypeAlgo.Chaine)})";
                case "AjouterFichier": return $"File.AppendAllText({x[0]}, {Converti(a.Arguments[1], TypeAlgo.Chaine)} + \"\\n\")";
                case "FichierExiste": return $"File.Exists({x[0]})";
            }
            return $"{a.Integree.Nom}({string.Join(", ", x)})";
        }

        protected override R Integree(AppelExpr a)
        {
            var x = a.Arguments.Select(E).ToList();
            if (a.Integree.SurListe || a.Integree.SurFichier) return new R(ListeOuFichier(a, x), P_ATOME);
            if (Bibliotheque.Fonctions.Contains(a.Integree.Nom)) return new R(Bibliotheque.Appel(Bibliotheque.Langue.CSharp, a, x, Biblio), P_ATOME);
            string P(int k) => Par(Expr(a.Arguments[k]), P_ATOME);
            string r = a.Integree.Nom switch
            {
                "Racine" => $"Math.Sqrt({x[0]})",
                "Absolu" => $"Math.Abs({x[0]})",
                "Puissance" => $"Math.Pow({x[0]}, {x[1]})",
                "Maximum" => Imbriquer("Math.Max", x),
                "Minimum" => Imbriquer("Math.Min", x),
                "Arrondi" => x.Count == 1 ? $"(int) Math.Round({x[0]}, MidpointRounding.AwayFromZero)" : $"Math.Round({x[0]}, {x[1]}, MidpointRounding.AwayFromZero)",
                "Ent" => EstEntier(a.Arguments[0]) ? P(0) : $"(int) Math.Floor({x[0]})",
                "Cos" => $"Math.Cos({x[0]})",
                "Sin" => $"Math.Sin({x[0]})",
                "Tan" => $"Math.Tan({x[0]})",
                "Logarithme" => $"Math.Log({x[0]})",
                "Log10" => $"Math.Log10({x[0]})",
                "Exponentielle" => $"Math.Exp({x[0]})",
                "Modulo" => $"{P(0)} % {P(1)}",
                "Alea" => x.Count == 0 ? $"{Aide("hasard")}.NextDouble()" : $"{Aide("hasard")}.Next({x[0]})",
                "AleaEntre" => $"{Aide("hasard")}.Next({x[0]}, {Par(Expr(a.Arguments[1]), P_ADD)} + 1)",
                "Longueur" => a.Arguments[0].Type.EstListe ? $"{P(0)}.Count" : a.Arguments[0].Type.EstTableau && a.Arguments[0].Type.NbDimensions > 1 ? $"{P(0)}.GetLength(0)" : $"{P(0)}.Length",
                "Majuscule" => $"{P(0)}.ToUpperInvariant()",
                "Minuscule" => $"{P(0)}.ToLowerInvariant()",
                "SousChaine" => $"{P(0)}.Substring({x[1]}, {x[2]})",
                "EnEntier" => EstChaine(a.Arguments[0]) ? $"int.Parse({P(0)}.Trim())" : EstEntier(a.Arguments[0]) ? P(0) : $"(int) {P(0)}",
                "EnReel" => EstChaine(a.Arguments[0])
                    ? $"double.Parse({P(0)}.Trim().Replace(',', '.'), {Culture()})"
                    : $"(double) {P(0)}",
                "EnChaine" => Texte(a.Arguments[0]),
                "Plafond" => EstEntier(a.Arguments[0]) ? P(0) : $"(int) Math.Ceiling({x[0]})",
                "Acos" => $"Math.Acos({x[0]})",
                "Asin" => $"Math.Asin({x[0]})",
                "Atan" => $"Math.Atan({x[0]})",
                "Signe" => $"Math.Sign({x[0]})",
                "EstPair" => $"{Par(Expr(a.Arguments[0]), P_MUL)} % 2 == 0",
                "EstImpair" => $"{Par(Expr(a.Arguments[0]), P_MUL)} % 2 != 0",
                "Pi" => "Math.PI",
                "Position" => $"{P(0)}.IndexOf({x[1]}, StringComparison.Ordinal)",
                "Contient" => $"{P(0)}.Contains({x[1]})",
                "Remplacer" => $"{P(0)}.Replace({x[1]}, {x[2]})",
                "Inverser" => $"string.Concat(System.Linq.Enumerable.Reverse({x[0]}))",
                "SansEspaces" => $"{P(0)}.Trim()",
                "CodeCar" => $"(int) {P(0)}[0]",
                "Car" => $"((char) {Par(Expr(a.Arguments[0]), P_UNAIRE)}).ToString()",
                _ => $"{a.Integree.Nom}({string.Join(", ", x)})"
            };
            int prio = a.Integree.Nom is "Modulo" ? P_MUL : a.Integree.Nom is "EstPair" or "EstImpair" ? P_CMP
                     : r.StartsWith("(int)") || r.StartsWith("(double)") ? P_UNAIRE : P_ATOME;
            return new R(r, prio);
        }

        private string Culture() { Aides.Add("culture"); return "CultureInfo.InvariantCulture"; }
    }
}

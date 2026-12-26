using System.Collections.Generic;
using System.Linq;
using AlgoCraft.Core.Semantique;
using AlgoCraft.Core.Syntaxe;

namespace AlgoCraft.Core.Generation
{
    /// <summary>Traduction vers Java (classe Main, à enregistrer dans Main.java).</summary>
    public sealed class GenerateurJava : GenerateurAccolades
    {
        public override string Langage => "Java";
        public override string Extension => ".java";

        private static readonly HashSet<string> _reserves = new HashSet<string>
        {
            "abstract", "assert", "boolean", "break", "byte", "case", "catch", "char", "class", "const", "continue", "default",
            "do", "double", "else", "enum", "extends", "final", "finally", "float", "for", "goto", "if", "implements", "import",
            "instanceof", "int", "interface", "long", "native", "new", "package", "private", "protected", "public", "return",
            "short", "static", "strictfp", "super", "switch", "synchronized", "this", "throw", "throws", "transient", "try",
            "void", "volatile", "while", "true", "false", "null", "var", "record", "yield",
            "Main", "String", "Math", "System", "Scanner", "Object", "main", "args", "entree"
        };
        protected override ISet<string> MotsReserves => _reserves;
        protected override ISet<string> NomsAides => new HashSet<string> { "texte", "arrondi", "lireEntier", "lireReel", "lireChaine", "lireBooleen", "lireFichier", "lignesFichier", "ecrireFichier" };

        private string Type(TypeAlgo t) => t.Genre switch
        {
            GenreType.Entier => "int",
            GenreType.Reel => "double",
            GenreType.Chaine => "String",
            GenreType.Booleen => "boolean",
            GenreType.Structure => Nom(t.Structure),
            GenreType.Tableau => t.EstListe ? $"java.util.ArrayList<{Boite(t.Element)}>" : Type(t.Element) + string.Concat(Enumerable.Repeat("[]", t.NbDimensions)),
            _ => "void"
        };

        /// <summary>Type « objet » des cases d'une ArrayList (Integer pour int…).</summary>
        private string Boite(TypeAlgo t) => t.Genre switch
        {
            GenreType.Entier => "Integer",
            GenreType.Reel => "Double",
            GenreType.Booleen => "Boolean",
            _ => Type(t)
        };

        /// <summary>Lecture d'une case de liste, convertie en type simple pour que == et les calculs fonctionnent.</summary>
        private string LireCaseListe(string liste, string indice, TypeAlgo element) =>
            element.Genre switch
            {
                GenreType.Entier => $"((int) {liste}.get({indice}))",
                GenreType.Reel => $"((double) {liste}.get({indice}))",
                GenreType.Booleen => $"((boolean) {liste}.get({indice}))",
                _ => $"{liste}.get({indice})"
            };

        protected override string Index(IndexExpr ix) =>
            ix.Objet.Type.EstListe ? LireCaseListe(Par(Expr(ix.Objet), P_ATOME), E(ix.Indices[0]), ix.Objet.Type.Element) : base.Index(ix);

        protected override string Affecter(Expression cible, Expression valeur) =>
            cible is IndexExpr ix && ix.Objet.Type.EstListe
                ? $"{Par(Expr(ix.Objet), P_ATOME)}.set({E(ix.Indices[0])}, {Converti(valeur, cible.Type)});"
                : base.Affecter(cible, valeur);

        /// <summary>Élément pour une ArrayList&lt;Double&gt; : un entier doit devenir un double (sinon indexOf ne le trouve pas).</summary>
        private string ElementJava(AppelExpr a, int k) =>
            a.Arguments[0].Type.Element.Genre == GenreType.Reel && EstEntier(a.Arguments[k]) && !(a.Arguments[k] is Litteral)
                ? $"(double) {Par(Expr(a.Arguments[k]), P_UNAIRE)}" : ElementListe(a, k);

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
            _resultats = 0;
            string contenu = Capturer(() => Indenter(GenererClasse));
            L("// " + EnTete);
            if (Aides.Contains("scanner")) L("import java.util.Scanner;");
            L();
            L("public class Main {");
            Indenter(() =>
            {
                if (Aides.Contains("scanner")) { L("static Scanner entree = new Scanner(System.in);"); L(); }
            });
            Brut(contenu);
            Indenter(GenererAides);
            Indenter(() => EcrireBibliotheque(Bibliotheque.Langue.Java));
            L("}");
        }

        private void GenererClasse()
        {
            foreach (var s in Prog.Structures)
            {
                L($"static class {Nom(s)} {{");
                Indenter(() =>
                {
                    for (int k = 0; k < s.Champs.Count; k++) L($"{Type(s.Champs[k].Type)} {NomChamp(s, k)} = {Defaut(s.Champs[k].Type)};");
                    L();
                    L($"{Nom(s)} copier() {{");
                    Indenter(() =>
                    {
                        L($"{Nom(s)} copie = new {Nom(s)}();");
                        // Copie complète : un champ structure est copié lui aussi (comme dans AlgoCraft)
                        for (int k = 0; k < s.Champs.Count; k++)
                            L($"copie.{NomChamp(s, k)} = {NomChamp(s, k)}{(s.Champs[k].Type.EstStructure ? ".copier()" : "")};");
                        L("return copie;");
                    });
                    L("}");
                });
                L("}");
                L();
            }
            foreach (var c in Prog.Constantes) L($"static final {Type(c.Symbole.Type)} {Nom(c.Symbole)} = {E(c.Valeur)};");
            if (Prog.Constantes.Count > 0) L();
            foreach (var s in Prog.Globales) L(Declarer(s, true));
            if (Prog.Globales.Count > 0) L();

            foreach (var r in Prog.Routines)
            {
                RoutineCourante = r;
                var refs = ParametresReference(r);
                string retour = r.EstFonction ? Type(r.TypeRetour) : refs.Count == 1 ? Type(refs[0].Type) : refs.Count > 1 ? "Object[]" : "void";
                string ps = string.Join(", ", r.Parametres.Select(p => $"{Type(p.Type)} {Nom(p.Symbole)}"));
                if (refs.Count > 0)
                    L($"// Java ne passe pas les variables par référence : la nouvelle valeur de {string.Join(", ", refs.Select(x => Nom(x.Symbole)))} est renvoyée");
                L($"static {retour} {Nom(r)}({ps}) {{");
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
                        L($"throw new IllegalStateException(\"La fonction {r.Nom} s'est terminée sans Retourne\");");
                    if (refs.Count > 0 && !AnalyseurSemantique.TerminePartout(r.Corps)) L(RetourProcedure());
                });
                L("}");
                L();
                RoutineCourante = null;
            }

            L("public static void main(String[] args) {");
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
                return $"{prefixe}{Type(s.Type)} {Nom(s)} = {(!(v is TableauExpr t) ? Converti(v, s.Type) : s.Type.EstListe ? NouveauTableau(t, s.Type) : Accolades(t, s.Type))};";
            if (s.Type.EstListe) return $"{prefixe}{Type(s.Type)} {Nom(s)} = new java.util.ArrayList<>();";
            if (s.Type.EstTableau)
            {
                // Tableau global : créé au début de main ; local de taille fixe : créé tout de suite
                if (global || TailleVariable(s)) return $"{prefixe}{Type(s.Type)} {Nom(s)};";
                return $"{Type(s.Type)} {Nom(s)} = {Allocation(s.Type)};";
            }
            return $"{prefixe}{Type(s.Type)} {Nom(s)} = {Defaut(s.Type)};";
        }

        protected override string NouveauTableau(TableauExpr t, TypeAlgo type)
        {
            if (!type.EstListe) return $"new {Type(type)} {Accolades(t, type)}";
            string valeurs = EntreCrochets(t, "", "", e => type.Element.Genre == GenreType.Reel && EstEntier(e) && !(e is Litteral)
                ? $"(double) {Par(Expr(e), P_UNAIRE)}" : Converti(e, type.Element));
            return t.Elements.Count == 0 ? "new java.util.ArrayList<>()" : $"new java.util.ArrayList<>(java.util.List.of({valeurs}))";
        }

        private string Allocation(TypeAlgo t) =>
            $"new {Type(t.Element)}{string.Concat(t.Dimensions.Select(d => $"[{E(d)}]"))}";

        protected override IEnumerable<string> CreerTableau(Symbole s)
        {
            if (s.Type.EstListe) yield break;   // liste : créée dans sa déclaration
            yield return $"{Nom(s)} = {Allocation(s.Type)};";
            foreach (var l in Remplir(s)) yield return l;
        }

        /// <summary>Les cases de texte et de structure doivent être remplies (sinon elles valent null).</summary>
        private IEnumerable<string> Remplir(Symbole s)
        {
            var el = s.Type.Element;
            if (s.Type.EstListe || (el.Genre != GenreType.Chaine && !el.EstStructure)) yield break;
            var dims = s.Type.Dimensions;
            string boucles = string.Concat(dims.Select((d, k) => $"for (int k{k} = 0; k{k} < {E(d)}; k{k}++) "));
            string cases = string.Concat(dims.Select((d, k) => $"[k{k}]"));
            yield return $"{boucles}{Nom(s)}{cases} = {Defaut(el)};";
        }

        private void GenererAides()
        {
            if (Aides.Contains("texte"))
            {
                L();
                L("// Affichage comme AlgoCraft : réels sans zéros inutiles (10 décimales au plus), Vrai / Faux");
                L("static String texte(double x) {");
                Indenter(() =>
                {
                    L("String s = new java.math.BigDecimal(x).setScale(10, java.math.RoundingMode.HALF_EVEN).stripTrailingZeros().toPlainString();");
                    L("return s.equals(\"-0\") ? \"0\" : s;");
                });
                L("}");
                L();
                L("static String texte(boolean b) {");
                Indenter(() => L("return b ? \"Vrai\" : \"Faux\";"));
                L("}");
            }
            if (Aides.Contains("arrondi"))
            {
                L();
                L("// Arrondi au plus proche, 0.5 étant arrondi en s'éloignant de zéro");
                L("static int arrondi(double x) {");
                Indenter(() => L("return (int) (Math.signum(x) * Math.floor(Math.abs(x) + 0.5));"));
                L("}");
                L();
                L("static double arrondi(double x, int decimales) {");
                Indenter(() => { L("double f = Math.pow(10, decimales);"); L("return Math.signum(x) * Math.floor(Math.abs(x) * f + 0.5) / f;"); });
                L("}");
            }
            void Lecture(string nom, string type, string corps)
            {
                if (!Aides.Contains(nom)) return;
                L();
                L($"static {type} {nom}() {{");
                Indenter(() => L(corps));
                L("}");
            }
            // Version 5 : fichiers texte (UTF-8) ; une erreur d'entrée-sortie arrête le programme avec un message clair
            if (Aides.Contains("lireFichier") || Aides.Contains("lignesFichier"))
            {
                L();
                L("static String lireFichier(String nom) {");
                Indenter(() =>
                {
                    L("try { return java.nio.file.Files.readString(java.nio.file.Path.of(nom)).replace(\"\\r\\n\", \"\\n\"); }");
                    L("catch (java.io.IOException e) { throw new RuntimeException(\"Impossible de lire \" + nom, e); }");
                });
                L("}");
            }
            if (Aides.Contains("lignesFichier"))
            {
                L();
                L("static java.util.ArrayList<String> lignesFichier(String nom) {");
                Indenter(() =>
                {
                    L("String texte = lireFichier(nom);");
                    L("java.util.ArrayList<String> lignes = new java.util.ArrayList<>();");
                    L("if (texte.isEmpty()) return lignes;");
                    L("if (texte.endsWith(\"\\n\")) texte = texte.substring(0, texte.length() - 1);");
                    L("lignes.addAll(java.util.Arrays.asList(texte.split(\"\\n\", -1)));");
                    L("return lignes;");
                });
                L("}");
            }
            if (Aides.Contains("ecrireFichier"))
            {
                L();
                L("static void ecrireFichier(String nom, String texte, boolean ajouter) {");
                Indenter(() =>
                {
                    L("try {");
                    Indenter(() =>
                    {
                        L("if (ajouter) java.nio.file.Files.writeString(java.nio.file.Path.of(nom), texte, java.nio.file.StandardOpenOption.CREATE, java.nio.file.StandardOpenOption.APPEND);");
                        L("else java.nio.file.Files.writeString(java.nio.file.Path.of(nom), texte);");
                    });
                    L("} catch (java.io.IOException e) { throw new RuntimeException(\"Impossible d'écrire \" + nom, e); }");
                });
                L("}");
            }
            Lecture("lireEntier", "int", "return Integer.parseInt(entree.nextLine().trim());");
            Lecture("lireReel", "double", "return Double.parseDouble(entree.nextLine().trim().replace(',', '.'));");
            Lecture("lireChaine", "String", "return entree.nextLine();");
            Lecture("lireBooleen", "boolean", "String s = entree.nextLine().trim().toLowerCase();\n" + new string(' ', 8) +
                "return s.equals(\"vrai\") || s.equals(\"true\") || s.equals(\"1\") || s.equals(\"oui\");");
        }

        // ── Spécificités Java ────────────────────────────────────────────────

        private string Aide(string nom) { Aides.Add(nom); if (nom.StartsWith("lire")) Aides.Add("scanner"); return nom; }

        protected override string Ecrire(List<Expression> morceaux)
        {
            if (morceaux.Count == 0) return "System.out.println();";
            var parties = morceaux.Select((m, k) =>
                EstChaine(m) ? Par(Expr(m), P_ADD + 1)
                : EstEntier(m) && k > 0 ? Par(Expr(m), P_ADD + 1)
                : Texte(m)).ToList();
            return $"System.out.println({string.Join(" + ", parties)});";
        }

        protected override IEnumerable<string> Lire(Expression c)
        {
            string f = c.Type.Genre switch { GenreType.Entier => "lireEntier", GenreType.Reel => "lireReel", GenreType.Booleen => "lireBooleen", _ => "lireChaine" };
            if (c is IndexExpr ix && ix.Objet.Type.EstListe) { yield return $"{Par(Expr(ix.Objet), P_ATOME)}.set({E(ix.Indices[0])}, {Aide(f)}());"; yield break; }
            yield return $"{E(c)} = {Aide(f)}();";
        }

        protected override string Texte(Expression e) =>
            EstChaine(e) ? E(e)
            : EstEntier(e) ? $"String.valueOf({E(e)})"
            : $"{Aide("texte")}({E(e)})";

        private int _resultats;

        protected override string RetourProcedure()
        {
            var refs = ParametresReference(RoutineCourante);
            if (refs.Count == 0) return "return;";
            return refs.Count == 1 ? $"return {Nom(refs[0].Symbole)};" : $"return new Object[] {{ {string.Join(", ", refs.Select(p => Nom(p.Symbole)))} }};";
        }

        protected override IEnumerable<string> AppelProcedure(AppelExpr appel)
        {
            var r = appel.Routine;
            var refs = ParametresReference(r);
            if (refs.Count == 0) { yield return E(appel) + ";"; yield break; }
            var cibles = r.Parametres.Select((p, k) => (p, k)).Where(x => EstRendu(x.p)).ToList();
            if (cibles.Count == 1) { yield return $"{E(appel.Arguments[cibles[0].k])} = {E(appel)};"; yield break; }
            string tmp = "resultat" + (++_resultats);
            yield return $"Object[] {tmp} = {E(appel)};";
            for (int i = 0; i < cibles.Count; i++)
                yield return $"{E(appel.Arguments[cibles[i].k])} = ({Type(cibles[i].p.Type)}) {tmp}[{i}];";
        }

        protected override string CopieStructure(string expr) => $"{expr}.copier()";

        /// <summary>Copie complète d'un tableau passé par valeur (cases structures copiées une à une).</summary>
        protected override string CopieTableau(string expr, TypeAlgo t) =>
            !t.EstListe ? CopieJava(expr, t.Element, t.NbDimensions, 0)
            : t.Element.EstStructure ? $"new java.util.ArrayList<>({expr}.stream().map(_c0 -> _c0.copier()).toList())"
            : $"new java.util.ArrayList<>({expr})";

        private string CopieJava(string expr, TypeAlgo element, int dims, int niveau)
        {
            if (dims == 1 && !element.EstStructure) return $"{expr}.clone()";
            string v = "_c" + niveau;
            string interieur = dims == 1 ? $"{v}.copier()" : CopieJava(v, element, dims - 1, niveau + 1);
            string type = Type(element) + string.Concat(Enumerable.Repeat("[]", dims));
            return $"java.util.Arrays.stream({expr}).map({v} -> {interieur}).toArray({type}::new)";
        }
        protected override string EnEntier(Expression reel) => $"(int) {Par(Expr(reel), P_ATOME)}";
        protected override string CalculVerifie(string op, Expression g, Expression d) =>
            $"Math.{(op == "*" ? "multiplyExact" : op == "+" ? "addExact" : "subtractExact")}({E(g)}, {E(d)})";
        protected override string Puissance(Expression g, Expression d) => $"Math.pow({E(g)}, {E(d)})";
        protected override string CaractereDe(IndexExpr ix) => $"String.valueOf({Par(Expr(ix.Objet), P_ATOME)}.charAt({E(ix.Indices[0])}))";
        protected override string Egal(Expression g, Expression d) =>
            EstChaine(g) ? $"{Par(Expr(g), P_ATOME)}.equals({E(d)})" : base.Egal(g, d);
        protected override string ComparerChaines(Expression g, Expression d, string op) =>
            op == "!=" ? $"!{Par(Expr(g), P_ATOME)}.equals({E(d)})"
            : op == "==" ? $"{Par(Expr(g), P_ATOME)}.equals({E(d)})"
            : $"{Par(Expr(g), P_ATOME)}.compareTo({E(d)}) {op} 0";

        protected override IEnumerable<string> Pause()
        {
            Aides.Add("scanner");
            yield return $"System.out.println(\"{MessagePause}\");";
            yield return "entree.nextLine();";
        }

        /// <summary>Version 5 — listes (java.util.ArrayList) et fichiers texte (java.nio.file).</summary>
        private string ListeOuFichier(AppelExpr a, List<string> x)
        {
            string L0 = Par(Expr(a.Arguments[0]), P_ATOME);
            var el = a.Arguments[0].Type.Element;
            string Prim(string objet) => el.Genre switch
            {
                GenreType.Entier => $"((int) {objet})",
                GenreType.Reel => $"((double) {objet})",
                GenreType.Booleen => $"((boolean) {objet})",
                _ => objet
            };
            switch (a.Integree.Nom)
            {
                case "Ajouter": case "Empiler": case "Enfiler": return $"{L0}.add({ElementJava(a, 1)})";
                case "Inserer": return $"{L0}.add({x[1]}, {ElementJava(a, 2)})";
                case "Supprimer": return $"{L0}.remove((int) ({x[1]}))";
                case "Vider": return $"{L0}.clear()";
                case "Depiler": return Prim($"{L0}.remove({L0}.size() - 1)");
                case "Sommet": return Prim($"{L0}.get({L0}.size() - 1)");
                case "Defiler": return Prim($"{L0}.remove(0)");
                case "Tete": return Prim($"{L0}.get(0)");
                case "EstVide": return $"{L0}.isEmpty()";
                case "IndiceDe": return $"{L0}.indexOf({ElementJava(a, 1)})";
                case "LireFichier": return $"{Aide("lireFichier")}({x[0]})";
                case "LignesFichier": return $"{Aide("lignesFichier")}({x[0]})";
                case "EcrireFichier": return $"{Aide("ecrireFichier")}({x[0]}, {Converti(a.Arguments[1], TypeAlgo.Chaine)}, false)";
                case "AjouterFichier": Aides.Add("ecrireFichier"); return $"ecrireFichier({x[0]}, {Converti(a.Arguments[1], TypeAlgo.Chaine)} + \"\\n\", true)";
                case "FichierExiste": return $"java.nio.file.Files.isRegularFile(java.nio.file.Path.of({x[0]}))";
            }
            return $"{a.Integree.Nom}({string.Join(", ", x)})";
        }

        protected override R Integree(AppelExpr a)
        {
            var x = a.Arguments.Select(E).ToList();
            if (a.Integree.SurListe || a.Integree.SurFichier) return new R(ListeOuFichier(a, x), P_ATOME);
            if (Bibliotheque.Fonctions.Contains(a.Integree.Nom)) return new R(Bibliotheque.Appel(Bibliotheque.Langue.Java, a, x, Biblio), P_ATOME);
            bool entiers = a.Arguments.All(EstEntier);
            string P(int k) => Par(Expr(a.Arguments[k]), P_ATOME);
            string r = a.Integree.Nom switch
            {
                "Racine" => $"Math.sqrt({x[0]})",
                "Absolu" => $"Math.abs({x[0]})",
                "Puissance" => $"Math.pow({x[0]}, {x[1]})",
                "Maximum" => Imbriquer("Math.max", x),
                "Minimum" => Imbriquer("Math.min", x),
                "Arrondi" => $"{Aide("arrondi")}({string.Join(", ", x)})",
                "Ent" => $"(int) Math.floor({x[0]})",
                "Cos" => $"Math.cos({x[0]})",
                "Sin" => $"Math.sin({x[0]})",
                "Tan" => $"Math.tan({x[0]})",
                "Logarithme" => $"Math.log({x[0]})",
                "Log10" => $"Math.log10({x[0]})",
                "Exponentielle" => $"Math.exp({x[0]})",
                "Modulo" => $"{P(0)} % {P(1)}",
                "Alea" => x.Count == 0 ? "Math.random()" : $"(int) (Math.random() * {Par(Expr(a.Arguments[0]), P_MUL + 1)})",
                "AleaEntre" => $"{Par(Expr(a.Arguments[0]), P_ADD)} + (int) (Math.random() * ({x[1]} - {Par(Expr(a.Arguments[0]), P_ADD + 1)} + 1))",
                "Longueur" => a.Arguments[0].Type.EstListe ? $"{P(0)}.size()" : a.Arguments[0].Type.EstTableau ? $"{P(0)}.length" : $"{P(0)}.length()",
                "Majuscule" => $"{P(0)}.toUpperCase()",
                "Minuscule" => $"{P(0)}.toLowerCase()",
                "SousChaine" => $"{P(0)}.substring({x[1]}, {Par(Expr(a.Arguments[1]), P_ADD)} + {Par(Expr(a.Arguments[2]), P_ADD + 1)})",
                "EnEntier" => EstChaine(a.Arguments[0]) ? $"Integer.parseInt({P(0)}.trim())" : EstEntier(a.Arguments[0]) ? P(0) : $"(int) {P(0)}",
                "EnReel" => EstChaine(a.Arguments[0]) ? $"Double.parseDouble({P(0)}.trim().replace(',', '.'))" : $"(double) {P(0)}",
                "EnChaine" => Texte(a.Arguments[0]),
                "Plafond" => $"(int) Math.ceil({x[0]})",
                "Acos" => $"Math.acos({x[0]})",
                "Asin" => $"Math.asin({x[0]})",
                "Atan" => $"Math.atan({x[0]})",
                "Signe" => $"(int) Math.signum({x[0]})",
                "EstPair" => $"{Par(Expr(a.Arguments[0]), P_MUL)} % 2 == 0",
                "EstImpair" => $"{Par(Expr(a.Arguments[0]), P_MUL)} % 2 != 0",
                "Pi" => "Math.PI",
                "Position" => $"{P(0)}.indexOf({x[1]})",
                "Contient" => $"{P(0)}.contains({x[1]})",
                "Remplacer" => $"{P(0)}.replace({x[1]}, {x[2]})",
                "Inverser" => $"new StringBuilder({x[0]}).reverse().toString()",
                "SansEspaces" => $"{P(0)}.trim()",
                "CodeCar" => $"(int) {P(0)}.charAt(0)",
                "Car" => $"String.valueOf((char) {Par(Expr(a.Arguments[0]), P_UNAIRE)})",
                _ => $"{a.Integree.Nom}({string.Join(", ", x)})"
            };
            _ = entiers;
            int prio = a.Integree.Nom is "Modulo" ? P_MUL : a.Integree.Nom is "AleaEntre" ? P_ADD : a.Integree.Nom is "EstPair" or "EstImpair" ? P_CMP
                     : r.StartsWith("(int)") || r.StartsWith("(double)") ? P_UNAIRE : P_ATOME;
            return new R(r, prio);
        }
    }
}

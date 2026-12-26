using System.Collections.Generic;
using System.Linq;
using AlgoCraft.Core.Semantique;
using AlgoCraft.Core.Syntaxe;

namespace AlgoCraft.Core.Generation
{
    /// <summary>Traduction vers JavaScript (exécutable avec Node.js : node programme.js).</summary>
    public sealed class GenerateurJavaScript : GenerateurAccolades
    {
        public override string Langage => "JavaScript";
        public override string Extension => ".js";

        private static readonly HashSet<string> _reserves = new HashSet<string>
        {
            "break", "case", "catch", "class", "const", "continue", "debugger", "default", "delete", "do", "else", "export",
            "extends", "false", "finally", "for", "function", "if", "import", "in", "instanceof", "new", "null", "return",
            "super", "switch", "this", "throw", "true", "try", "typeof", "var", "void", "while", "with", "let", "static",
            "yield", "await", "enum", "implements", "interface", "package", "private", "protected", "public", "arguments",
            "eval", "undefined", "NaN", "Infinity", "Math", "String", "Number", "Array", "Object", "console", "require",
            "parseInt", "parseFloat", "lignes", "ligneCourante", "process", "module", "name", "length"
        };
        protected override ISet<string> MotsReserves => _reserves;
        protected override ISet<string> NomsAides => new HashSet<string> { "texte", "arrondi", "lireLigne", "lireEntier", "lireReel", "lireChaine", "lireBooleen", "fs", "div", "mod" };

        private string Defaut(TypeAlgo t) => t.Genre switch
        {
            GenreType.Entier => "0",
            GenreType.Reel => "0.0",
            GenreType.Chaine => "\"\"",
            GenreType.Booleen => "false",
            GenreType.Structure => $"nouveau{Nom(t.Structure)}()",
            _ => "null"
        };

        protected override void GenererProgramme()
        {
            string contenu = Capturer(GenererCorpsProgramme);
            L("// " + EnTete);
            L("// Exécution : node programme.js   (les saisies sont lues sur l'entrée standard)");
            L("\"use strict\";");
            L();
            if (Aides.Contains("fs")) { L("const fs = require(\"fs\");"); L(); }
            GenererAides();
            EcrireBibliotheque(Bibliotheque.Langue.JavaScript);
            Brut(contenu);
        }

        private void GenererCorpsProgramme()
        {
            foreach (var s in Prog.Structures)
            {
                L($"// Structure {s.Nom}");
                L($"function nouveau{Nom(s)}() {{");
                Indenter(() => L("return { " + string.Join(", ", s.Champs.Select((c, k) => $"{NomChamp(s, k)}: {Defaut(c.Type)}")) + " };"));
                L("}");
                L();
            }
            foreach (var c in Prog.Constantes) L($"const {Nom(c.Symbole)} = {E(c.Valeur)};");
            if (Prog.Constantes.Count > 0) L();
            foreach (var s in Prog.Globales) L(Declarer(s, true));
            if (Prog.Globales.Count > 0) L();

            foreach (var r in Prog.Routines)
            {
                RoutineCourante = r;
                L($"function {Nom(r)}({string.Join(", ", r.Parametres.Select(p => Nom(p.Symbole)))}) {{");
                Indenter(() =>
                {
                    var locales = r.Symboles.Where(s => s.Genre == GenreSymbole.Locale).ToList();
                    var refs = ParametresReference(r);
                    if (refs.Count > 0)
                        L($"// Paramètre{(refs.Count > 1 ? "s" : "")} modifié{(refs.Count > 1 ? "s" : "")} : {string.Join(", ", refs.Select(x => Nom(x.Symbole)))} (nouvelle valeur renvoyée à l'appelant)");
                    foreach (var s in locales) L(Declarer(s, false));
                    Corps(r.Corps, locales);
                    if (refs.Count > 0 && !AnalyseurSemantique.TerminePartout(r.Corps)) L(RetourProcedure());
                });
                L("}");
                L();
                RoutineCourante = null;
            }

            if (Prog.Routines.Count > 0) L("// Programme principal");
            Corps(Prog.Corps, Prog.Globales);
        }

        protected override string Declarer(Symbole s, bool global)
        {
            if (ValeurDeclaree(s) is Expression v) return $"let {Nom(s)} = {(v is TableauExpr t ? NouveauTableau(t, s.Type) : Converti(v, s.Type))};";
            if (s.Type.EstListe) return $"let {Nom(s)} = [];";
            if (s.Type.EstTableau)
                return TailleVariable(s) ? $"let {Nom(s)};" : $"let {Nom(s)} = {Allocation(s.Type)};";
            return $"let {Nom(s)} = {Defaut(s.Type)};";
        }

        protected override string NouveauTableau(TableauExpr t, TypeAlgo type) => EntreCrochets(t, "[", "]", e => Converti(e, type.Element));

        /// <summary>new Array(n).fill(0), ou Array.from pour plusieurs dimensions et pour des structures.</summary>
        private string Allocation(TypeAlgo t)
        {
            var dims = t.Dimensions.Select(E).ToList();
            string el = Defaut(t.Element);
            string r = t.Element.EstStructure ? $"Array.from({{ length: {dims[^1]} }}, () => {el})" : $"new Array({dims[^1]}).fill({el})";
            for (int d = dims.Count - 2; d >= 0; d--) r = $"Array.from({{ length: {dims[d]} }}, () => {r})";
            return r;
        }

        protected override IEnumerable<string> CreerTableau(Symbole s)
        {
            yield return $"{Nom(s)} = {Allocation(s.Type)};";
        }

        private void GenererAides()
        {
            if (Aides.Contains("texte"))
            {
                L("// Affichage comme AlgoCraft : réels sans zéros inutiles (10 décimales au plus), Vrai / Faux");
                L("function texte(v) {");
                Indenter(() =>
                {
                    L("if (typeof v === \"boolean\") return v ? \"Vrai\" : \"Faux\";");
                    L("const s = v.toFixed(10).replace(/0+$/, \"\").replace(/\\.$/, \"\");");
                    L("return s === \"-0\" ? \"0\" : s;");
                });
                L("}");
                L();
            }
            if (Aides.Contains("arrondi"))
            {
                L("// Arrondi au plus proche, 0.5 étant arrondi en s'éloignant de zéro");
                L("function arrondi(x, decimales = 0) {");
                Indenter(() => { L("const f = 10 ** decimales;"); L("return Math.sign(x) * Math.floor(Math.abs(x) * f + 0.5) / f;"); });
                L("}");
                L();
            }
            if (Aides.Contains("div"))
            {
                L("// Division entière (tronquée vers zéro) ; diviser par 0 est une erreur, comme dans AlgoCraft");
                L("function div(a, b) {");
                Indenter(() => { L("if (b === 0) throw new Error(\"Division entière par zéro\");"); L("return Math.trunc(a / b);"); });
                L("}");
                L();
            }
            if (Aides.Contains("mod"))
            {
                L("// Reste de la division ; diviser par 0 est une erreur, comme dans AlgoCraft");
                L("function mod(a, b) {");
                Indenter(() => { L("if (b === 0) throw new Error(\"Reste d'une division par zéro\");"); L("return a % b;"); });
                L("}");
                L();
            }
            if (Aides.Contains("lireLigne"))
            {
                L("// Lecture de l'entrée standard, ligne par ligne");
                L("const lignes = require(\"fs\").readFileSync(0, \"utf8\").split(/\\r?\\n/);");
                L("let ligneCourante = 0;");
                L("function lireLigne() { return ligneCourante < lignes.length ? lignes[ligneCourante++] : \"\"; }");
                if (Aides.Contains("lireEntier")) L("function lireEntier() { return parseInt(lireLigne(), 10); }");
                if (Aides.Contains("lireReel")) L("function lireReel() { return parseFloat(lireLigne().replace(\",\", \".\")); }");
                if (Aides.Contains("lireChaine")) L("function lireChaine() { return lireLigne(); }");
                if (Aides.Contains("lireBooleen")) L("function lireBooleen() { return [\"vrai\", \"true\", \"1\", \"oui\"].includes(lireLigne().trim().toLowerCase()); }");
                L();
            }
        }

        // ── Spécificités JavaScript ──────────────────────────────────────────

        private string Aide(string nom) { Aides.Add(nom); if (nom.StartsWith("lire")) Aides.Add("lireLigne"); return nom; }

        protected override string Ecrire(List<Expression> morceaux)
        {
            if (morceaux.Count == 0) return "console.log();";
            var parties = morceaux.Select((m, k) =>
                EstChaine(m) ? Par(Expr(m), P_ADD + 1)
                : EstEntier(m) && k > 0 ? Par(Expr(m), P_ADD + 1)
                : Texte(m)).ToList();
            return $"console.log({string.Join(" + ", parties)});";
        }

        protected override IEnumerable<string> Lire(Expression c)
        {
            string f = c.Type.Genre switch { GenreType.Entier => "lireEntier", GenreType.Reel => "lireReel", GenreType.Booleen => "lireBooleen", _ => "lireChaine" };
            yield return $"{E(c)} = {Aide(f)}();";
        }

        protected override string Texte(Expression e) =>
            EstChaine(e) ? E(e)
            : EstEntier(e) ? $"String({E(e)})"
            : $"{Aide("texte")}({E(e)})";

        // structuredClone : copie complète (structures imbriquées comprises), comme dans AlgoCraft
        protected override string CopieStructure(string expr) => $"structuredClone({expr})";
        protected override string CopieTableau(string expr, TypeAlgo t) => $"structuredClone({expr})";   // passage par valeur
        protected override string EnEntier(Expression reel) => $"Math.trunc({E(reel)})";
        protected override string Puissance(Expression g, Expression d) => $"Math.pow({E(g)}, {E(d)})";
        protected override string DivisionReelle(Expression g, Expression d) => $"{Par(Expr(g), P_MUL)} / {Par(Expr(d), P_MUL + 1)}";
        protected override string DivisionEntiere(Expression g, Expression d) =>
            DiviseurSur(d) ? $"Math.trunc({Par(Expr(g), P_MUL)} / {Par(Expr(d), P_MUL + 1)})" : $"{Aide("div")}({E(g)}, {E(d)})";
        protected override string Reste(Expression g, Expression d) =>
            DiviseurSur(d) ? base.Reste(g, d) : $"{Aide("mod")}({E(g)}, {E(d)})";
        /// <summary>Diviseur écrit en dur et différent de 0 : pas de vérification. Sinon JavaScript donnerait Infinity ou NaN sans erreur.</summary>
        private static bool DiviseurSur(Expression d) => d is Litteral l && System.Convert.ToDouble(l.Valeur, System.Globalization.CultureInfo.InvariantCulture) != 0;
        protected override string DeclarerValeur(string nom, bool reel, string valeur) => $"const {nom} = {valeur};";
        protected override string CaractereDe(IndexExpr ix) => $"{Par(Expr(ix.Objet), P_ATOME)}[{E(ix.Indices[0])}]";
        protected override string Egal(Expression g, Expression d) => $"{Par(Expr(g), P_ADD)} === {Par(Expr(d), P_ADD)}";
        protected override string ComparerChaines(Expression g, Expression d, string op) =>
            $"{Par(Expr(g), P_ADD)} {(op == "==" ? "===" : op == "!=" ? "!==" : op)} {Par(Expr(d), P_ADD)}";

        protected override string RetourProcedure()
        {
            var refs = ParametresReference(RoutineCourante);
            if (refs.Count == 0) return "return;";
            return refs.Count == 1 ? $"return {Nom(refs[0].Symbole)};" : $"return [{string.Join(", ", refs.Select(p => Nom(p.Symbole)))}];";
        }

        protected override IEnumerable<string> AppelProcedure(AppelExpr appel)
        {
            var r = appel.Routine;
            var refs = ParametresReference(r);
            if (refs.Count == 0) { yield return E(appel) + ";"; yield break; }
            var cibles = r.Parametres.Select((p, k) => (p, k)).Where(x => EstRendu(x.p)).Select(x => E(appel.Arguments[x.k])).ToList();
            yield return cibles.Count == 1 ? $"{cibles[0]} = {E(appel)};" : $"[{string.Join(", ", cibles)}] = {E(appel)};";
        }


        protected override IEnumerable<string> Pause()
        {
            Aides.Add("lireLigne");
            yield return $"console.log(\"{MessagePause}\");";
            yield return "lireLigne();";
        }

        /// <summary>Version 5 — listes (tableaux JavaScript) et fichiers texte (module fs de Node.js).</summary>
        private string ListeOuFichier(AppelExpr a, List<string> x)
        {
            string L0 = Par(Expr(a.Arguments[0]), P_ATOME);
            switch (a.Integree.Nom)
            {
                case "Ajouter": case "Empiler": case "Enfiler": return $"{L0}.push({ElementListe(a, 1)})";
                case "Inserer": return $"{L0}.splice({x[1]}, 0, {ElementListe(a, 2)})";
                case "Supprimer": return $"{L0}.splice({x[1]}, 1)";
                case "Vider": return $"({L0}.length = 0)";
                case "Depiler": return $"{L0}.pop()";
                case "Sommet": return $"{L0}[{L0}.length - 1]";
                case "Defiler": return $"{L0}.shift()";
                case "Tete": return $"{L0}[0]";
                case "EstVide": return $"({L0}.length === 0)";
                case "IndiceDe": return $"{L0}.indexOf({ElementListe(a, 1)})";
                case "LireFichier": Aides.Add("fs"); return $"fs.readFileSync({x[0]}, \"utf8\").replace(/\\r\\n/g, \"\\n\")";
                case "LignesFichier": Aides.Add("fs"); return $"fs.readFileSync({x[0]}, \"utf8\").replace(/\\r\\n/g, \"\\n\").replace(/\\n$/, \"\").split(\"\\n\").filter((l, i, t) => t.length > 1 || l !== \"\")";
                case "EcrireFichier": Aides.Add("fs"); return $"fs.writeFileSync({x[0]}, {Converti(a.Arguments[1], TypeAlgo.Chaine)})";
                case "AjouterFichier": Aides.Add("fs"); return $"fs.appendFileSync({x[0]}, {Converti(a.Arguments[1], TypeAlgo.Chaine)} + \"\\n\")";
                case "FichierExiste": Aides.Add("fs"); return $"fs.existsSync({x[0]})";
            }
            return $"{a.Integree.Nom}({string.Join(", ", x)})";
        }

        protected override R Integree(AppelExpr a)
        {
            var x = a.Arguments.Select(E).ToList();
            if (a.Integree.SurListe || a.Integree.SurFichier) return new R(ListeOuFichier(a, x), P_ATOME);
            if (Bibliotheque.Fonctions.Contains(a.Integree.Nom)) return new R(Bibliotheque.Appel(Bibliotheque.Langue.JavaScript, a, x, Biblio), P_ATOME);
            string P(int k) => Par(Expr(a.Arguments[k]), P_ATOME);
            string r = a.Integree.Nom switch
            {
                "Racine" => $"Math.sqrt({x[0]})",
                "Absolu" => $"Math.abs({x[0]})",
                "Puissance" => $"Math.pow({x[0]}, {x[1]})",
                "Maximum" => $"Math.max({string.Join(", ", x)})",
                "Minimum" => $"Math.min({string.Join(", ", x)})",
                "Arrondi" => $"{Aide("arrondi")}({string.Join(", ", x)})",
                "Ent" => $"Math.floor({x[0]})",
                "Cos" => $"Math.cos({x[0]})",
                "Sin" => $"Math.sin({x[0]})",
                "Tan" => $"Math.tan({x[0]})",
                "Logarithme" => $"Math.log({x[0]})",
                "Log10" => $"Math.log10({x[0]})",
                "Exponentielle" => $"Math.exp({x[0]})",
                "Modulo" => Reste(a.Arguments[0], a.Arguments[1]),
                "Alea" => x.Count == 0 ? "Math.random()" : $"Math.floor(Math.random() * {Par(Expr(a.Arguments[0]), P_MUL + 1)})",
                "AleaEntre" => $"{Par(Expr(a.Arguments[0]), P_ADD)} + Math.floor(Math.random() * ({x[1]} - {Par(Expr(a.Arguments[0]), P_ADD + 1)} + 1))",
                "Longueur" => $"{P(0)}.length",
                "Majuscule" => $"{P(0)}.toUpperCase()",
                "Minuscule" => $"{P(0)}.toLowerCase()",
                "SousChaine" => $"{P(0)}.substring({x[1]}, {Par(Expr(a.Arguments[1]), P_ADD)} + {Par(Expr(a.Arguments[2]), P_ADD + 1)})",
                "EnEntier" => EstChaine(a.Arguments[0]) ? $"parseInt({x[0]}, 10)" : EstEntier(a.Arguments[0]) ? P(0) : $"Math.trunc({x[0]})",
                "EnReel" => EstChaine(a.Arguments[0]) ? $"parseFloat({P(0)}.replace(\",\", \".\"))" : P(0),
                "EnChaine" => Texte(a.Arguments[0]),
                "Plafond" => $"Math.ceil({x[0]})",
                "Acos" => $"Math.acos({x[0]})",
                "Asin" => $"Math.asin({x[0]})",
                "Atan" => $"Math.atan({x[0]})",
                "Signe" => $"Math.sign({x[0]})",
                "EstPair" => $"{Par(Expr(a.Arguments[0]), P_MUL)} % 2 === 0",
                "EstImpair" => $"{Par(Expr(a.Arguments[0]), P_MUL)} % 2 !== 0",
                "Pi" => "Math.PI",
                "Position" => $"{P(0)}.indexOf({x[1]})",
                "Contient" => $"{P(0)}.includes({x[1]})",
                "Remplacer" => $"{P(0)}.split({x[1]}).join({x[2]})",
                "Inverser" => $"{P(0)}.split(\"\").reverse().join(\"\")",
                "SansEspaces" => $"{P(0)}.trim()",
                "CodeCar" => $"{P(0)}.charCodeAt(0)",
                "Car" => $"String.fromCharCode({x[0]})",
                _ => $"{a.Integree.Nom}({string.Join(", ", x)})"
            };
            int prio = a.Integree.Nom is "Modulo" ? P_MUL : a.Integree.Nom is "AleaEntre" ? P_ADD : a.Integree.Nom is "EstPair" or "EstImpair" ? P_CMP : P_ATOME;
            return new R(r, prio);
        }
    }
}

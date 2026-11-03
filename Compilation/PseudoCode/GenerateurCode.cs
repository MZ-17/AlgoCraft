using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Compilation.PseudoCode
{
    /// <summary>
    /// Base des générateurs de code : parcourt l'arbre syntaxique et produit le programme
    /// dans un langage cible. Les comportements par défaut sont ceux des langages à accolades
    /// (C#, Java, JavaScript, C++) ; chaque langage redéfinit ce qui lui est propre.
    /// </summary>
    public abstract class GenerateurCode
    {
        protected Programme Prog;
        protected Routine Courante;                       // routine en cours (null = programme principal)
        protected readonly HashSet<string> Utilises = new HashSet<string>();   // fonctions prédéfinies employées
        private readonly StringBuilder _sb = new StringBuilder();
        private int _niveau;
        private int _temporaires;

        public abstract string Langage { get; }

        public string Generer(string codeAlgo)
        {
            Prog = new AnalyseurPseudoCode().Analyser(codeAlgo);
            Utilises.Clear();
            RecenserFonctions(Prog);
            _sb.Clear();
            _niveau = 0;
            _temporaires = 0;
            EcrireProgramme();
            return _sb.ToString().TrimEnd() + Environment.NewLine;
        }

        protected abstract void EcrireProgramme();

        #region Écriture

        protected void L(string ligne = "")
        {
            if (ligne.Length == 0) { _sb.AppendLine(); return; }
            _sb.Append(' ', _niveau * 4).AppendLine(ligne);
        }

        protected void Indenter() => _niveau++;
        protected void Desindenter() => _niveau--;
        protected string Temporaire() => "_tmp" + (++_temporaires);

        protected virtual void Bloc(IEnumerable<Instruction> instructions)
        {
            Indenter();
            foreach (var i in instructions) Instr(i);
            Desindenter();
        }

        #endregion

        #region Portée et types

        protected Declaration Decl(string nom)
        {
            if (Courante != null)
            {
                var p = Courante.Parametres.FirstOrDefault(x => Egal(x.Nom, nom));
                if (p != null) return new Declaration { Nom = p.Nom, Type = p.Type };
                var loc = Courante.Locales.FirstOrDefault(x => Egal(x.Nom, nom));
                if (loc != null) return loc;
            }
            return Prog.Variables.FirstOrDefault(x => Egal(x.Nom, nom));
        }

        protected Parametre ParametreReference(string nom) =>
            Courante?.Parametres.FirstOrDefault(p => p.ParReference && Egal(p.Nom, nom));

        protected StructureDef Structure(string type) => Prog.Structures.FirstOrDefault(s => Egal(s.Nom, type));

        protected Routine RoutineNommee(string nom) => Prog.Routines.FirstOrDefault(r => Egal(r.Nom, nom));

        protected static bool Egal(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        protected static bool EstNumerique(string type) => type == "entier" || type == "reel";

        /// <summary>Type d'une expression : entier, reel, chaine, caractere, booleen, vide ou nom de structure.</summary>
        protected string TypeDe(Expression e)
        {
            switch (e)
            {
                case Litteral l:
                    if (l.Valeur is string) return "chaine";
                    if (l.Valeur is bool) return "booleen";
                    return l.Texte != null && l.Texte.Contains(".") ? "reel" : "entier";
                case VariableExpr v:
                    return Decl(v.Nom)?.Type ?? "entier";
                case IndexExpr ix:
                    var d = Decl(ix.Nom);
                    if (d == null) return "entier";
                    return d.EstTableau ? d.Type : d.Type == "chaine" ? "caractere" : d.Type;
                case ChampExpr c:
                    var s = Structure(Decl(c.Variable)?.Type ?? "");
                    return s?.Champs.FirstOrDefault(f => Egal(f.Nom, c.Champ))?.Type ?? "entier";
                case AppelExpr a:
                    var r = RoutineNommee(a.Nom);
                    if (r != null) return r.TypeRetour ?? "vide";
                    return TypePredefini(a);
                case UnaireExpr u:
                    return u.Operateur == "NON" ? "booleen" : TypeDe(u.Operande);
                case BinaireExpr b:
                    switch (b.Operateur)
                    {
                        case "ET": case "OU": case "=": case "<>": case "<": case ">": case "<=": case ">=": return "booleen";
                        case "/": case "^": return "reel";
                        case "DIV": case "MOD": return "entier";
                    }
                    string tg = TypeDe(b.Gauche), td = TypeDe(b.Droite);
                    if (b.Operateur == "+" && (EstTexte(tg) || EstTexte(td))) return "chaine";
                    return tg == "reel" || td == "reel" ? "reel" : "entier";
            }
            return "entier";
        }

        protected static bool EstTexte(string type) => type == "chaine" || type == "caractere";

        private string TypePredefini(AppelExpr a)
        {
            switch (a.Nom.ToLowerInvariant())
            {
                case "absolu": case "abs":
                    return a.Arguments.Count > 0 ? TypeDe(a.Arguments[0]) : "reel";
                case "maximum": case "max": case "minimum": case "min":
                    return a.Arguments.Any(x => TypeDe(x) == "reel") ? "reel" : "entier";
                case "arrondi": case "round":
                    return a.Arguments.Count == 2 ? "reel" : "entier";
                case "ent": case "partieentiere": case "floor": case "modulo": case "mod": case "longueur": case "length": case "len": case "aleaentre":
                    return "entier";
                case "alea": case "random":
                    return a.Arguments.Count == 0 ? "reel" : "entier";
                case "majuscule": case "upper": case "minuscule": case "lower": case "souschaine": case "substring":
                    return "chaine";
                default:
                    return "reel";
            }
        }

        // Fonctions prédéfinies utilisées, pour n'inclure que les bibliothèques et utilitaires nécessaires
        private void RecenserFonctions(Programme p)
        {
            void Expr(Expression e)
            {
                switch (e)
                {
                    case AppelExpr a:
                        if (RoutineNommee(a.Nom) == null) Utilises.Add(NomCanonique(a.Nom));
                        a.Arguments.ForEach(Expr);
                        break;
                    case IndexExpr ix: ix.Indices.ForEach(Expr); break;
                    case UnaireExpr u: Expr(u.Operande); break;
                    case BinaireExpr b:
                        if (b.Operateur == "^") Utilises.Add("puissance");
                        Expr(b.Gauche); Expr(b.Droite);
                        break;
                }
            }
            void Instrs(IEnumerable<Instruction> liste)
            {
                foreach (var i in liste)
                {
                    switch (i)
                    {
                        case Affectation a: Expr(a.Cible); Expr(a.Valeur); break;
                        case Ecriture ec: ec.Elements.ForEach(Expr); Utilises.Add("ecrire"); break;
                        case Lecture le: le.Cibles.ForEach(Expr); Utilises.Add("lire"); break;
                        case Retour r: if (r.Valeur != null) Expr(r.Valeur); break;
                        case AppelInstruction ai: Expr(ai.Appel); break;
                        case Si s:
                            foreach (var br in s.Branches) { Expr(br.Key); Instrs(br.Value); }
                            if (s.Sinon != null) Instrs(s.Sinon);
                            break;
                        case Pour po: Expr(po.Debut); Expr(po.Fin); if (po.Pas != null) Expr(po.Pas); Instrs(po.Corps); break;
                        case TantQue t: Expr(t.Condition); Instrs(t.Corps); break;
                        case Repeter rp: Expr(rp.Condition); Instrs(rp.Corps); break;
                    }
                }
            }
            Instrs(p.Corps);
            foreach (var r in p.Routines) Instrs(r.Corps);
        }

        protected static string NomCanonique(string nom)
        {
            switch (nom.ToLowerInvariant())
            {
                case "sqrt": return "racine";
                case "abs": return "absolu";
                case "pow": return "puissance";
                case "max": return "maximum";
                case "min": return "minimum";
                case "round": return "arrondi";
                case "partieentiere": case "floor": return "ent";
                case "log": case "ln": return "logarithme";
                case "exp": return "exponentielle";
                case "mod": return "modulo";
                case "random": return "alea";
                case "randombetween": return "aleaentre";
                case "length": case "len": return "longueur";
                case "upper": return "majuscule";
                case "lower": return "minuscule";
                case "substring": return "souschaine";
                default: return nom.ToLowerInvariant();
            }
        }

        #endregion

        #region Identifiants

        protected abstract HashSet<string> MotsReserves { get; }

        /// <summary>Nom sûr dans le langage cible : sans accent et sans collision avec un mot réservé.</summary>
        protected string Nom(string nom)
        {
            var sb = new StringBuilder();
            foreach (char c in nom.Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
            string n = sb.ToString();
            return MotsReserves.Contains(n) ? n + "_" : n;
        }

        #endregion

        #region Expressions

        protected struct Rendu
        {
            public string Texte;
            public int Prec;     // 1 OU, 2 ET, 3 NON, 4 comparaison, 5 + -, 6 * /, 7 unaire, 8 ^, 9 atome
            public Rendu(string texte, int prec) { Texte = texte; Prec = prec; }
        }

        protected string E(Expression e) => R(e).Texte;

        protected string P(Expression e, int precMin)
        {
            var r = R(e);
            return r.Prec < precMin ? "(" + r.Texte + ")" : r.Texte;
        }

        protected virtual Rendu R(Expression e)
        {
            switch (e)
            {
                case Litteral l: return new Rendu(LitteralTexte(l), 9);
                case VariableExpr v: return new Rendu(Variable(v.Nom), 9);
                case IndexExpr ix: return new Rendu(Index(ix), 9);
                case ChampExpr c: return new Rendu(Variable(c.Variable) + "." + Nom(c.Champ), 9);
                case AppelExpr a: return Appel(a);
                case UnaireExpr u:
                    if (u.Operateur == "NON") return Non(u.Operande);
                    return new Rendu("-" + P(u.Operande, 7), 7);
                case BinaireExpr b: return Binaire(b);
            }
            throw new NotSupportedException(e.GetType().Name);
        }

        protected virtual string LitteralTexte(Litteral l)
        {
            if (l.Valeur is string s) return Chaine(s);
            if (l.Valeur is bool b) return b ? "true" : "false";
            return Nombre(l);
        }

        protected virtual string Nombre(Litteral l) => l.Texte ?? Convert.ToString(l.Valeur, CultureInfo.InvariantCulture);

        protected virtual string Chaine(string s) =>
            "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n") + "\"";

        protected virtual string Variable(string nom) => Nom(nom);

        protected virtual string Index(IndexExpr ix) =>
            Variable(ix.Nom) + string.Concat(ix.Indices.Select(i => "[" + E(i) + "]"));

        protected virtual Rendu Non(Expression operande) => new Rendu("!" + P(operande, 7), 7);
        protected virtual string OpEt => "&&";
        protected virtual string OpOu => "||";
        protected virtual string OpEgal => "==";
        protected virtual string OpDifferent => "!=";

        protected virtual Rendu Binaire(BinaireExpr b)
        {
            string tg = TypeDe(b.Gauche), td = TypeDe(b.Droite);
            switch (b.Operateur)
            {
                case "OU": return new Rendu(P(b.Gauche, 1) + " " + OpOu + " " + P(b.Droite, 2), 1);
                case "ET": return new Rendu(P(b.Gauche, 2) + " " + OpEt + " " + P(b.Droite, 3), 2);
                case "=": case "<>": case "<": case ">": case "<=": case ">=":
                    if (EstTexte(tg) && EstTexte(td)) return ComparerTextes(b.Operateur, b.Gauche, b.Droite);
                    string op = b.Operateur == "=" ? OpEgal : b.Operateur == "<>" ? OpDifferent : b.Operateur;
                    return new Rendu(P(b.Gauche, 5) + " " + op + " " + P(b.Droite, 5), 4);
                case "+":
                    if (EstTexte(tg) || EstTexte(td)) return Concatener(Aplatir(b));
                    return new Rendu(P(b.Gauche, 5) + " + " + P(b.Droite, 6), 5);
                case "-": return new Rendu(P(b.Gauche, 5) + " - " + P(b.Droite, 6), 5);
                case "*": return new Rendu(P(b.Gauche, 6) + " * " + P(b.Droite, 7), 6);
                case "/": return Diviser(b.Gauche, b.Droite, tg == "entier" && td == "entier");
                case "DIV": return DivisionEntiere(b.Gauche, b.Droite, tg == "entier" && td == "entier");
                case "MOD": return Modulo(b.Gauche, b.Droite, tg == "entier" && td == "entier");
                case "^": return new Rendu(FonctionPuissance + "(" + E(b.Gauche) + ", " + E(b.Droite) + ")", 9);
            }
            throw new NotSupportedException(b.Operateur);
        }

        // a + b + c avec au moins une chaîne : liste des morceaux à concaténer
        protected static List<Expression> Aplatir(Expression e)
        {
            var liste = new List<Expression>();
            if (e is BinaireExpr b && b.Operateur == "+")
            {
                liste.AddRange(Aplatir(b.Gauche));
                liste.AddRange(Aplatir(b.Droite));
            }
            else liste.Add(e);
            return liste;
        }

        protected virtual string FonctionPuissance => "pow";
        protected virtual string ConversionReel => "(double)";

        protected virtual Rendu Diviser(Expression g, Expression d, bool deuxEntiers) =>
            deuxEntiers
                ? new Rendu(ConversionReel + " " + P(g, 7) + " / " + P(d, 7), 6)
                : new Rendu(P(g, 6) + " / " + P(d, 7), 6);

        protected virtual Rendu DivisionEntiere(Expression g, Expression d, bool deuxEntiers) =>
            deuxEntiers
                ? new Rendu(P(g, 6) + " / " + P(d, 7), 6)
                : new Rendu(VersEntier(P(g, 6) + " / " + P(d, 7)), 9);

        protected virtual Rendu Modulo(Expression g, Expression d, bool deuxEntiers) =>
            new Rendu(P(g, 6) + " % " + P(d, 7), 6);

        protected virtual Rendu ComparerTextes(string op, Expression g, Expression d)
        {
            string o = op == "=" ? OpEgal : op == "<>" ? OpDifferent : op;
            return new Rendu(P(g, 5) + " " + o + " " + P(d, 5), 4);
        }

        /// <summary>Concaténation de morceaux dont au moins un est du texte.</summary>
        protected virtual Rendu Concatener(List<Expression> morceaux)
        {
            var parts = morceaux.Select((m, i) => i == 0 && !EstTexte(TypeDe(m)) ? "\"\" + " + TexteDe(m) : TexteDe(m));
            return new Rendu(string.Join(" + ", parts), 5);
        }

        /// <summary>Expression convertie en texte, comme l'affiche l'interpréteur (booléens en Vrai/Faux).</summary>
        protected virtual string TexteDe(Expression e)
        {
            if (TypeDe(e) == "booleen") return "(" + E(e) + " ? \"Vrai\" : \"Faux\")";
            return P(e, 6);
        }

        /// <summary>Conversion d'une expression réelle en entier (troncature, comme l'interpréteur).</summary>
        protected virtual string VersEntier(string expr) => "(int) (" + expr + ")";

        protected virtual Rendu Appel(AppelExpr a)
        {
            if (RoutineNommee(a.Nom) != null)
                return new Rendu(Nom(a.Nom) + "(" + string.Join(", ", a.Arguments.Select(E)) + ")", 9);
            string predefini = FonctionPredefinie(NomCanonique(a.Nom), a.Arguments);
            if (predefini == null)
                throw new ErreurAnalyse(0, $"fonction « {a.Nom} » inconnue.");
            return new Rendu(predefini, 9);
        }

        /// <summary>Traduction d'une fonction prédéfinie du pseudo-code (null si inconnue).</summary>
        protected abstract string FonctionPredefinie(string nom, List<Expression> args);

        protected string Arg(List<Expression> args, int i) => i < args.Count ? E(args[i]) : "0";

        #endregion

        #region Instructions

        protected void Instr(Instruction i)
        {
            switch (i)
            {
                case Commentaire c: L(Commenter(c.Texte)); break;
                case Affectation a: Affecter(a.Cible, a.Valeur); break;
                case Ecriture e: Ecrire(Morceaux(e)); break;
                case Lecture l: foreach (var c in l.Cibles) Lire(c, TypeDe(c)); break;
                case Retour r: Retourner(r.Valeur); break;
                case AppelInstruction ap: AppelerProcedure(ap.Appel); break;
                case Si s: EcrireSi(s); break;
                case Pour p: EcrirePour(p); break;
                case TantQue t: EcrireTantQue(t); break;
                case Repeter rp: EcrireRepeter(rp); break;
                default: throw new NotSupportedException(i.GetType().Name);
            }
        }

        protected virtual string Commenter(string texte) => "// " + texte;

        /// <summary>Éléments à afficher ; un espace sépare deux valeurs calculées (même règle que l'interpréteur).</summary>
        protected List<Expression> Morceaux(Ecriture e)
        {
            var liste = new List<Expression>();
            bool precedentTexte = true;
            foreach (var el in e.Elements)
            {
                bool texte = el is Litteral l && l.Valeur is string;
                if (liste.Count > 0 && !texte && !precedentTexte) liste.Add(new Litteral { Valeur = " " });
                liste.Add(el);
                precedentTexte = texte;
            }
            return liste;
        }

        protected virtual void Affecter(Expression cible, Expression valeur)
        {
            string tc = TypeDe(cible), tv = TypeDe(valeur);
            string v = tc == "entier" && tv == "reel" ? VersEntier(E(valeur)) : E(valeur);
            L(E(cible) + " = " + v + ";");
        }

        protected abstract void Ecrire(List<Expression> morceaux);
        protected abstract void Lire(Expression cible, string type);

        protected virtual void Retourner(Expression valeur)
        {
            if (valeur == null) { L("return;"); return; }
            string v = E(valeur);
            if (Courante?.TypeRetour == "entier" && TypeDe(valeur) == "reel") v = VersEntier(v);
            L("return " + v + ";");
        }

        protected virtual void AppelerProcedure(AppelExpr appel) => L(E(appel) + ";");

        protected virtual void EcrireSi(Si s)
        {
            for (int b = 0; b < s.Branches.Count; b++)
            {
                L((b == 0 ? "if (" : "} else if (") + E(s.Branches[b].Key) + ") {");
                Bloc(s.Branches[b].Value);
            }
            if (s.Sinon != null)
            {
                L("} else {");
                Bloc(s.Sinon);
            }
            L("}");
        }

        protected virtual void EcrirePour(Pour p)
        {
            string v = Variable(p.Variable);
            double? pasConstant = p.Pas == null ? (p.Descendant ? -1 : 1) : AnalyseurPseudoCode.ValeurConstante(p.Pas);
            string pas;
            if (pasConstant == 1) pas = v + "++";
            else if (pasConstant == -1) pas = v + "--";
            else if (pasConstant < 0) pas = v + " -= " + (-pasConstant.Value).ToString(CultureInfo.InvariantCulture);
            else pas = v + " += " + E(p.Pas);
            // Pas calculé : le sens n'est connu qu'à l'exécution
            string condition = pasConstant.HasValue
                ? v + (pasConstant < 0 ? " >= " : " <= ") + E(p.Fin)
                : "(" + E(p.Pas) + " > 0 ? " + v + " <= " + E(p.Fin) + " : " + v + " >= " + E(p.Fin) + ")";
            L("for (" + v + " = " + E(p.Debut) + "; " + condition + "; " + pas + ") {");
            Bloc(p.Corps);
            L("}");
        }

        protected virtual void EcrireTantQue(TantQue t)
        {
            L("while (" + E(t.Condition) + ") {");
            Bloc(t.Corps);
            L("}");
        }

        protected virtual void EcrireRepeter(Repeter r)
        {
            L("do {");
            Bloc(r.Corps);
            L("} while (" + R(new UnaireExpr { Operateur = "NON", Operande = r.Condition }).Texte + ");");
        }

        /// <summary>Vrai si le bloc se termine forcément par un Retourne (pas besoin de return final).</summary>
        protected static bool TermineParRetour(List<Instruction> bloc)
        {
            if (bloc.Count == 0) return false;
            var derniere = bloc[bloc.Count - 1];
            if (derniere is Retour) return true;
            if (derniere is Si s && s.Sinon != null)
                return s.Branches.All(b => TermineParRetour(b.Value)) && TermineParRetour(s.Sinon);
            return false;
        }

        protected static bool EstModifiable(Expression e) => e is VariableExpr || e is IndexExpr || e is ChampExpr;

        #endregion

        #region Déclarations

        /// <summary>Dimension d'un tableau : la valeur si elle est constante, sinon une taille maximale.</summary>
        protected string Dimension(Expression e, out bool estimee)
        {
            double? v = AnalyseurPseudoCode.ValeurConstante(e);
            estimee = !v.HasValue;
            return v.HasValue ? ((int)v.Value).ToString(CultureInfo.InvariantCulture) : "1000";
        }

        protected string NoteDimensions(Declaration d)
        {
            var estimees = d.Dimensions.Where(x => !AnalyseurPseudoCode.ValeurConstante(x).HasValue).ToList();
            return estimees.Count == 0 ? "" : " " + Commenter("taille maximale : " + string.Join(", ", estimees.Select(E)) + " n'est connu qu'à l'exécution");
        }

        #endregion
    }
}

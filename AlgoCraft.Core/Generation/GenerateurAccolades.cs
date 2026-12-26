using System.Collections.Generic;
using System.Linq;
using AlgoCraft.Core.Semantique;
using AlgoCraft.Core.Syntaxe;

namespace AlgoCraft.Core.Generation
{
    /// <summary>
    /// Base des langages à accolades (Java, C#, JavaScript, C++ et C) : if / while / do…while / for,
    /// opérateurs && || !, priorités. Les différences (types, entrées-sorties, textes) sont des méthodes à redéfinir.
    /// </summary>
    public abstract class GenerateurAccolades : GenerateurCode
    {
        // ── À fournir par chaque langage ─────────────────────────────────────

        /// <summary>Instruction d'affichage d'une ligne (les espaces de Ecrire sont déjà insérés).</summary>
        protected abstract string Ecrire(List<Expression> morceaux);
        /// <summary>Instruction(s) de lecture d'une cible.</summary>
        protected abstract IEnumerable<string> Lire(Expression cible);
        /// <summary>Déclaration d'une variable avec sa valeur initiale (« int x = 0; »).</summary>
        protected abstract string Declarer(Symbole s, bool global);
        /// <summary>Instructions créant un tableau (allocation, et remplissage pour des structures).</summary>
        protected abstract IEnumerable<string> CreerTableau(Symbole s);
        protected abstract R Integree(AppelExpr a);
        /// <summary>Procédure « Pause » : affiche un message et attend la touche Entrée.</summary>
        protected abstract IEnumerable<string> Pause();
        protected const string MessagePause = "Pause : appuyez sur Entrée pour continuer…";
        protected abstract string Texte(Expression e);          // valeur → chaîne (pour la concaténation)
        protected abstract string CopieStructure(string expr);  // copie d'une structure (ou expr si copie automatique)
        /// <summary>Copie complète d'un tableau passé par valeur à une routine qui le modifie.
        /// Par défaut le tableau est partagé (C et C++ traitent ce cas dans la signature de la routine).</summary>
        protected virtual string CopieTableau(string expr, TypeAlgo t) => expr;

        /// <summary>Élément ajouté à une liste (argument k) : converti vers le type des cases.</summary>
        protected string ElementListe(AppelExpr a, int k) => Converti(a.Arguments[k], a.Arguments[0].Type.Element);

        protected virtual string Vrai => "true";
        protected virtual string Faux => "false";
        protected virtual string Egal(Expression g, Expression d) => EstChaine(g) ? ComparerChaines(g, d, "==") : $"{Par(Expr(g), P_ADD)} == {Par(Expr(d), P_ADD)}";
        protected virtual string ComparerChaines(Expression g, Expression d, string op) => $"{Par(Expr(g), P_ADD)} {op} {Par(Expr(d), P_ADD)}";
        protected virtual string DivisionReelle(Expression g, Expression d) =>
            EstEntier(g) && EstEntier(d) ? $"(double) {Par(Expr(g), P_UNAIRE)} / {Par(Expr(d), P_MUL + 1)}" : $"{Par(Expr(g), P_MUL)} / {Par(Expr(d), P_MUL + 1)}";
        protected virtual string DivisionEntiere(Expression g, Expression d) => $"{Par(Expr(g), P_MUL)} / {Par(Expr(d), P_MUL + 1)}";
        protected virtual string Reste(Expression g, Expression d) => $"{Par(Expr(g), P_MUL)} % {Par(Expr(d), P_MUL + 1)}";
        protected abstract string Puissance(Expression g, Expression d);
        protected virtual string Concatener(Expression g, Expression d) => $"{TexteOperande(g, P_ADD)} + {TexteOperande(d, P_ADD + 1)}";
        protected virtual string Index(IndexExpr ix) =>
            ix.Objet.Type.Genre == GenreType.Chaine
                ? CaractereDe(ix)
                : Par(Expr(ix.Objet), P_ATOME) + string.Concat(ix.Indices.Select(i => $"[{E(i)}]"));
        protected abstract string CaractereDe(IndexExpr ix);
        protected abstract string EnEntier(Expression reel);          // troncature réel → entier
        protected virtual string Affecter(Expression cible, Expression valeur) =>
            $"{E(cible)} = {(valeur is TableauExpr t ? NouveauTableau(t, cible.Type) : Converti(valeur, cible.Type))};";
        /// <summary>Tableau ou liste créé avec ses valeurs, à droite d'un « = » (« new int[] {1, 2, 3} »).</summary>
        protected abstract string NouveauTableau(TableauExpr t, TypeAlgo type);
        /// <summary>Valeurs entre accolades, converties vers le type des cases.</summary>
        protected string Accolades(TableauExpr t, TypeAlgo type) => EntreCrochets(t, "{", "}", e => Converti(e, type.Element));
        protected virtual string LitteralChaine(string s) => ChaineC(s);

        // ── Conversions ──────────────────────────────────────────────────────

        protected string TexteOperande(Expression e, int priorite) => EstChaine(e) ? Par(Expr(e), priorite) : Texte(e);

        protected virtual string Converti(Expression v, TypeAlgo cible, bool copier = true)
        {
            if (cible.Genre == GenreType.Entier && EstReel(v)) return EnEntier(v);
            if (cible.Genre == GenreType.Reel && v is Litteral l && l.Valeur is int n) return n + ".0";
            if (cible.Genre == GenreType.Chaine && !EstChaine(v)) return Texte(v);
            if (cible.EstStructure && copier && !(v is AppelExpr)) return CopieStructure(E(v));
            // Version 5 : t2 <- t1 copie le tableau (ou la liste), comme dans AlgoCraft
            if (cible.EstTableau && copier && v is VariableExpr) return CopieTableau(E(v), cible);
            return E(v);
        }

        protected string Argument(Routine r, int k, Expression arg)
        {
            var param = r.Parametres[k].Type;
            if (param.EstTableau) return TableauACopier(r, k) ? CopieTableau(E(arg), param) : E(arg);
            if (r.Parametres[k].ParReference) return ArgumentReference(arg);
            return Converti(arg, param, copier: ParametreModifie(r, k));
        }

        /// <summary>Argument d'un paramètre modifié par la procédure (« ref a » en C#, « &amp;a » en C…).</summary>
        protected virtual string ArgumentReference(Expression arg) => E(arg);

        /// <summary>Appel d'une procédure en instruction (Java et JavaScript récupèrent les paramètres modifiés).</summary>
        protected virtual IEnumerable<string> AppelProcedure(AppelExpr appel)
        {
            yield return E(appel) + ";";
        }

        /// <summary>Calcul entier vérifié : arrête le programme si le résultat ne tient pas dans un entier.
        /// null : le langage n'en a pas besoin (JavaScript ne déborde pas à 2 milliards).</summary>
        protected virtual string CalculVerifie(string operateur, Expression g, Expression d) => null;

        // Indices et conditions : un débordement y est presque impossible, on garde l'écriture simple
        private bool _sansVerification;

        private T SansVerification<T>(System.Func<T> f)
        {
            bool avant = _sansVerification; _sansVerification = true;
            try { return f(); } finally { _sansVerification = avant; }
        }

        private string Condition(Expression e) => SansVerification(() => E(e));

        // ── Instructions ─────────────────────────────────────────────────────

        protected void Corps(Bloc corps, IEnumerable<Symbole> declares)
        {
            var creations = PointsDeCreation(corps, declares);
            for (int k = 0; k < corps.Instructions.Count; k++)
            {
                if (creations.TryGetValue(k, out var liste))
                    foreach (var s in liste) foreach (var l in CreerTableau(s)) L(l);
                if (DejaDeclaree(corps.Instructions[k])) continue;   // valeur déjà donnée dans la déclaration
                CommentairesAvant(corps, corps.Instructions[k].Position.Ligne);
                Instruction(corps.Instructions[k]);
            }
            CommentairesFin(corps);
        }

        protected void Bloc(Bloc b) => Parcourir(b, Instruction);

        protected virtual void Instruction(Instruction i)
        {
            switch (i)
            {
                case Affectation a:
                    L(Affecter(a.Cible, a.Valeur));
                    break;
                case Ecriture e:
                    L(Ecrire(MorceauxEcriture(e)));
                    break;
                case Lecture l:
                    foreach (var c in l.Cibles) foreach (var x in Lire(c)) L(x);
                    break;
                case AppelInstruction ai when EstInstructionListeOuFichier(ai.Appel):
                    L(E(ai.Appel) + ";");
                    break;
                case AppelInstruction ai when ai.Appel.Integree != null:
                    // Procédures intégrées : Pause attend l'utilisateur ; le dessin est affiché en texte
                    if (ai.Appel.Integree.Nom == "Pause") foreach (var l in Pause()) L(l);
                    else L(LigneDessin(ai.Appel));
                    break;
                case AppelInstruction ai:
                    foreach (var l in AppelProcedure(ai.Appel)) L(l);
                    break;
                case Retour r:
                    L(r.Valeur == null ? RetourProcedure() : $"return {Converti(r.Valeur, RoutineCourante.TypeRetour)};");
                    break;
                case Si s:
                    for (int k = 0; k < s.Branches.Count; k++)
                    {
                        L($"{(k == 0 ? "if" : "} else if")} ({Condition(s.Branches[k].Condition)}) {{");
                        Indenter(() => Bloc(s.Branches[k].Bloc));
                    }
                    if (s.Sinon != null) { L("} else {"); Indenter(() => Bloc(s.Sinon)); }
                    L("}");
                    break;
                case Pour p:
                    L($"for ({SansVerification(() => EnTetePour(p))}) {{");
                    Indenter(() => Bloc(p.Corps));
                    L("}");
                    break;
                case TantQue t:
                    L($"while ({Condition(t.Condition)}) {{");
                    Indenter(() => Bloc(t.Corps));
                    L("}");
                    break;
                case Repeter r:
                    L("do {");
                    Indenter(() => Bloc(r.Corps));
                    L($"}} while ({SansVerification(() => Negation(r.Condition))});");
                    break;
                case Interruption it:
                    L(it.Continuer ? "continue;" : "break;");
                    break;
                case Bloc b:
                    Bloc(b);
                    break;
            }
        }

        /// <summary>« return; » dans une procédure (Java et JavaScript y renvoient les paramètres modifiés).</summary>
        protected virtual string RetourProcedure() => "return;";

        /// <summary>Déclaration d'une valeur calculée une fois avant une boucle (« int fin_i = n; »).</summary>
        protected virtual string DeclarerValeur(string nom, bool reel, string valeur) => $"{(reel ? "double" : "int")} {nom} = {valeur};";

        /// <summary>Borne ou pas de la boucle ; s'il peut changer pendant la boucle, il est d'abord rangé dans une variable.</summary>
        private R ValeurFixe(Pour p, Expression e, string role)
        {
            if (!ChangePendantBoucle(p, e)) return Expr(e);
            string nom = NomLibre($"{role}_{Nom(p.Compteur.Symbole)}");
            L(DeclarerValeur(nom, EstReel(e), E(e)));
            return new R(nom, P_ATOME);
        }

        private string EnTetePour(Pour p)
        {
            string i = E(p.Compteur);
            string debut = Converti(p.Debut, p.Compteur.Type);
            string fin = Par(ValeurFixe(p, p.Fin, "fin"), P_ADD);
            int sens = Sens(p);
            string pas = PasAbsolu(p);
            if (sens > 0)
                return $"{i} = {debut}; {i} <= {fin}; " + (pas == "1" ? $"{i}++" : $"{i} += {pas}");
            if (sens < 0)
                return $"{i} = {debut}; {i} >= {fin}; " + (pas == "1" ? $"{i}--" : $"{i} -= {pas}");
            var vp = ValeurFixe(p, p.Pas, "pas");
            string pe = Par(vp, P_CMP + 1);
            return $"{i} = {debut}; {pe} > 0 ? {i} <= {fin} : {i} >= {fin}; {i} += {Par(vp, P_ADD)}";
        }

        /// <summary>Condition contraire, écrite lisiblement : « x >= 10 » plutôt que « !(x < 10) ».</summary>
        protected string Negation(Expression c)
        {
            if (c is BinaireExpr b && !EstChaine(b.Gauche))
            {
                string inverse = b.Operateur switch { "<" => ">=", ">" => "<=", "<=" => ">", ">=" => "<", "=" => "!=", "<>" => "==", _ => null };
                if (inverse != null) return $"{Par(Expr(b.Gauche), P_ADD)} {inverse} {Par(Expr(b.Droite), P_ADD)}";
            }
            var r = Expr(c);
            return r.P >= P_UNAIRE ? "!" + r.T : $"!({r.T})";
        }

        // ── Expressions ──────────────────────────────────────────────────────

        protected override R Expr(Expression e)
        {
            switch (e)
            {
                case Litteral l:
                    return l.Valeur switch
                    {
                        bool b => new R(b ? Vrai : Faux, P_ATOME),
                        string s => new R(LitteralChaine(s), P_ATOME),
                        double d => new R(LitteralReel(l), d < 0 ? P_UNAIRE : P_ATOME),
                        int n => new R(n.ToString(), n < 0 ? P_UNAIRE : P_ATOME),
                        _ => new R("null", P_ATOME)
                    };
                case VariableExpr v:
                    return new R(Nom(v.Symbole), P_ATOME);
                case IndexExpr ix:
                    return new R(SansVerification(() => Index(ix)), P_ATOME);
                case ChampExpr c:
                    return new R($"{Par(Expr(c.Objet), P_ATOME)}.{NomChamp(c.Objet.Type.Structure, c.IndexChamp)}", P_ATOME);
                case AppelExpr a:
                    return a.Routine != null
                        ? new R($"{Nom(a.Routine)}({string.Join(", ", a.Arguments.Select((x, k) => Argument(a.Routine, k, x)))})", P_ATOME)
                        : Integree(a);
                case UnaireExpr u:
                    return u.Operateur == "non"
                        ? new R("!" + Par(Expr(u.Operande), P_UNAIRE), P_UNAIRE)
                        : new R("-" + Par(Expr(u.Operande), P_UNAIRE), P_UNAIRE);
                case BinaireExpr b:
                    return Binaire(b);
            }
            return new R("null", P_ATOME);
        }

        private R Binaire(BinaireExpr b)
        {
            string G(int p) => Par(Expr(b.Gauche), p);
            string D(int p) => Par(Expr(b.Droite), p);
            if (b.Operateur is "+" or "-" or "*" && !_sansVerification && PeutDeborder(b)
                && CalculVerifie(b.Operateur, b.Gauche, b.Droite) is string verifie) return new R(verifie, P_ATOME);
            switch (b.Operateur)
            {
                // ET à l'intérieur d'un OU est mis entre parenthèses, pour la lisibilité
                case "ou": return new R($"{G(P_ET + 1)} || {D(P_ET + 1)}", P_OU);
                case "et": return new R($"{G(P_ET)} && {D(P_ET + 1)}", P_ET);
                case "=": return new R(Egal(b.Gauche, b.Droite), P_CMP);
                case "<>":
                    if (EstChaine(b.Gauche)) return new R(ComparerChaines(b.Gauche, b.Droite, "!="), P_CMP);
                    return new R($"{G(P_ADD)} != {D(P_ADD)}", P_CMP);
                case "<": case ">": case "<=": case ">=":
                    if (EstChaine(b.Gauche)) return new R(ComparerChaines(b.Gauche, b.Droite, b.Operateur), P_CMP);
                    return new R($"{G(P_ADD)} {b.Operateur} {D(P_ADD)}", P_CMP);
                case "+": case "-": return new R($"{G(P_ADD)} {b.Operateur} {D(P_ADD + 1)}", P_ADD);
                case "*": return new R($"{G(P_MUL)} * {D(P_MUL + 1)}", P_MUL);
                case "/": return new R(DivisionReelle(b.Gauche, b.Droite), P_MUL);
                case "div": return new R(DivisionEntiere(b.Gauche, b.Droite), P_MUL);
                case "mod": return new R(Reste(b.Gauche, b.Droite), P_MUL);
                case "^": return new R(Puissance(b.Gauche, b.Droite), P_ATOME);
                case "&": return new R(Concatener(b.Gauche, b.Droite), P_ADD);
            }
            return new R("null", P_ATOME);
        }

        /// <summary>Maximum / Minimum à plus de deux arguments : appels imbriqués.</summary>
        protected static string Imbriquer(string fonction, List<string> args)
        {
            string r = args[0];
            for (int k = 1; k < args.Count; k++) r = $"{fonction}({r}, {args[k]})";
            return r;
        }
    }
}

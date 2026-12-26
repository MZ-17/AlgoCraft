using System.Collections.Generic;
using System.Linq;
using AlgoCraft.Core.Semantique;
using AlgoCraft.Core.Syntaxe;

namespace AlgoCraft.Core.Generation
{
    /// <summary>Traduction vers Python 3 : le programme principal est écrit au niveau du module.</summary>
    public sealed class GenerateurPython : GenerateurCode
    {
        public override string Langage => "Python";
        public override string Extension => ".py";
        protected override string MarqueCommentaire => "#";

        private static readonly HashSet<string> _reserves = new HashSet<string>
        {
            "False", "None", "True", "and", "as", "assert", "async", "await", "break", "class", "continue", "def", "del",
            "elif", "else", "except", "finally", "for", "from", "global", "if", "import", "in", "is", "lambda", "nonlocal",
            "not", "or", "pass", "raise", "return", "try", "while", "with", "yield", "match", "case",
            "print", "input", "int", "float", "str", "bool", "len", "max", "min", "abs", "range", "list", "math", "random", "copy", "sys",
            "round", "type", "sum", "id", "object", "self"
        };
        protected override ISet<string> MotsReserves => _reserves;
        protected override ISet<string> NomsAides => new HashSet<string> { "texte", "div", "mod", "arrondi", "lire_booleen", "_", "lire_fichier", "ecrire_fichier", "os" };

        protected override void GenererProgramme()
        {
            string corps = Capturer(GenererCorps);

            L("# " + EnTete);
            var imports = new List<string>();
            if (Aides.Contains("math")) imports.Add("import math");
            if (Aides.Contains("random")) imports.Add("import random");
            if (Aides.Contains("copy")) imports.Add("import copy");
            if (Aides.Contains("os")) imports.Add("import os");
            bool recursif = EstRecursif(Prog);
            if (recursif) imports.Add("import sys");
            foreach (var i in imports) L(i);
            if (imports.Count > 0) L();
            if (recursif)
            {
                L("sys.setrecursionlimit(5000)  # Python s'arrête à 1000 appels imbriqués par défaut, AlgoCraft en permet 2000");
                L();
            }

            if (Aides.Contains("texte"))
            {
                L();
                L("def texte(v):");
                Indenter(() =>
                {
                    L("\"\"\"Affiche une valeur comme AlgoCraft : Vrai/Faux, réels sans zéros inutiles.\"\"\"");
                    L("if isinstance(v, bool):");
                    Indenter(() => L("return \"Vrai\" if v else \"Faux\""));
                    L("if isinstance(v, float):");
                    Indenter(() =>
                    {
                        L("s = f\"{round(v, 10):.10f}\".rstrip(\"0\").rstrip(\".\")");
                        L("return \"0\" if s == \"-0\" else s");
                    });
                    L("return str(v)");
                });
            }
            if (Aides.Contains("div"))
            {
                L(); L();
                L("def div(a, b):");
                Indenter(() =>
                {
                    L("\"\"\"Division entière qui tronque vers zéro (comme en algorithmique et en C).\"\"\"");
                    L("q = abs(a) // abs(b)");
                    L("return q if (a >= 0) == (b >= 0) else -q");
                });
            }
            if (Aides.Contains("mod"))
            {
                L(); L();
                L("def mod(a, b):");
                Indenter(() =>
                {
                    L("\"\"\"Reste de la division, du signe de a (comme en algorithmique et en C).\"\"\"");
                    L("r = math.fmod(a, b)");
                    L("return int(r) if isinstance(a, int) and isinstance(b, int) else r");
                });
            }
            if (Aides.Contains("arrondi"))
            {
                L(); L();
                L("def arrondi(x, decimales=None):");
                Indenter(() =>
                {
                    L("\"\"\"Arrondi au plus proche, 0.5 étant arrondi en s'éloignant de zéro.\"\"\"");
                    L("if decimales is None:");
                    Indenter(() => L("return int(math.copysign(math.floor(abs(x) + 0.5), x))"));
                    L("f = 10 ** decimales");
                    L("return math.copysign(math.floor(abs(x) * f + 0.5), x) / f");
                });
            }
            if (Aides.Contains("lire_booleen"))
            {
                L(); L();
                L("def lire_booleen():");
                Indenter(() => L("return input().strip().lower() in (\"vrai\", \"true\", \"1\", \"oui\", \"v\")"));
            }
            if (Aides.Contains("fichiers"))
            {
                // Version 5 : fichiers texte (UTF-8), relatifs au dossier où le programme est lancé
                L();
                L("def lire_fichier(nom):");
                Indenter(() => { L("with open(nom, encoding=\"utf-8\") as f:"); Indenter(() => L("return f.read().replace(\"\\r\\n\", \"\\n\")")); });
                L();
                L("def ecrire_fichier(nom, texte, ajouter=False):");
                Indenter(() => { L("with open(nom, \"a\" if ajouter else \"w\", encoding=\"utf-8\", newline=\"\\n\") as f:"); Indenter(() => L("f.write(texte + (\"\\n\" if ajouter else \"\"))")); });
            }
            if (Biblio.Count > 0) { L(); EcrireBibliotheque(Bibliotheque.Langue.Python); }
            if (Aides.Count(a => a is "texte" or "div" or "mod" or "arrondi" or "lire_booleen" or "fichiers") > 0 || Biblio.Count > 0) { L(); L(); }
            Brut(corps);
        }

        private void GenererCorps()
        {
            foreach (var s in Prog.Structures)
            {
                L($"class {Nom(s)}:");
                Indenter(() =>
                {
                    L("def __init__(self):");
                    Indenter(() =>
                    {
                        for (int k = 0; k < s.Champs.Count; k++) L($"self.{NomChamp(s, k)} = {ValeurDefaut(s.Champs[k].Type)}");
                        if (s.Champs.Count == 0) L("pass");
                    });
                });
                L(); L();
            }

            foreach (var c in Prog.Constantes) L($"{Nom(c.Symbole)} = {E(c.Valeur)}");
            if (Prog.Constantes.Count > 0) L();

            foreach (var r in Prog.Routines) { GenererRoutine(r); L(); L(); }

            RoutineCourante = null;
            if (Prog.Globales.Count > 0)
            {
                L("# Variables");
                foreach (var s in Prog.Globales.Where(s => !TailleVariable(s))) L($"{Nom(s)} = {ValeurInitiale(s)}");
                L();
            }
            GenererCorpsPrincipal(Prog.Corps, Prog.Globales);
        }

        private void GenererCorpsPrincipal(Bloc corps, IEnumerable<Symbole> declares)
        {
            var creations = PointsDeCreation(corps, declares);
            if (corps.Instructions.All(DejaDeclaree)) { CommentairesFin(corps); L("pass"); return; }
            for (int k = 0; k < corps.Instructions.Count; k++)
            {
                if (creations.TryGetValue(k, out var liste))
                    foreach (var s in liste) L($"{Nom(s)} = {ValeurInitiale(s)}");
                if (DejaDeclaree(corps.Instructions[k])) continue;   // valeur déjà donnée dans la déclaration
                CommentairesAvant(corps, corps.Instructions[k].Position.Ligne);
                Instruction(corps.Instructions[k]);
            }
            CommentairesFin(corps);
        }

        private void GenererRoutine(Routine r)
        {
            RoutineCourante = r;
            string parametres = string.Join(", ", r.Parametres.Select(p => $"{Nom(p.Symbole)}: {Indication(p.Type)}"));
            string retour = r.EstFonction ? $" -> {Indication(r.TypeRetour)}" : "";
            var refs = ParametresReference(r);
            if (refs.Count > 0) retour = refs.Count == 1 ? $" -> {Indication(refs[0].Type)}" : $" -> tuple";
            L($"def {Nom(r)}({parametres}){retour}:");
            Indenter(() =>
            {
                if (refs.Count > 0)
                    L($"# Paramètre{(refs.Count > 1 ? "s" : "")} modifié{(refs.Count > 1 ? "s" : "")} : {string.Join(", ", refs.Select(x => Nom(x.Symbole)))} (nouvelle valeur renvoyée à l'appelant)");
                if (r.GlobalesModifiees.Count > 0)
                    L("global " + string.Join(", ", r.GlobalesModifiees.OrderBy(s => s.Index).Select(Nom)));
                var locales = r.Symboles.Where(s => s.Genre == GenreSymbole.Locale).ToList();
                foreach (var s in locales.Where(s => !TailleVariable(s))) L($"{Nom(s)} = {ValeurInitiale(s)}");
                GenererCorpsPrincipal(r.Corps, locales);
                if (refs.Count > 0 && !AnalyseurSemantique.TerminePartout(r.Corps)) L(RetourReferences(r));
            });
            RoutineCourante = null;
        }

        private string Indication(TypeAlgo t) => t.Genre switch
        {
            GenreType.Entier => "int",
            GenreType.Reel => "float",
            GenreType.Chaine => "str",
            GenreType.Booleen => "bool",
            GenreType.Tableau => "list",
            GenreType.Structure => Nom(t.Structure),
            _ => "object"
        };

        private string ValeurDefaut(TypeAlgo t) => t.Genre switch
        {
            GenreType.Entier => "0",
            GenreType.Reel => "0.0",
            GenreType.Chaine => "\"\"",
            GenreType.Booleen => "False",
            GenreType.Structure => Nom(t.Structure) + "()",
            _ => "None"
        };

        private string ValeursTableau(TableauExpr t, TypeAlgo type) => EntreCrochets(t, "[", "]", e => Converti(e, type.Element));

        private string ValeurInitiale(Symbole s)
        {
            if (ValeurDeclaree(s) is Expression v) return v is TableauExpr t ? ValeursTableau(t, s.Type) : Converti(v, s.Type);
            if (!s.Type.EstTableau) return ValeurDefaut(s.Type);
            if (s.Type.EstListe) return "[]";   // liste : vide au départ
            var dims = s.Type.Dimensions.Select(d => Par(Expr(d), P_MUL + 1)).ToList();
            string elem = ValeurDefaut(s.Type.Element);
            bool objet = s.Type.Element.EstStructure;
            // Dernière dimension : [0] * n (ou une liste de nouveaux objets pour des structures)
            string r = objet ? $"[{elem} for _ in range({E(s.Type.Dimensions[^1])})]" : $"[{elem}] * {dims[^1]}";
            for (int d = dims.Count - 2; d >= 0; d--) r = $"[{r} for _ in range({E(s.Type.Dimensions[d])})]";
            return r;
        }

        // ── Instructions ─────────────────────────────────────────────────────

        private void Bloc(Bloc b)
        {
            if (b.Instructions.Count == 0) { CommentairesFin(b); L("pass"); return; }
            Parcourir(b, Instruction);
        }

        private void Instruction(Instruction i)
        {
            switch (i)
            {
                case Affectation a when a.Valeur is TableauExpr valeurs:
                    L($"{E(a.Cible)} = {ValeursTableau(valeurs, a.Cible.Type)}");
                    break;

                case Affectation a:
                    L($"{E(a.Cible)} = {Converti(a.Valeur, a.Cible.Type)}");
                    break;

                case Ecriture e:
                {
                    var morceaux = MorceauxEcriture(e).Select(Affichable).ToList();
                    if (morceaux.Count == 0) L("print()");
                    else if (morceaux.Count == 1) L($"print({morceaux[0]})");
                    else L($"print({string.Join(", ", morceaux)}, sep=\"\")");
                    break;
                }

                case Lecture l:
                    foreach (var c in l.Cibles)
                    {
                        string lu = c.Type.Genre switch
                        {
                            GenreType.Entier => "int(input())",
                            GenreType.Reel => "float(input())",
                            GenreType.Booleen => Aide("lire_booleen") + "()",
                            _ => "input()"
                        };
                        L($"{E(c)} = {lu}");
                    }
                    break;

                case AppelInstruction ai when EstInstructionListeOuFichier(ai.Appel):
                    L(E(ai.Appel));
                    break;

                case AppelInstruction ai when ai.Appel.Integree != null:
                    if (ai.Appel.Integree.Nom == "Pause") L("input(\"Pause : appuyez sur Entrée pour continuer…\")");
                    else L("pass  " + LigneDessin(ai.Appel));
                    break;

                case AppelInstruction ai:
                {
                    var refs = ParametresReference(ai.Appel.Routine);
                    if (refs.Count == 0) { L(E(ai.Appel)); break; }
                    var cibles = ai.Appel.Routine.Parametres.Select((p, k) => (p, k)).Where(x => EstRendu(x.p)).Select(x => E(ai.Appel.Arguments[x.k]));
                    L($"{string.Join(", ", cibles)} = {E(ai.Appel)}");
                    break;
                }

                case Retour r:
                    L(r.Valeur == null ? (ParametresReference(RoutineCourante).Count > 0 ? RetourReferences(RoutineCourante) : "return")
                                       : "return " + Converti(r.Valeur, RoutineCourante.TypeRetour));
                    break;

                case Si s:
                    for (int k = 0; k < s.Branches.Count; k++)
                    {
                        L($"{(k == 0 ? "if" : "elif")} {E(s.Branches[k].Condition)}:");
                        Indenter(() => Bloc(s.Branches[k].Bloc));
                    }
                    if (s.Sinon != null) { L("else:"); Indenter(() => Bloc(s.Sinon)); }
                    break;

                case Pour p:
                    Pour(p);
                    break;

                case TantQue t:
                    L($"while {E(t.Condition)}:");
                    Indenter(() => Bloc(t.Corps));
                    break;

                case Repeter r:
                    L("while True:");
                    // « Continuer » dans un Répéter mène au test du « Jusqu'à » : on le recopie avant le continue
                    _avantContinuer[r] = () => { L($"if {E(r.Condition)}:"); Indenter(() => L("break")); };
                    Indenter(() =>
                    {
                        Parcourir(r.Corps, Instruction);
                        L($"if {E(r.Condition)}:");
                        Indenter(() => L("break"));
                    });
                    break;

                case Interruption it:
                    if (it.Continuer && it.Boucle != null && _avantContinuer.TryGetValue(it.Boucle, out var avant)) avant();
                    L(it.Continuer ? "continue" : "break");
                    break;

                case Bloc b:
                    Bloc(b);
                    break;
            }
        }

        private void Pour(Pour p)
        {
            string i = E(p.Compteur);
            int sens = Sens(p);
            string pas = PasAbsolu(p);
            bool entier = p.Compteur.Type.Genre == GenreType.Entier && EstEntier(p.Debut) && EstEntier(p.Fin) && (p.Pas == null || EstEntier(p.Pas));

            var corpsRoutine = RoutineCourante?.Corps ?? Prog.Corps;
            bool valeurApresBoucle = p.Compteur.Symbole.Genre == GenreSymbole.Globale && RoutineCourante == null
                ? CompteurUtiliseAilleurs(Prog.Corps, p.Compteur.Symbole) || Prog.Routines.Any(r => GlobalesUtilisees(r).Contains(p.Compteur.Symbole))
                : CompteurUtiliseAilleurs(corpsRoutine, p.Compteur.Symbole);
            if (entier && sens != 0 && !CompteurModifie(p) && !valeurApresBoucle)
            {
                string fin = sens > 0 ? BornePlus(p.Fin, 1) : BornePlus(p.Fin, -1);
                string range = sens > 0
                    ? (pas == "1" ? $"range({E(p.Debut)}, {fin})" : $"range({E(p.Debut)}, {fin}, {pas})")
                    : $"range({E(p.Debut)}, {fin}, -{pas})";
                L($"for {i} in {range}:");
                Indenter(() => Bloc(p.Corps));
                return;
            }

            // Forme générale : compteur réel, pas calculé, ou compteur modifié dans la boucle
            // Une borne ou un pas qui peut changer pendant la boucle est calculé une seule fois, avant
            string Fixe(Expression e, string role)
            {
                if (!ChangePendantBoucle(p, e)) return Par(Expr(e), P_ADD);
                string nom = NomLibre($"{role}_{Nom(p.Compteur.Symbole)}");
                L($"{nom} = {E(e)}");
                return nom;
            }
            string finFixe = Fixe(p.Fin, "fin"), pasFixe = sens == 0 ? Fixe(p.Pas, "pas") : null;
            L($"{i} = {E(p.Debut)}");
            string test = sens > 0 ? $"{i} <= {finFixe}"
                        : sens < 0 ? $"{i} >= {finFixe}"
                        : $"({i} <= {finFixe}) if {pasFixe} > 0 else ({i} >= {finFixe})";
            L($"while {test}:");
            string increment = p.Pas == null ? (sens > 0 ? $"{i} += 1" : $"{i} -= 1")
                             : p.Pas is Litteral ? (sens > 0 ? $"{i} += {pas}" : $"{i} -= {pas}")
                             : $"{i} += {pasFixe}";
            // « Continuer » dans cette forme de boucle doit d'abord faire avancer le compteur
            _avantContinuer[p] = () => L(increment);
            Indenter(() =>
            {
                Parcourir(p.Corps, Instruction);
                L(increment);
            });
        }

        /// <summary>Boucles traduites en « while » : ce qu'il faut écrire juste avant un « continue » (avancer le compteur, tester le Jusqu'à).</summary>
        private readonly Dictionary<Instruction, System.Action> _avantContinuer = new Dictionary<Instruction, System.Action>(System.Collections.Generic.ReferenceEqualityComparer.Instance);

        /// <summary>fin + 1 écrit simplement : « n - 1 » + 1 → « n », 10 + 1 → « 11 ».</summary>
        private string BornePlus(Expression fin, int delta)
        {
            if (fin is Litteral l && l.Valeur is int v) return (v + delta).ToString();
            if (fin is BinaireExpr b && b.Droite is Litteral ld && ld.Valeur is int k)
            {
                int net = b.Operateur == "-" ? -k + delta : b.Operateur == "+" ? k + delta : int.MinValue;
                if (net != int.MinValue)
                {
                    string g = Par(Expr(b.Gauche), P_ADD);
                    return net == 0 ? g : net > 0 ? $"{g} + {net}" : $"{g} - {-net}";
                }
            }
            return delta > 0 ? $"{Par(Expr(fin), P_ADD)} + 1" : $"{Par(Expr(fin), P_ADD)} - 1";
        }

        // ── Expressions ──────────────────────────────────────────────────────

        private string Aide(string nom) { Aides.Add(nom); if (nom is "mod" or "arrondi") Aides.Add("math"); return nom; }

        private string Affichable(Expression e)
        {
            if (EstReel(e) || EstBooleen(e)) return $"{Aide("texte")}({E(e)})";
            return E(e);
        }

        /// <summary>Valeur convertie vers le type de sa destination (troncature des réels, texte…).</summary>
        private string Converti(Expression v, TypeAlgo cible, bool copier = true)
        {
            if (cible.Genre == GenreType.Entier && EstReel(v)) return $"int({E(v)})";
            if (cible.Genre == GenreType.Reel && v is Litteral l && l.Valeur is int n) return n + ".0";
            if (cible.Genre == GenreType.Chaine && EstEntier(v)) return $"str({E(v)})";
            if (cible.Genre == GenreType.Chaine && !EstChaine(v)) return $"{Aide("texte")}({E(v)})";
            // Structures et tableaux sont copiés entièrement (structures imbriquées comprises), comme dans AlgoCraft
            if ((cible.EstStructure || cible.EstTableau) && copier && !(v is AppelExpr)) { Aides.Add("copy"); return $"copy.deepcopy({E(v)})"; }
            return E(v);
        }

        protected override R Expr(Expression e)
        {
            switch (e)
            {
                case Litteral l:
                    return l.Valeur switch
                    {
                        bool b => new R(b ? "True" : "False", P_ATOME),
                        string s => new R(ChaineC(s), P_ATOME),
                        double => new R(LitteralReel(l), (double)l.Valeur < 0 ? P_UNAIRE : P_ATOME),
                        int n => new R(n.ToString(), n < 0 ? P_UNAIRE : P_ATOME),
                        _ => new R("None", P_ATOME)
                    };
                case VariableExpr v:
                    return new R(Nom(v.Symbole), P_ATOME);
                case IndexExpr ix:
                    return new R(Par(Expr(ix.Objet), P_ATOME) + string.Concat(ix.Indices.Select(i => $"[{E(i)}]")), P_ATOME);
                case ChampExpr c:
                    return new R($"{Par(Expr(c.Objet), P_ATOME)}.{NomChamp(c.Objet.Type.Structure, c.IndexChamp)}", P_ATOME);
                case AppelExpr a:
                    return a.Routine != null
                        ? new R($"{Nom(a.Routine)}({string.Join(", ", a.Arguments.Select((x, k) => Argument(a.Routine, k, x)))})", P_ATOME)
                        : Integree(a);
                case UnaireExpr u:
                    return u.Operateur == "non"
                        ? new R("not " + Par(Expr(u.Operande), P_NON), P_NON)
                        : new R("-" + Par(Expr(u.Operande), P_UNAIRE), P_UNAIRE);
                case BinaireExpr b:
                    return Binaire(b);
            }
            return new R("None", P_ATOME);
        }

        private string RetourReferences(Routine r) => "return " + string.Join(", ", ParametresReference(r).Select(p => Nom(p.Symbole)));

        private string Argument(Routine r, int k, Expression arg)
        {
            var param = r.Parametres[k].Type;
            if (param.EstTableau && TableauACopier(r, k)) { Aides.Add("copy"); return $"copy.deepcopy({E(arg)})"; }   // passage par valeur
            if (param.EstTableau || r.Parametres[k].ParReference) return E(arg);
            // Une structure est passée par valeur : on n'en fait une copie que si la routine la modifie
            return Converti(arg, param, copier: ParametreModifie(r, k));
        }

        private R Binaire(BinaireExpr b)
        {
            string G(int p) => Par(Expr(b.Gauche), p);
            string D(int p) => Par(Expr(b.Droite), p);
            switch (b.Operateur)
            {
                case "ou": return new R($"{G(P_OU)} or {D(P_OU + 1)}", P_OU);
                case "et": return new R($"{G(P_ET)} and {D(P_ET + 1)}", P_ET);
                case "=": return new R($"{G(P_ADD)} == {D(P_ADD)}", P_CMP);
                case "<>": return new R($"{G(P_ADD)} != {D(P_ADD)}", P_CMP);
                case "<": case ">": case "<=": case ">=": return new R($"{G(P_ADD)} {b.Operateur} {D(P_ADD)}", P_CMP);
                case "+": case "-": return new R($"{G(P_ADD)} {b.Operateur} {D(P_ADD + 1)}", P_ADD);
                case "*": case "/": return new R($"{G(P_MUL)} {b.Operateur} {D(P_MUL + 1)}", P_MUL);
                case "div": return new R($"{Aide("div")}({E(b.Gauche)}, {E(b.Droite)})", P_ATOME);
                case "mod": return new R($"{Aide("mod")}({E(b.Gauche)}, {E(b.Droite)})", P_ATOME);
                case "^": return new R($"{G(P_ATOME)} ** {D(P_UNAIRE)}", P_PUIS);
                case "&":
                {
                    string g = EstChaine(b.Gauche) ? G(P_ADD) : $"{Aide("texte")}({E(b.Gauche)})";
                    string d = EstChaine(b.Droite) ? D(P_ADD + 1) : $"{Aide("texte")}({E(b.Droite)})";
                    return new R($"{g} + {d}", P_ADD);
                }
            }
            return new R("None", P_ATOME);
        }

        /// <summary>Élément ajouté à une liste : converti vers le type de ses cases (et copié si c'est une structure).</summary>
        private string ElementListe(AppelExpr a, int k) => Converti(a.Arguments[k], a.Arguments[0].Type.Element);

        private R Integree(AppelExpr a)
        {
            var x = a.Arguments.Select(E).ToList();
            if (Bibliotheque.Fonctions.Contains(a.Integree.Nom)) { Aides.Add("math"); return new R(Bibliotheque.Appel(Bibliotheque.Langue.Python, a, x, Biblio), P_ATOME); }
            string M(string f) { Aides.Add("math"); return $"math.{f}({x[0]})"; }
            switch (a.Integree.Nom)
            {
                case "Racine": return new R(M("sqrt"), P_ATOME);
                case "Absolu": return new R($"abs({x[0]})", P_ATOME);
                case "Puissance": return new R($"{Par(Expr(a.Arguments[0]), P_ATOME)} ** {Par(Expr(a.Arguments[1]), P_UNAIRE)}", P_PUIS);
                case "Maximum": return new R($"max({string.Join(", ", x)})", P_ATOME);
                case "Minimum": return new R($"min({string.Join(", ", x)})", P_ATOME);
                case "Arrondi": return new R($"{Aide("arrondi")}({string.Join(", ", x)})", P_ATOME);
                case "Ent": Aides.Add("math"); return new R($"math.floor({x[0]})", P_ATOME);
                case "Cos": return new R(M("cos"), P_ATOME);
                case "Sin": return new R(M("sin"), P_ATOME);
                case "Tan": return new R(M("tan"), P_ATOME);
                case "Logarithme": return new R(M("log"), P_ATOME);
                case "Log10": return new R(M("log10"), P_ATOME);
                case "Exponentielle": return new R(M("exp"), P_ATOME);
                case "Modulo": return new R($"{Aide("mod")}({x[0]}, {x[1]})", P_ATOME);
                case "Alea":
                    Aides.Add("random");
                    return new R(x.Count == 0 ? "random.random()" : $"random.randrange({x[0]})", P_ATOME);
                case "AleaEntre": Aides.Add("random"); return new R($"random.randint({x[0]}, {x[1]})", P_ATOME);
                case "Longueur": return new R($"len({x[0]})", P_ATOME);
                case "Majuscule": return new R($"{Par(Expr(a.Arguments[0]), P_ATOME)}.upper()", P_ATOME);
                case "Minuscule": return new R($"{Par(Expr(a.Arguments[0]), P_ATOME)}.lower()", P_ATOME);
                case "SousChaine":
                    return new R($"{Par(Expr(a.Arguments[0]), P_ATOME)}[{x[1]}:{Par(Expr(a.Arguments[1]), P_ADD)} + {Par(Expr(a.Arguments[2]), P_ADD + 1)}]", P_ATOME);
                case "EnEntier": return new R($"int({x[0]})", P_ATOME);
                case "EnReel": return new R(EstChaine(a.Arguments[0]) ? $"float({Par(Expr(a.Arguments[0]), P_ATOME)}.replace(\",\", \".\"))" : $"float({x[0]})", P_ATOME);
                case "EnChaine": return new R(EstChaine(a.Arguments[0]) ? x[0] : EstEntier(a.Arguments[0]) ? $"str({x[0]})" : $"{Aide("texte")}({x[0]})", P_ATOME);
                case "Plafond": return new R(M("ceil"), P_ATOME);
                case "Acos": return new R(M("acos"), P_ATOME);
                case "Asin": return new R(M("asin"), P_ATOME);
                case "Atan": return new R(M("atan"), P_ATOME);
                case "Signe": return new R($"(({x[0]}) > 0) - (({x[0]}) < 0)", P_ADD);
                case "EstPair": return new R($"{Par(Expr(a.Arguments[0]), P_MUL)} % 2 == 0", P_CMP);
                case "EstImpair": return new R($"{Par(Expr(a.Arguments[0]), P_MUL)} % 2 != 0", P_CMP);
                case "Pi": Aides.Add("math"); return new R("math.pi", P_ATOME);
                case "Position": return new R($"{Par(Expr(a.Arguments[0]), P_ATOME)}.find({x[1]})", P_ATOME);
                case "Contient": return new R($"{Par(Expr(a.Arguments[1]), P_ADD)} in {Par(Expr(a.Arguments[0]), P_ADD)}", P_CMP);
                case "Remplacer": return new R($"{Par(Expr(a.Arguments[0]), P_ATOME)}.replace({x[1]}, {x[2]})", P_ATOME);
                case "Inverser": return new R($"{Par(Expr(a.Arguments[0]), P_ATOME)}[::-1]", P_ATOME);
                case "SansEspaces": return new R($"{Par(Expr(a.Arguments[0]), P_ATOME)}.strip()", P_ATOME);
                case "CodeCar": return new R($"ord({Par(Expr(a.Arguments[0]), P_ATOME)}[0])", P_ATOME);
                case "Car": return new R($"chr({x[0]})", P_ATOME);
                // ── Version 5 : listes, piles, files ──
                case "Ajouter": case "Empiler": case "Enfiler": return new R($"{x[0]}.append({ElementListe(a, 1)})", P_ATOME);
                case "Inserer": return new R($"{x[0]}.insert({x[1]}, {ElementListe(a, 2)})", P_ATOME);
                case "Supprimer": return new R($"{x[0]}.pop({x[1]})", P_ATOME);
                case "Vider": return new R($"{x[0]}.clear()", P_ATOME);
                case "Depiler": return new R($"{x[0]}.pop()", P_ATOME);
                case "Sommet": return new R($"{x[0]}[-1]", P_ATOME);
                case "Defiler": return new R($"{x[0]}.pop(0)", P_ATOME);
                case "Tete": return new R($"{x[0]}[0]", P_ATOME);
                case "EstVide": return new R($"len({x[0]}) == 0", P_CMP);
                case "IndiceDe": return new R($"({x[0]}.index({x[1]}) if {x[1]} in {x[0]} else -1)", P_ATOME);
                // ── Version 5 : fichiers texte ──
                case "LireFichier": Aides.Add("fichiers"); return new R($"lire_fichier({x[0]})", P_ATOME);
                case "LignesFichier": Aides.Add("fichiers"); return new R($"lire_fichier({x[0]}).splitlines()", P_ATOME);
                case "EcrireFichier": Aides.Add("fichiers"); return new R($"ecrire_fichier({x[0]}, {Converti(a.Arguments[1], TypeAlgo.Chaine)})", P_ATOME);
                case "AjouterFichier": Aides.Add("fichiers"); return new R($"ecrire_fichier({x[0]}, {Converti(a.Arguments[1], TypeAlgo.Chaine)}, True)", P_ATOME);
                case "FichierExiste": Aides.Add("os"); return new R($"os.path.isfile({x[0]})", P_ATOME);
            }
            return new R($"{a.Integree.Nom}({string.Join(", ", x)})", P_ATOME);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using AlgoCraft.Core.Diagnostics;
using AlgoCraft.Core.Lexique;
using AlgoCraft.Core.Syntaxe;

namespace AlgoCraft.Core.Semantique
{
    /// <summary>
    /// Vérifie le sens du programme et complète l'arbre : chaque nom est relié à sa déclaration,
    /// chaque expression reçoit un type, chaque appel est relié à sa routine. Collecte toutes les erreurs
    /// (pas seulement la première) avec ligne, colonne et explication.
    /// Règles principales : toute variable est déclarée (sauf le compteur d'un Pour, déclaré automatiquement
    /// en entier), les routines voient leurs paramètres, leurs variables locales et les variables globales.
    /// </summary>
    public sealed class AnalyseurSemantique
    {
        private readonly Programme _prog;
        private readonly List<Diagnostic> _diags = new List<Diagnostic>();
        private readonly Dictionary<string, StructureDef> _structures = new Dictionary<string, StructureDef>();
        private readonly Dictionary<string, Symbole> _globaux = new Dictionary<string, Symbole>();
        private readonly Dictionary<string, Routine> _routines = new Dictionary<string, Routine>();
        private Dictionary<string, Symbole> _locaux;
        private Routine _routine;   // routine en cours d'analyse (null = programme principal)
        /// <summary>Boucles qui entourent l'instruction analysée (la plus proche en haut) : cible de « Sortir » et « Continuer ».</summary>
        private readonly Stack<Instruction> _boucles = new Stack<Instruction>();
        /// <summary>Compteurs cachés créés pour « Pour Chaque » et « Répéter n Fois », et ceux des boucles en cours.</summary>
        private readonly HashSet<Symbole> _compteursCaches = new HashSet<Symbole>();
        private readonly HashSet<Symbole> _compteursActifs = new HashSet<Symbole>();

        private AnalyseurSemantique(Programme prog) { _prog = prog; }

        public static List<Diagnostic> Analyser(Programme prog)
        {
            var a = new AnalyseurSemantique(prog);
            a.Executer();
            return a._diags;
        }

        private static string Cle(string nom) => AnalyseurLexical.Normaliser(nom);

        private Diagnostic Erreur(Position p, string message, string conseil = null) { var d = new Diagnostic(Gravite.Erreur, p, message, conseil); _diags.Add(d); return d; }
        private Diagnostic Avertir(Position p, string message, string conseil = null) { var d = new Diagnostic(Gravite.Avertissement, p, message, conseil); _diags.Add(d); return d; }

        private void Executer()
        {
            // 1. Structures
            foreach (var s in _prog.Structures)
            {
                if (!_structures.TryAdd(Cle(s.Nom), s))
                    Erreur(s.Position, $"La structure « {s.Nom} » est déjà définie.");
            }
            foreach (var s in _prog.Structures)
            {
                var vus = new HashSet<string>();
                foreach (var c in s.Champs)
                {
                    if (!vus.Add(Cle(c.Nom))) Erreur(c.Position, $"Le champ « {c.Nom} » apparaît deux fois dans « {s.Nom} ».");
                    ResoudreType(c.Type);
                    if (!c.Type.EstScalaire && !c.Type.EstErreur)
                        Erreur(c.Position, $"Le champ « {c.Nom} » doit être de type entier, reel, chaine ou booleen.",
                            "Les tableaux et structures imbriqués dans une structure ne sont pas encore pris en charge.");
                }
            }

            // 2. Constantes
            foreach (var c in _prog.Constantes)
            {
                var valeur = EvaluerConstante(c.Valeur);
                TypeAlgo t = valeur switch { int => TypeAlgo.Entier, double => TypeAlgo.Reel, string => TypeAlgo.Chaine, bool => TypeAlgo.Booleen, _ => TypeAlgo.Erreur };
                c.Valeur.Type = t;
                var sym = new Symbole { Nom = c.Nom, Type = t, Genre = GenreSymbole.Constante, Position = c.Position, ValeurConstante = valeur };
                c.Symbole = sym;
                if (!_globaux.TryAdd(Cle(c.Nom), sym)) Erreur(c.Position, $"« {c.Nom} » est déjà déclaré.");
            }

            // 3. Variables globales
            foreach (var d in _prog.Variables) DeclarerGlobale(d);

            // 4. Signatures des routines
            foreach (var r in _prog.Routines)
            {
                if (!_routines.TryAdd(Cle(r.Nom), r))
                    Erreur(r.Position, $"« {r.Nom} » est défini deux fois.", "Chaque fonction ou procédure doit avoir un nom différent.");
                if (_globaux.ContainsKey(Cle(r.Nom)))
                    Erreur(r.Position, $"« {r.Nom} » est à la fois une variable et une {(r.EstFonction ? "fonction" : "procédure")}.");
                if (r.TypeRetour != null) ResoudreType(r.TypeRetour);
                var noms = new HashSet<string>();
                foreach (var p in r.Parametres)
                {
                    ResoudreType(p.Type);
                    if (!noms.Add(Cle(p.Nom))) Erreur(p.Position, $"Le paramètre « {p.Nom} » apparaît deux fois.");
                }
            }

            // 5. Paramètres modifiés par les procédures (passage par référence)
            MarquerParametresReference();

            // 6. Corps des routines puis programme principal
            foreach (var r in _prog.Routines) AnalyserRoutine(r);
            MarquerParametresModifiesParIntegrees();

            _routine = null;
            _locaux = null;
            AnalyserBloc(_prog.Corps);
            foreach (var d in _prog.Variables.Where(d => d.Type.EstTableau)) VerifierDimensions(d);
        }

        // ── Déclarations ─────────────────────────────────────────────────────

        private void ResoudreType(TypeAlgo t)
        {
            if (t.EstTableau) { ResoudreType(t.Element); return; }
            if (t.EstStructure && t.Structure == null)
            {
                if (_structures.TryGetValue(Cle(t.NomStructure), out var def)) t.Structure = def;
                else
                {
                    string proche = Suggestions.Meilleur(t.NomStructure, new[] { "entier", "reel", "chaine", "booleen" }.Concat(_structures.Values.Select(s => s.Nom)));
                    Erreur(t.Position, $"Type « {t.NomStructure} » inconnu.",
                        (proche != null ? $"Vouliez-vous dire « {proche} » ?" : null)
                        ?? "Types possibles : entier, reel, chaine, booleen, tableau[…] de …, ou une structure définie avec « Structure ».")
                        .Avec(proche != null ? Correctif.Remplacer(t.Position, t.NomStructure, proche) : null);
                }
            }
        }

        private void DeclarerGlobale(Declaration d)
        {
            ResoudreType(d.Type);
            var sym = new Symbole { Nom = d.Nom, Type = d.Type, Genre = GenreSymbole.Globale, Position = d.Position, Index = _prog.Globales.Count, Implicite = d.Implicite, Cache = d.Cache };
            d.Symbole = sym;
            if (!_globaux.TryAdd(Cle(d.Nom), sym))
            {
                Erreur(d.Position, $"La variable « {d.Nom} » est déclarée deux fois.");
                return;
            }
            _prog.Globales.Add(sym);
        }

        private Symbole DeclarerLocale(Declaration d, GenreSymbole genre)
        {
            ResoudreType(d.Type);
            var sym = new Symbole { Nom = d.Nom, Type = d.Type, Genre = genre, Position = d.Position, Index = _routine.Symboles.Count, Routine = _routine, Implicite = d.Implicite, Cache = d.Cache };
            d.Symbole = sym;
            if (!_locaux.TryAdd(Cle(d.Nom), sym))
            {
                Erreur(d.Position, $"« {d.Nom} » est déclaré deux fois dans « {_routine.Nom} ».");
                return sym;
            }
            _routine.Symboles.Add(sym);
            return sym;
        }

        private void VerifierDimensions(Declaration d)
        {
            foreach (var dim in d.Type.Dimensions)
            {
                var t = TypeDe(dim);
                if (!t.EstErreur && t.Genre != GenreType.Entier)
                    Erreur(dim.Position, $"La taille du tableau « {d.Nom} » doit être un entier.");
                if (dim is Litteral l && l.Valeur is int n && n <= 0)
                    Erreur(dim.Position, $"La taille du tableau « {d.Nom} » doit être supérieure à 0.");
            }
        }

        private object EvaluerConstante(Expression e)
        {
            switch (e)
            {
                case Litteral l: return l.Valeur;
                case VariableExpr v when _globaux.TryGetValue(Cle(v.Nom), out var s) && s.Genre == GenreSymbole.Constante:
                    v.Symbole = s; v.Type = s.Type; return s.ValeurConstante;
                case UnaireExpr u when u.Operateur == "-":
                    var x = EvaluerConstante(u.Operande);
                    return x is int i ? -i : x is double d ? -d : (object)null;
                case BinaireExpr b when b.Operateur is "+" or "-" or "*" or "/":
                    var g = EvaluerConstante(b.Gauche); var dr = EvaluerConstante(b.Droite);
                    if (g is int gi && dr is int di && b.Operateur != "/")
                        return b.Operateur switch { "+" => gi + di, "-" => gi - di, _ => gi * di };
                    if ((g is int || g is double) && (dr is int || dr is double))
                    {
                        double a = Convert.ToDouble(g), c = Convert.ToDouble(dr);
                        return b.Operateur switch { "+" => a + c, "-" => a - c, "*" => a * c, _ => a / c };
                    }
                    break;
            }
            Erreur(e.Position, "La valeur d'une constante doit être un nombre, un texte, Vrai ou Faux.", "Exemple : N = 10");
            return null;
        }

        // ── Modes de passage des paramètres ──────────────────────────────────

        /// <summary>
        /// Le passage par valeur est la règle : un paramètre sans mode (ou en mode « E ») est une copie locale.
        /// Seuls les paramètres « S » et « E/S » (ou « var », « ref ») agissent sur la variable de l'appelant.
        /// On repère ici les paramètres que chaque routine modifie, pour prévenir l'élève quand une procédure
        /// modifie une copie (la modification serait perdue à la sortie) et pour que les traductions copient
        /// les tableaux passés par valeur.
        /// </summary>
        private void MarquerParametresReference()
        {
            foreach (var r in _prog.Routines.Where(r => r.EstFonction))
                foreach (var p in r.Parametres.Where(p => p.ParReference))
                {
                    Erreur(p.Position, $"Une fonction ne peut pas modifier ses paramètres : « {p.Nom} » ne peut pas être « {p.LibelleMode} ».",
                        "Utilisez une procédure, ou renvoyez le résultat avec Retourne.");
                    p.Mode = ModePassage.Entree;
                }
            // Point fixe : passer un paramètre à un paramètre S ou E/S d'une autre routine le modifie aussi
            bool change = true;
            while (change)
            {
                change = false;
                foreach (var r in _prog.Routines)
                    foreach (var p in r.Parametres)
                        if (!p.Modifie && ModifieNom(r.Corps, Cle(p.Nom))) { p.Modifie = true; change = true; }
            }
            foreach (var r in _prog.Routines.Where(r => !r.EstFonction))
                // « E x » écrit explicitement : l'élève sait que x est une copie, pas d'avertissement
                foreach (var p in r.Parametres.Where(p => p.Modifie && !p.ParReference && !p.ModeExplicite))
                    AvertirCopieModifiee(r, p);
        }

        /// <summary>
        /// Version 5 — une liste passée par valeur et modifiée par Ajouter, Empiler, Depiler… est aussi une copie modifiée :
        /// elle doit être copiée à l'appel, et une procédure qui le fait reçoit le même avertissement.
        /// </summary>
        private void MarquerParametresModifiesParIntegrees()
        {
            foreach (var r in _prog.Routines)
                foreach (var p in r.Parametres)
                {
                    if (p.Modifie || p.Symbole == null || !r.ParametresModifiesParIntegrees.Contains(p.Symbole)) continue;
                    p.Modifie = true;
                    if (!r.EstFonction && !p.ParReference && !p.ModeExplicite) AvertirCopieModifiee(r, p);
                }
        }

        private void AvertirCopieModifiee(Routine r, Parametre p) =>
            Avertir(p.Position,
                $"« {p.Nom} » est passé par valeur à « {r.Nom} » : la procédure modifie une copie, l'appelant ne verra pas ce changement.",
                $"Pour modifier la variable de l'appelant, passez-la par référence : « E/S {p.Nom} ».")
                .Avec(Correctif.Remplacer(p.Position, p.Nom, "E/S " + p.Nom, $"Passer « {p.Nom} » en Entrée/Sortie (E/S)"));

        private bool ModifieNom(Noeud n, string cle)
        {
            switch (n)
            {
                case null: return false;
                case Bloc b: return b.Instructions.Any(i => ModifieNom(i, cle));
                case Affectation a: return RacineNom(a.Cible) == cle;
                case Lecture l: return l.Cibles.Any(c => RacineNom(c) == cle);
                case Pour p: return (!p.CompteurCache && Cle(p.Compteur.Nom) == cle) || (p.Element != null && Cle(p.Element.Nom) == cle) || ModifieNom(p.Corps, cle);
                case Si s: return s.Branches.Any(br => ModifieNom(br.Bloc, cle)) || ModifieNom(s.Sinon, cle);
                case TantQue t: return ModifieNom(t.Corps, cle);
                case Repeter r: return ModifieNom(r.Corps, cle);
                case AppelInstruction ai:
                    if (!_routines.TryGetValue(Cle(ai.Appel.Nom), out var q) || q.EstFonction || q.Parametres.Count != ai.Appel.Arguments.Count) return false;
                    for (int k = 0; k < q.Parametres.Count; k++)
                        if (q.Parametres[k].ParReference && RacineNom(ai.Appel.Arguments[k]) == cle) return true;
                    return false;
            }
            return false;
        }

        private static string RacineNom(Expression e) => Racine(e) is VariableExpr v ? Cle(v.Nom) : null;

        // ── Routines ─────────────────────────────────────────────────────────

        private void AnalyserRoutine(Routine r)
        {
            _routine = r;
            _locaux = new Dictionary<string, Symbole>();
            _boucles.Clear();
            _compteursActifs.Clear();
            foreach (var p in r.Parametres)
            {
                var sym = new Symbole { Nom = p.Nom, Type = p.Type, Genre = GenreSymbole.Parametre, Position = p.Position, Index = r.Symboles.Count, Routine = r };
                p.Symbole = sym;
                if (_locaux.TryAdd(Cle(p.Nom), sym)) r.Symboles.Add(sym);
            }
            foreach (var d in r.Locales.ToList()) DeclarerLocale(d, GenreSymbole.Locale);

            AnalyserBloc(r.Corps);
            foreach (var d in r.Locales.Where(d => d.Type.EstTableau)) VerifierDimensions(d);

            if (r.EstFonction && !ContientRetour(r.Corps))
            {
                var d = Erreur(r.Position, $"La fonction « {r.Nom} » ne renvoie jamais de résultat.",
                    $"Ajoutez « Retourne … » dans son corps (une procédure, elle, ne renvoie rien).");
                if (r.Corps.LigneFin != int.MaxValue && r.Corps.LigneFin > r.Position.Ligne)
                {
                    string defaut = r.TypeRetour.Genre switch
                    {
                        GenreType.Reel => "0.0", GenreType.Chaine => "\"\"", GenreType.Booleen => "Faux", _ => "0"
                    };
                    int modele = r.Corps.Instructions.Count > 0 ? r.Corps.Instructions[^1].Position.Ligne : 0;
                    d.Avec(Correctif.InsererLigneAvant(r.Corps.LigneFin, "Retourne " + defaut, modele,
                        $"Ajouter « Retourne {defaut} » à la fin de « {r.Nom} » (à adapter)"));
                }
            }
        }

        private static bool ContientRetour(Instruction i) => i switch
        {
            Retour => true,
            Bloc b => b.Instructions.Any(ContientRetour),
            Si s => s.Branches.Any(br => ContientRetour(br.Bloc)) || (s.Sinon != null && ContientRetour(s.Sinon)),
            Pour p => ContientRetour(p.Corps),
            TantQue t => ContientRetour(t.Corps),
            Repeter r => ContientRetour(r.Corps),
            _ => false
        };

        /// <summary>Vrai si chaque chemin d'exécution du bloc se termine par « Retourne ».</summary>
        public static bool TerminePartout(Bloc b)
        {
            if (b == null || b.Instructions.Count == 0) return false;
            var der = b.Instructions[b.Instructions.Count - 1];
            return der switch
            {
                Retour => true,
                Si s => s.Sinon != null && s.Branches.All(br => TerminePartout(br.Bloc)) && TerminePartout(s.Sinon),
                Bloc bb => TerminePartout(bb),
                _ => false
            };
        }

        // ── Instructions ─────────────────────────────────────────────────────

        private void AnalyserBloc(Bloc b)
        {
            for (int k = 0; k < b.Instructions.Count; k++)
            {
                var remplacement = DevelopperTableau(b.Instructions[k] as Affectation);
                if (remplacement != null)
                {
                    b.Instructions.RemoveAt(k);
                    b.Instructions.InsertRange(k, remplacement);
                    if (remplacement.Count == 0) { k--; continue; }
                }
                AnalyserInstruction(b.Instructions[k]);
            }
        }

        // ── Donner toutes les valeurs d'un tableau d'un coup ─────────────────

        /// <summary>
        /// Ramène certaines affectations de tableau à des instructions ordinaires, que l'interpréteur et tous les traducteurs
        /// connaissent déjà :
        ///  • « t &lt;- 0 » (la même valeur partout) → boucles sur des compteurs cachés ;
        ///  • « p &lt;- {1, 2} » où p est un paramètre → une affectation par case (le tableau de l'appelant est rempli sur place).
        /// Renvoie null si l'affectation reste telle quelle.
        /// </summary>
        private List<Instruction> DevelopperTableau(Affectation a)
        {
            if (!(a?.Cible is VariableExpr v)) return null;
            var s = Resoudre(v.Nom, v.Position, false);
            if (s == null || !s.Type.EstTableau) return null;
            var type = s.Type;

            if (a.Valeur is TableauExpr te)
            {
                if (s.Genre != GenreSymbole.Parametre || te.Tailles(type.NbDimensions) == null || Mentionne(te, s)) return null;
                var res = new List<Instruction>();
                Expression Nombre(int n) => new Litteral { Valeur = n, Texte = n.ToString(), Position = a.Position };
                Expression Variable() => new VariableExpr { Nom = v.Nom, Position = v.Position };
                Instruction Appel(string nom, params Expression[] arguments)
                {
                    var appel = new AppelExpr { Nom = nom, Position = a.Position };
                    appel.Arguments.AddRange(arguments);
                    return new AppelInstruction { Appel = appel, Position = a.Position };
                }
                if (type.EstListe) res.Add(Appel("Vider", Variable()));
                foreach (var (indices, valeur) in te.Cases())
                {
                    if (type.EstListe) { res.Add(Appel("Ajouter", Variable(), valeur)); continue; }
                    var ix = new IndexExpr { Objet = Variable(), Position = a.Position };
                    ix.Indices.AddRange(indices.Select(Nombre));
                    res.Add(new Affectation { Cible = ix, Valeur = valeur, Position = a.Position });
                }
                return res;
            }

            // La même valeur dans toutes les cases
            if (type.EstListe) return null;
            var tv = TypeDe(a.Valeur);
            if (!tv.EstScalaire && !(tv.EstStructure && tv.MemeType(type.Element))) return null;
            bool compatible = tv.MemeType(type.Element) || (tv.EstNumerique && type.Element.EstNumerique) || type.Element.Genre == GenreType.Chaine;
            if (!compatible) { VerifierCompatible(type.Element, tv, a.Valeur.Position, $"chaque case de « {v.Nom} »", valeurEnFinDeLigne: true); return new List<Instruction>(); }
            if (ContientAppel(a.Valeur))
            {
                Erreur(a.Valeur.Position, $"Pour remplir tout le tableau « {v.Nom} », donnez une valeur simple, sans appel de fonction.",
                    $"Rangez d'abord le résultat dans une variable x, puis écrivez {v.Nom} <- x");
                return new List<Instruction>();
            }
            TypeDe(a.Cible);
            if (type.Dimensions.Count == 0) { VerifierTailleConnue(a.Cible, "Le remplissage d'un tableau"); return new List<Instruction>(); }

            var cible = new IndexExpr { Objet = new VariableExpr { Nom = v.Nom, Position = v.Position }, Position = a.Position };
            var actifs = new List<Symbole>();
            var boucles = new List<Pour>();
            foreach (var dim in type.Dimensions)
            {
                var zero = new Litteral { Valeur = 0, Texte = "0", Position = a.Position };
                Expression fin = dim is Litteral l && l.Valeur is int n
                    ? new Litteral { Valeur = n - 1, Texte = (n - 1).ToString(), Position = a.Position }
                    : new BinaireExpr { Operateur = "-", Gauche = dim, Droite = new Litteral { Valeur = 1, Texte = "1", Position = a.Position }, Position = a.Position };
                var p = new Pour
                {
                    Compteur = new VariableExpr { Position = a.Position }, Debut = zero, Fin = fin, Forme = FormePour.Fois, NbFois = dim, Prepare = true,
                    Position = a.Position, Corps = new Bloc { Position = a.Position, LigneDebut = a.Position.Ligne, LigneFin = a.Position.Ligne }
                };
                DeclarerCompteurCache(p, "rang");
                var compteur = Resoudre(p.Compteur.Nom, a.Position, false);
                if (_compteursActifs.Add(compteur)) actifs.Add(compteur);   // les compteurs imbriqués ont des noms différents
                cible.Indices.Add(new VariableExpr { Nom = p.Compteur.Nom, Position = a.Position });
                if (boucles.Count > 0) boucles[^1].Corps.Instructions.Add(p);
                boucles.Add(p);
            }
            foreach (var c in actifs) _compteursActifs.Remove(c);
            boucles[^1].Corps.Instructions.Add(new Affectation { Cible = cible, Valeur = a.Valeur, Position = a.Position });
            return new List<Instruction> { boucles[0] };
        }

        private static IEnumerable<Expression> SousExpressions(Expression e)
        {
            yield return e;
            var enfants = e switch
            {
                TableauExpr t => t.Elements,
                IndexExpr ix => ix.Indices.Prepend(ix.Objet),
                ChampExpr c => new[] { c.Objet },
                AppelExpr ap => ap.Arguments,
                UnaireExpr u => new[] { u.Operande },
                BinaireExpr b => new[] { b.Gauche, b.Droite },
                _ => Enumerable.Empty<Expression>()
            };
            foreach (var x in enfants) foreach (var y in SousExpressions(x)) yield return y;
        }

        private static bool ContientAppel(Expression e) => SousExpressions(e).Any(x => x is AppelExpr);

        /// <summary>Les valeurs utilisent-elles le tableau qu'elles remplissent (« t &lt;- {t[1], t[0]} ») ?</summary>
        private static bool Mentionne(TableauExpr te, Symbole s) => SousExpressions(te).Any(x => x is VariableExpr v && Cle(v.Nom) == Cle(s.Nom));

        private void AnalyserValeursTableau(Affectation a, TableauExpr te)
        {
            if (a.Cible is VariableExpr nouveau && Resoudre(nouveau.Nom, nouveau.Position, false) == null)
            {
                // Tableau non déclaré : le correctif propose le bon type et la bonne taille
                var premiere = te.Cases().Select(x => x.Valeur).FirstOrDefault();
                var element = premiere == null ? TypeAlgo.Entier : TypeDe(premiere);
                int nbd = 1;
                for (var t = te; t.Elements.Count > 0 && t.Elements[0] is TableauExpr w; t = w) nbd++;
                var taille = te.Tailles(nbd);
                if (taille != null && element.EstScalaire) _texteTypeSuggere = $"tableau[{string.Join(", ", taille)}] de {element}";
            }
            var tc = TypeCible(a.Cible, "affecter une valeur à");
            _texteTypeSuggere = null;
            foreach (var (_, valeur) in te.Cases()) TypeDe(valeur);
            te.Type = tc;
            if (tc.EstErreur) return;
            if (!tc.EstTableau)
            {
                Erreur(te.Position, $"« {Texte(a.Cible)} » est de type {tc} : une liste de valeurs {{…}} ne peut être donnée qu'à un tableau.",
                    "Exemple : t : tableau[3] de entier, puis t <- {1, 2, 3}");
                return;
            }
            string nom = Texte(a.Cible);
            var tailles = te.Tailles(tc.NbDimensions);
            if (tailles == null)
            {
                Erreur(te.Position, tc.NbDimensions == 1
                        ? $"« {nom} » a une seule dimension : ses valeurs s'écrivent entre une seule paire d'accolades."
                        : $"« {nom} » a {tc.NbDimensions} dimensions : donnez une paire d'accolades par ligne, avec autant de valeurs dans chaque ligne.",
                    tc.NbDimensions == 1 ? "Exemple : t <- {1, 2, 3}" : "Exemple : m <- {{1, 2, 3}, {4, 5, 6}}");
                return;
            }
            if (Mentionne(te, ((VariableExpr)a.Cible).Symbole))
                Erreur(te.Position, $"Les valeurs données à « {nom} » ne peuvent pas utiliser « {nom} » lui-même.", "Passez par un autre tableau, ou modifiez les cases une par une.");
            for (int d = 0; d < tc.Dimensions.Count; d++)
            {
                int? attendu = tc.Dimensions[d] is Litteral l ? l.Valeur as int?
                             : tc.Dimensions[d] is VariableExpr c && Resoudre(c.Nom, c.Position, false) is Symbole sc && sc.Genre == GenreSymbole.Constante ? sc.ValeurConstante as int? : null;
                if (attendu == null || attendu == tailles[d]) continue;
                string ou = tc.NbDimensions == 1 ? "" : $" (dimension {d + 1})";
                Erreur(te.Position, $"« {nom} » a {attendu} case(s){ou}, mais {tailles[d]} valeur(s) sont données.",
                    $"Donnez exactement {attendu} valeur(s), ou changez la taille du tableau. Pour mettre la même valeur partout : {nom} <- 0");
            }
            foreach (var (_, valeur) in te.Cases()) VerifierCompatible(tc.Element, TypeDe(valeur), valeur.Position, $"chaque case de « {nom} »");
        }

        private string _texteTypeSuggere;

        private void AnalyserInstruction(Instruction i)
        {
            switch (i)
            {
                case Bloc b: AnalyserBloc(b); break;

                case Affectation a when a.Valeur is TableauExpr valeurs:
                    AnalyserValeursTableau(a, valeurs);
                    break;

                case Affectation a:
                {
                    // Version 5 : « x <- 3.5 » avec x non déclarée → le correctif propose « x : reel » (pas toujours entier)
                    TypeAlgo tv = null;
                    if (a.Cible is VariableExpr vc && Resoudre(vc.Nom, vc.Position, signaler: false) == null)
                    {
                        tv = TypeDe(a.Valeur);
                        _typeSuggere = tv != null && tv.EstScalaire ? tv : null;
                    }
                    var tc = TypeCible(a.Cible, "affecter une valeur à");
                    _typeSuggere = null;
                    tv ??= TypeDe(a.Valeur);
                    VerifierCompatible(tc, tv, a.Valeur.Position, $"« {Texte(a.Cible)} »", valeurEnFinDeLigne: true);
                    break;
                }

                case Ecriture e:
                    foreach (var el in e.Elements)
                    {
                        var t = TypeDe(el);
                        if (t.EstTableau) Erreur(el.Position, "On ne peut pas afficher un tableau entier.", "Affichez ses cases une par une dans une boucle Pour.");
                        else if (t.EstStructure) Erreur(el.Position, "On ne peut pas afficher une structure entière.", "Affichez ses champs : p.x, p.y…");
                        else if (t.Genre == GenreType.Vide) Erreur(el.Position, "Cette procédure ne renvoie pas de valeur à afficher.");
                    }
                    break;

                case Lecture l:
                    foreach (var c in l.Cibles)
                    {
                        var t = TypeCible(c, "lire");
                        if (t.EstTableau) Erreur(c.Position, "On ne peut pas lire un tableau entier.", "Lisez ses cases une par une : Lire(t[i]) dans une boucle Pour.");
                        else if (t.EstStructure) Erreur(c.Position, "On ne peut pas lire une structure entière.", "Lisez ses champs : Lire(p.x)");
                    }
                    break;

                case Retour r:
                    if (_routine == null)
                    {
                        Erreur(r.Position, "« Retourne » n'est permis que dans une fonction ou une procédure.")
                            .Avec(Correctif.SupprimerLigne(r.Position.Ligne, $"Supprimer la ligne {r.Position.Ligne}"));
                        if (r.Valeur != null) TypeDe(r.Valeur);
                    }
                    else if (_routine.EstFonction)
                    {
                        if (r.Valeur == null) Erreur(r.Position, $"« Retourne » doit donner le résultat de la fonction « {_routine.Nom} ».", "Exemple : Retourne x");
                        else VerifierCompatible(_routine.TypeRetour, TypeDe(r.Valeur), r.Valeur.Position, $"le résultat de « {_routine.Nom} »", valeurEnFinDeLigne: true);
                    }
                    else if (r.Valeur != null)
                    {
                        TypeDe(r.Valeur);
                        Erreur(r.Position, $"Une procédure ne renvoie pas de valeur : « {_routine.Nom} » ne peut pas utiliser « Retourne {Texte(r.Valeur)} ».",
                            "Transformez-la en fonction, ou écrivez simplement « Retourne » pour en sortir.")
                            .Avec(Correctif.Envelopper(r.Position, "Retourne", "Écrire seulement « Retourne » (sortir de la procédure)"));
                    }
                    break;

                case AppelInstruction ai:
                {
                    var t = TypeAppel(ai.Appel, true);
                    if (ai.Appel.Routine != null && ai.Appel.Routine.EstFonction)
                        Avertir(ai.Position, $"Le résultat de la fonction « {ai.Appel.Routine.Nom} » n'est pas utilisé.", $"Exemple : x <- {ai.Appel.Routine.Nom}(…)")
                            .Avec(Correctif.Envelopper(ai.Position, "Ecrire({0})", "Afficher le résultat : Ecrire(…)"));
                    if (ai.Appel.Integree != null && !ai.Appel.Integree.EstProcedure)
                        Erreur(ai.Position, $"« {ai.Appel.Integree.Nom} » calcule une valeur : utilisez-la dans une expression.", $"Exemple : x <- {ai.Appel.Integree.Nom}(…)")
                            .Avec(Correctif.Envelopper(ai.Position, "Ecrire({0})", "Afficher le résultat : Ecrire(…)"));
                    _ = t;
                    break;
                }

                case Si s:
                    foreach (var br in s.Branches)
                    {
                        VerifierCondition(br.Condition, "Si");
                        AnalyserBloc(br.Bloc);
                    }
                    if (s.Sinon != null) AnalyserBloc(s.Sinon);
                    break;

                case Pour p:
                {
                    if (!PreparerFormePour(p))
                    {
                        // Forme incorrecte (erreur déjà signalée) : on vérifie quand même le corps
                        AnalyserCorpsBoucle(p, p.Corps);
                        break;
                    }
                    var sym = Resoudre(p.Compteur.Nom, p.Compteur.Position, false);
                    if (sym == null)
                    {
                        // Compteur non déclaré : on le déclare en entier (cas fréquent chez les débutants)
                        var d = new Declaration { Nom = p.Compteur.Nom, Type = TypeAlgo.Entier, Position = p.Compteur.Position, Implicite = true };
                        if (_routine == null) { _prog.Variables.Add(d); DeclarerGlobale(d); }
                        else { _routine.Locales.Add(d); DeclarerLocale(d, GenreSymbole.Locale); }
                        sym = d.Symbole;
                        Avertir(p.Compteur.Position, $"Le compteur « {p.Compteur.Nom} » n'est pas déclaré : il est considéré comme un entier.",
                            $"Ajoutez « {p.Compteur.Nom} : entier » dans la section Variables.")
                            .Avec(_routine == null ? Correctif.Declarer(p.Compteur.Nom, "entier") : null);
                    }
                    p.Compteur.Symbole = sym;
                    p.Compteur.Type = sym.Type;
                    NoterModification(sym);
                    if (sym.Genre == GenreSymbole.Constante) Erreur(p.Compteur.Position, $"« {sym.Nom} » est une constante : elle ne peut pas servir de compteur.");
                    else if (!sym.Type.EstNumerique) Erreur(p.Compteur.Position, $"Le compteur « {sym.Nom} » doit être de type entier (il est de type {sym.Type}).");
                    foreach (var (e, quoi) in new[] { (p.Debut, "La valeur de départ"), (p.Fin, "La valeur d'arrivée"), (p.Pas, "Le pas") })
                    {
                        if (e == null) continue;
                        var t = TypeDe(e);
                        if (!t.EstErreur && !t.EstNumerique) Erreur(e.Position, $"{quoi} de la boucle Pour doit être un nombre (ici : {t}).");
                        else if (sym.Type.Genre == GenreType.Entier && t.Genre == GenreType.Reel)
                            Erreur(e.Position, $"{quoi} de la boucle est un réel, alors que le compteur « {sym.Nom} » est un entier.");
                    }
                    if (p.Pas is Litteral lp && Convert.ToDouble(lp.Valeur) == 0) Erreur(p.Pas.Position, "Le pas d'une boucle Pour ne peut pas valoir 0.");
                    if (p.Pas == null)
                    {
                        if (p.Debut is Litteral ld && p.Fin is Litteral lf && Convert.ToDouble(ld.Valeur) > Convert.ToDouble(lf.Valeur))
                            p.SensImplicite = -1;
                        else if (!(p.Debut is Litteral) && p.Fin is Litteral lf2 && Convert.ToDouble(lf2.Valeur) <= 1)
                            Avertir(p.Position, $"Sans « pas », la boucle « Pour {p.Compteur.Nom} » compte vers le haut : si elle doit compter à rebours, ajoutez « pas -1 ».",
                                $"Exemple : Pour {p.Compteur.Nom} allant de {AnalyseurSemantique.Texte(p.Debut)} à {AnalyseurSemantique.Texte(p.Fin)} pas -1 Faire")
                                .Avec(Correctif.AjouterAvantMotFinal(p.Position.Ligne, " pas -1", "Ajouter « pas -1 » (compter à rebours)", "faire", "do"));
                    }
                    // Pour Chaque / Répéter n Fois : on compte toujours vers le haut (« Répéter 0 Fois » ne fait rien)
                    if (p.CompteurCache) p.SensImplicite = 1;
                    bool actif = p.CompteurCache && _compteursActifs.Add(sym);
                    AnalyserCorpsBoucle(p, p.Corps);
                    if (actif) _compteursActifs.Remove(sym);
                    break;
                }

                case TantQue t:
                    VerifierCondition(t.Condition, "TantQue");
                    AnalyserCorpsBoucle(t, t.Corps);
                    break;

                case Repeter r:
                    AnalyserCorpsBoucle(r, r.Corps);
                    VerifierCondition(r.Condition, "Jusqu'à");
                    break;

                case Interruption it:
                {
                    string mot = it.Continuer ? "Continuer" : "Sortir";
                    if (_boucles.Count == 0)
                        Erreur(it.Position, $"« {mot} » doit se trouver à l'intérieur d'une boucle (Pour, Pour Chaque, TantQue, Répéter).",
                            it.Continuer ? "« Continuer » passe directement au tour suivant de la boucle qui l'entoure."
                                         : "« Sortir » arrête la boucle qui l'entoure ; pour quitter une fonction, utilisez « Retourne ».")
                            .Avec(Correctif.SupprimerLigne(it.Position.Ligne, $"Supprimer « {mot} » (ligne {it.Position.Ligne})"));
                    else it.Boucle = _boucles.Peek();
                    break;
                }
            }
        }

        private void AnalyserCorpsBoucle(Instruction boucle, Bloc corps)
        {
            _boucles.Push(boucle);
            try { AnalyserBloc(corps); }
            finally { _boucles.Pop(); }
        }

        /// <summary>
        /// Ramène « Pour Chaque x Dans t » et « Répéter n Fois » à une boucle Pour ordinaire sur un compteur caché :
        /// « Pour indice_x de 0 à Longueur(t) - 1 » (avec « x &lt;- t[indice_x] » en tête du corps) et « Pour tour de 1 à n ».
        /// Renvoie faux si la forme est incorrecte (l'erreur est alors signalée).
        /// </summary>
        private bool PreparerFormePour(Pour p)
        {
            if (p.Forme == FormePour.Pour || p.Prepare) return true;
            p.Prepare = true;

            if (p.Forme == FormePour.Fois)
            {
                var tn = TypeDe(p.NbFois);
                if (tn.EstErreur) return false;
                if (tn.Genre != GenreType.Entier)
                {
                    Erreur(p.NbFois.Position, $"Le nombre de tours de « Répéter … Fois » doit être un entier (ici : {tn}).",
                        tn.Genre == GenreType.Reel ? "Convertissez-le avec Ent(…) ou Arrondi(…)." : "Exemple : Répéter 5 Fois");
                    return false;
                }
                DeclarerCompteurCache(p, "tour");
                return true;
            }

            // Pour Chaque
            var tc = TypeDe(p.Collection);
            if (tc.EstErreur) return false;
            TypeAlgo typeElement;
            if (tc.Genre == GenreType.Chaine) typeElement = TypeAlgo.Chaine;
            else if (tc.EstTableau && tc.NbDimensions == 1)
            {
                if (!VerifierTailleConnue(p.Collection, "« Pour Chaque »")) return false;
                typeElement = tc.Element;
            }
            else if (tc.EstTableau)
            {
                Erreur(p.Collection.Position, $"« Pour Chaque » parcourt un tableau à une seule dimension, or « {Texte(p.Collection)} » en a {tc.NbDimensions}.",
                    "Pour un tableau à plusieurs dimensions, utilisez des boucles Pour imbriquées (une par dimension).");
                return false;
            }
            else
            {
                Erreur(p.Collection.Position, $"« Pour Chaque » parcourt un tableau ou un texte, or « {Texte(p.Collection)} » est de type {tc}.",
                    "Exemple : Pour Chaque note Dans notes Faire");
                return false;
            }

            // Variable de parcours non déclarée : elle prend le type des éléments
            if (Resoudre(p.Element.Nom, p.Element.Position, false) == null)
            {
                var d = new Declaration { Nom = p.Element.Nom, Type = typeElement, Position = p.Element.Position, Implicite = true };
                if (_routine == null) { _prog.Variables.Add(d); DeclarerGlobale(d); }
                else { _routine.Locales.Add(d); DeclarerLocale(d, GenreSymbole.Locale); }
                Avertir(p.Element.Position, $"La variable « {p.Element.Nom} » n'est pas déclarée : elle est considérée comme {Article(typeElement)}.",
                    $"Ajoutez « {p.Element.Nom} : {typeElement} » dans la section Variables.")
                    .Avec(_routine == null && typeElement.EstScalaire ? Correctif.Declarer(p.Element.Nom, typeElement.ToString()) : null);
            }

            DeclarerCompteurCache(p, "indice_" + p.Element.Nom);
            var pos = p.Collection.Position;
            var longueur = new AppelExpr { Nom = "Longueur", Position = pos };
            longueur.Arguments.Add(p.Collection);
            p.Fin = new BinaireExpr { Operateur = "-", Gauche = longueur, Droite = new Litteral { Valeur = 1, Texte = "1", Position = pos }, Position = pos };
            var caseCourante = new IndexExpr { Objet = p.Collection, Position = p.Element.Position };
            caseCourante.Indices.Add(new VariableExpr { Nom = p.Compteur.Nom, Position = p.Element.Position });
            p.AffectationElement = new Affectation { Cible = p.Element, Valeur = caseCourante, Position = p.Position };
            p.Corps.Instructions.Insert(0, p.AffectationElement);
            return true;
        }

        private static string Article(TypeAlgo t) => t.Genre switch
        {
            GenreType.Entier => "un entier",
            GenreType.Reel => "un réel",
            GenreType.Chaine => "une chaîne",
            GenreType.Booleen => "un booléen",
            _ => $"de type {t}"
        };

        /// <summary>Compteur créé par AlgoCraft : nom libre (tour, tour2…), réutilisé par une boucle voisine qui n'est pas imbriquée.</summary>
        private void DeclarerCompteurCache(Pour p, string nomBase)
        {
            string nom = nomBase;
            for (int k = 2; ; k++)
            {
                var existant = Resoudre(nom, p.Position, false);
                if (existant == null && !_routines.ContainsKey(Cle(nom))) break;
                if (existant != null && _compteursCaches.Contains(existant) && !_compteursActifs.Contains(existant)) break;
                nom = nomBase + k;
            }
            p.Compteur.Nom = nom;
            if (Resoudre(nom, p.Position, false) != null) return;   // compteur caché réutilisé
            var d = new Declaration { Nom = nom, Type = TypeAlgo.Entier, Position = p.Position, Implicite = true, Cache = true };
            if (_routine == null) { _prog.Variables.Add(d); DeclarerGlobale(d); }
            else { _routine.Locales.Add(d); DeclarerLocale(d, GenreSymbole.Locale); }
            _compteursCaches.Add(d.Symbole);
        }

        /// <summary>
        /// La taille d'un tableau reçu en paramètre n'est pas connue dans tous les langages de traduction (en C, par exemple) :
        /// Longueur et Pour Chaque demandent un tableau déclaré avec sa taille.
        /// </summary>
        private bool VerifierTailleConnue(Expression tableau, string quoi)
        {
            if (tableau is VariableExpr v && v.Symbole != null && (v.Symbole.Type.Dimensions.Count > 0 || v.Symbole.Type.EstListe)) return true;
            Erreur(tableau.Position, $"{quoi} ne peut pas connaître la taille de « {Texte(tableau)} », reçu en paramètre.",
                "Ajoutez un paramètre pour sa taille, ex. Fonction Somme(t : tableau de entier, n : entier) : entier, puis Pour i de 0 à n - 1.");
            return false;
        }

        private void VerifierCondition(Expression c, string motCle)
        {
            var t = TypeDe(c);
            if (!t.EstErreur && t.Genre != GenreType.Booleen)
                Erreur(c.Position, $"La condition du « {motCle} » doit être vraie ou fausse, or « {Texte(c)} » est de type {t}.",
                    c is BinaireExpr ? null : "Exemple : x > 0, n = 10, trouve = Vrai");
        }

        private void VerifierCompatible(TypeAlgo cible, TypeAlgo valeur, Position p, string quoi, bool valeurEnFinDeLigne = false)
        {
            if (cible.EstErreur || valeur.EstErreur) return;
            if (valeur.Genre == GenreType.Vide) { Erreur(p, "Cette procédure ne renvoie pas de valeur."); return; }
            if (cible.MemeType(valeur)) return;
            if (cible.EstNumerique && valeur.EstNumerique) return;   // reel → entier : la partie décimale est tronquée
            if (cible.Genre == GenreType.Chaine && valeur.EstScalaire) return;   // conversion en texte
            if (cible.EstTableau || valeur.EstTableau)
            {
                Erreur(p, "On ne peut pas copier un tableau entier d'un coup.", "Copiez-le case par case dans une boucle Pour.");
                return;
            }
            string conseil = cible.EstNumerique && valeur.Genre == GenreType.Chaine ? "Pour convertir un texte en nombre : EnEntier(texte) ou EnReel(texte)." : null;
            var d = Erreur(p, $"Types incompatibles : {quoi} est de type {cible}, mais la valeur est de type {valeur}.", conseil);
            // La valeur occupe la fin de la ligne (x <- valeur, Retourne valeur) : on propose de la convertir
            if (valeurEnFinDeLigne && valeur.Genre == GenreType.Chaine)
            {
                if (cible.Genre == GenreType.Entier) d.Avec(Correctif.Envelopper(p, "EnEntier({0})", "Convertir en entier : EnEntier(…)"));
                if (cible.Genre == GenreType.Reel) d.Avec(Correctif.Envelopper(p, "EnReel({0})", "Convertir en réel : EnReel(…)"));
            }
            if (valeurEnFinDeLigne && cible.Genre == GenreType.Booleen && valeur.EstNumerique)
                d.Avec(Correctif.Envelopper(p, "({0}) <> 0", "Comparer à 0 : (…) <> 0"));
        }

        // ── Noms ─────────────────────────────────────────────────────────────

        /// <summary>Type de la valeur affectée à une variable non déclarée : utilisé par le correctif « Déclarer ».</summary>
        private TypeAlgo _typeSuggere;

        private Symbole Resoudre(string nom, Position p, bool signaler = true)
        {
            string cle = Cle(nom);
            if (_locaux != null && _locaux.TryGetValue(cle, out var s)) return s;
            if (_globaux.TryGetValue(cle, out s)) return s;
            if (!signaler) return null;

            var candidats = _globaux.Values.Select(x => x.Nom).Concat(_locaux?.Values.Select(x => x.Nom) ?? Enumerable.Empty<string>());
            string proche = Suggestions.Meilleur(nom, candidats);
            string conseil = proche != null ? $"Vouliez-vous dire « {proche} » ?" : null;
            if (conseil == null && _routines.ContainsKey(cle))
                conseil = $"« {nom} » est une {(_routines[cle].EstFonction ? "fonction" : "procédure")} : ajoutez des parenthèses, ex. {nom}(…).";
            var d = Erreur(p, $"Variable « {nom} » non déclarée.", conseil ?? $"Déclarez-la dans la section Variables, ex. {nom} : entier");
            if (proche != null) d.Avec(Correctif.Remplacer(p, nom, proche));
            // Si le nom est déjà déclaré entre-temps, le correctif se désactive de lui-même (voir Correctif.Calculer)
            if (!_routines.ContainsKey(cle)) d.Avec(Correctif.Declarer(nom, _texteTypeSuggere ?? _typeSuggere?.ToString() ?? "entier"));
            return null;
        }

        private void NoterModification(Symbole s)
        {
            if (_routine != null && s.Genre == GenreSymbole.Globale) _routine.GlobalesModifiees.Add(s);
        }

        /// <summary>Type d'une cible d'affectation ou de lecture, avec vérification qu'elle est modifiable.</summary>
        private TypeAlgo TypeCible(Expression cible, string action)
        {
            var t = TypeDe(cible);
            var racine = Racine(cible);
            if (racine?.Symbole != null)
            {
                if (racine.Symbole.Genre == GenreSymbole.Constante)
                    Erreur(cible.Position, $"Impossible de {action} « {racine.Nom} » : c'est une constante.");
                else
                    NoterModification(racine.Symbole);
            }
            if (cible is IndexExpr ix && TypeDe(ix.Objet).Genre == GenreType.Chaine)
                Erreur(cible.Position, "On ne peut pas modifier un caractère d'un texte directement.", "Reconstruisez le texte avec SousChaine et « + ».");
            return t;
        }

        public static VariableExpr Racine(Expression e) => e switch
        {
            VariableExpr v => v,
            IndexExpr i => Racine(i.Objet),
            ChampExpr c => Racine(c.Objet),
            _ => null
        };

        // ── Expressions ──────────────────────────────────────────────────────

        private TypeAlgo TypeDe(Expression e)
        {
            if (e.Type != null) return e.Type;
            e.Type = Calculer(e);
            return e.Type;
        }

        private TypeAlgo Calculer(Expression e)
        {
            switch (e)
            {
                case Litteral l:
                    return l.Valeur switch { int => TypeAlgo.Entier, double => TypeAlgo.Reel, string => TypeAlgo.Chaine, bool => TypeAlgo.Booleen, _ => TypeAlgo.Erreur };

                case VariableExpr v:
                {
                    var s = Resoudre(v.Nom, v.Position);
                    if (s == null) return TypeAlgo.Erreur;
                    v.Symbole = s;
                    return s.Type;
                }

                case IndexExpr ix:
                {
                    var tObj = TypeDe(ix.Objet);
                    foreach (var i in ix.Indices)
                    {
                        var ti = TypeDe(i);
                        if (!ti.EstErreur && ti.Genre != GenreType.Entier)
                            Erreur(i.Position, $"Un indice de tableau doit être un entier (ici : {ti}).",
                                ti.Genre == GenreType.Reel ? "Utilisez Ent(x) pour obtenir la partie entière." : null);
                    }
                    if (tObj.EstErreur) return TypeAlgo.Erreur;
                    if (tObj.Genre == GenreType.Chaine)
                    {
                        if (ix.Indices.Count != 1) Erreur(ix.Position, "Un texte ne s'indexe qu'avec un seul indice : texte[i].");
                        return TypeAlgo.Chaine;
                    }
                    if (!tObj.EstTableau)
                    {
                        Erreur(ix.Position, $"« {Texte(ix.Objet)} » n'est pas un tableau : on ne peut pas utiliser de crochets.");
                        return TypeAlgo.Erreur;
                    }
                    if (ix.Indices.Count != tObj.NbDimensions)
                    {
                        Erreur(ix.Position, $"« {Texte(ix.Objet)} » a {tObj.NbDimensions} dimension(s) : il faut {tObj.NbDimensions} indice(s), pas {ix.Indices.Count}.",
                            tObj.NbDimensions == 2 ? $"Exemple : {Texte(ix.Objet)}[i, j]" : null);
                        return TypeAlgo.Erreur;
                    }
                    return tObj.Element;
                }

                case ChampExpr c:
                {
                    var t = TypeDe(c.Objet);
                    if (t.EstErreur) return TypeAlgo.Erreur;
                    if (!t.EstStructure || t.Structure == null)
                    {
                        Erreur(c.Position, $"« {Texte(c.Objet)} » n'est pas une structure : « .{c.Champ} » est impossible.");
                        return TypeAlgo.Erreur;
                    }
                    int k = t.Structure.IndexChamp(c.Champ);
                    if (k < 0)
                    {
                        Erreur(c.Position, $"La structure « {t.Structure.Nom} » n'a pas de champ « {c.Champ} ».",
                            Suggestions.Proposer(c.Champ, t.Structure.Champs.Select(x => x.Nom))
                            ?? $"Champs disponibles : {string.Join(", ", t.Structure.Champs.Select(x => x.Nom))}.");
                        return TypeAlgo.Erreur;
                    }
                    c.IndexChamp = k;
                    return t.Structure.Champs[k].Type;
                }

                case AppelExpr a:
                    return TypeAppel(a, false);

                case UnaireExpr u:
                {
                    var t = TypeDe(u.Operande);
                    if (t.EstErreur) return t;
                    if (u.Operateur == "-")
                    {
                        if (!t.EstNumerique) { Erreur(u.Position, $"Le signe « - » s'applique à un nombre, pas à un {t}."); return TypeAlgo.Erreur; }
                        return t;
                    }
                    if (t.Genre != GenreType.Booleen) { Erreur(u.Position, $"« NON » s'applique à une condition (vrai/faux), pas à un {t}."); return TypeAlgo.Erreur; }
                    return TypeAlgo.Booleen;
                }

                case BinaireExpr b:
                    return TypeBinaire(b);
            }
            return TypeAlgo.Erreur;
        }

        private TypeAlgo TypeBinaire(BinaireExpr b)
        {
            var g = TypeDe(b.Gauche);
            var d = TypeDe(b.Droite);
            if (g.EstErreur || d.EstErreur) return TypeAlgo.Erreur;
            string op = b.Operateur;

            switch (op)
            {
                case "+":
                    if (g.Genre == GenreType.Chaine || d.Genre == GenreType.Chaine)
                    {
                        if (!g.EstScalaire || !d.EstScalaire) break;
                        b.Operateur = "&";   // concaténation
                        return TypeAlgo.Chaine;
                    }
                    goto case "-";
                case "-":
                case "*":
                    if (g.EstNumerique && d.EstNumerique)
                        return g.Genre == GenreType.Entier && d.Genre == GenreType.Entier ? TypeAlgo.Entier : TypeAlgo.Reel;
                    break;
                case "/":
                case "^":
                    if (g.EstNumerique && d.EstNumerique) return TypeAlgo.Reel;
                    break;
                case "div":
                    if (g.EstNumerique && d.EstNumerique)
                    {
                        if (g.Genre != GenreType.Entier || d.Genre != GenreType.Entier)
                            Erreur(b.Position, "« div » (division entière) s'applique à deux entiers.", "Pour une division décimale, utilisez « / ».");
                        return TypeAlgo.Entier;
                    }
                    break;
                case "mod":
                    if (g.EstNumerique && d.EstNumerique)
                        return g.Genre == GenreType.Entier && d.Genre == GenreType.Entier ? TypeAlgo.Entier : TypeAlgo.Reel;
                    break;
                case "&":
                    if (g.EstScalaire && d.EstScalaire) return TypeAlgo.Chaine;
                    break;
                case "=":
                case "<>":
                    if ((g.EstNumerique && d.EstNumerique) || (g.Genre == d.Genre && g.EstScalaire)) return TypeAlgo.Booleen;
                    break;
                case "<": case ">": case "<=": case ">=":
                    if ((g.EstNumerique && d.EstNumerique) || (g.Genre == GenreType.Chaine && d.Genre == GenreType.Chaine)) return TypeAlgo.Booleen;
                    break;
                case "et":
                case "ou":
                    if (g.Genre == GenreType.Booleen && d.Genre == GenreType.Booleen) return TypeAlgo.Booleen;
                    Erreur(b.Position, $"« {op.ToUpperInvariant()} » relie deux conditions (vrai/faux), mais ici on a {g} et {d}.",
                        "Exemple : (x > 0) ET (x < 10)");
                    return TypeAlgo.Erreur;
            }
            string nomOp = op == "&" ? "+" : op;
            string conseil = (g.Genre == GenreType.Chaine) != (d.Genre == GenreType.Chaine) && op != "+"
                ? "Pour convertir un texte en nombre : EnEntier(texte) ou EnReel(texte)." : null;
            Erreur(b.Position, $"Opération « {nomOp} » impossible entre un {g} et un {d}.", conseil);
            return TypeAlgo.Erreur;
        }

        private TypeAlgo TypeAppel(AppelExpr a, bool commeInstruction)
        {
            var argsTypes = a.Arguments.Select(TypeDe).ToArray();

            if (_routines.TryGetValue(Cle(a.Nom), out var r))
            {
                a.Routine = r;
                if (!commeInstruction && !r.EstFonction)
                {
                    Erreur(a.Position, $"« {r.Nom} » est une procédure : elle ne renvoie pas de valeur.", "Appelez-la seule sur une ligne, ou transformez-la en fonction.");
                    return TypeAlgo.Erreur;
                }
                if (a.Arguments.Count != r.Parametres.Count)
                {
                    Erreur(a.Position, $"« {r.Nom} » attend {r.Parametres.Count} argument(s), mais {a.Arguments.Count} sont donnés.",
                        $"Paramètres : {(r.Parametres.Count == 0 ? "aucun" : string.Join(", ", r.Parametres.Select(p => $"{p.Nom} : {p.Type}")))}");
                    return r.TypeRetour ?? TypeAlgo.Vide;
                }
                for (int i = 0; i < argsTypes.Length; i++)
                {
                    var tp = r.Parametres[i].Type;
                    var ta = argsTypes[i];
                    if (ta.EstErreur || tp.EstErreur) continue;
                    if (tp.EstTableau)
                    {
                        if (!ta.EstTableau || ta.NbDimensions != tp.NbDimensions || !ta.Element.MemeType(tp.Element))
                            Erreur(a.Arguments[i].Position, $"Le paramètre « {r.Parametres[i].Nom} » de « {r.Nom} » attend un {tp}, mais reçoit un {ta}.");
                        else if (r.Parametres[i].ParReference && Racine(a.Arguments[i])?.Symbole is Symbole st) NoterModification(st);
                        continue;
                    }
                    VerifierCompatible(tp, ta, a.Arguments[i].Position, $"le paramètre « {r.Parametres[i].Nom} » de « {r.Nom} »");
                    if (r.Parametres[i].ParReference)
                    {
                        var arg = a.Arguments[i];
                        var racine = Racine(arg);
                        if (!(arg is VariableExpr || arg is IndexExpr || arg is ChampExpr) || racine?.Symbole == null)
                            Erreur(arg.Position, $"« {r.Nom} » modifie son paramètre « {r.Parametres[i].Nom} » : il faut lui passer une variable, pas « {Texte(arg)} ».",
                                "Rangez d'abord la valeur dans une variable.");
                        else if (racine.Symbole.Genre == GenreSymbole.Constante)
                            Erreur(arg.Position, $"« {r.Nom} » modifie son paramètre « {r.Parametres[i].Nom} » : on ne peut pas lui passer la constante « {racine.Nom} ».");
                        else if (!tp.MemeType(ta))
                            Erreur(arg.Position, $"« {r.Nom} » modifie son paramètre « {r.Parametres[i].Nom} » de type {tp} : la variable passée doit être du même type (ici : {ta}).");
                        else NoterModification(racine.Symbole);
                    }
                }
                return r.TypeRetour ?? TypeAlgo.Vide;
            }

            var f = FonctionsIntegrees.Trouver(a.Nom);
            if (f == null)
            {
                var candidats = _routines.Values.Select(x => x.Nom).Concat(FonctionsIntegrees.Noms).Concat(new[] { "Ecrire", "Lire", "Afficher" });
                string proche = Suggestions.Meilleur(a.Nom, candidats);
                Erreur(a.Position, $"Fonction ou procédure « {a.Nom} » inconnue.",
                    (proche != null ? $"Vouliez-vous dire « {proche} » ?" : null) ?? "Vérifiez son nom, ou définissez-la avec « Fonction » ou « Procédure ».")
                    .Avec(proche != null ? Correctif.Remplacer(a.Position, a.Nom, proche) : null);
                return TypeAlgo.Erreur;
            }
            a.Integree = f;
            _prog.FonctionsUtilisees.Add(f.Nom);
            if (f.EstProcedure && !commeInstruction)
            {
                Erreur(a.Position, $"« {f.Nom} » est une instruction : elle ne renvoie pas de valeur.", $"Écrivez « {f.Nom}(…) » seul sur une ligne.");
                return TypeAlgo.Erreur;
            }
            if (f.SurTableau) return TypeStatistique(a, f, argsTypes);
            if (f.SurListe) return TypeFonctionListe(a, f, argsTypes);
            if (a.Arguments.Count < f.AriteMin || a.Arguments.Count > f.AriteMax)
            {
                string attendu = f.AriteMin == f.AriteMax ? $"{f.AriteMin}" : f.AriteMax >= 10 ? $"au moins {f.AriteMin}" : $"{f.AriteMin} ou {f.AriteMax}";
                Erreur(a.Position, $"« {f.Nom} » attend {attendu} argument(s), mais {a.Arguments.Count} sont donnés.", f.Description);
                return TypeAlgo.Erreur;
            }
            for (int i = 0; i < argsTypes.Length; i++)
            {
                var ta = argsTypes[i];
                if (ta.EstErreur) return TypeAlgo.Erreur;
                // Longueur(tableau) : nombre de cases (première dimension)
                if (f.Nom == "Longueur" && ta.EstTableau)
                {
                    if (!VerifierTailleConnue(a.Arguments[i], "« Longueur »")) return TypeAlgo.Erreur;
                    continue;
                }
                var attendu = f.TypeArgument(i);
                bool ok = attendu switch
                {
                    GenreType.Reel => ta.EstNumerique,
                    GenreType.Entier => ta.Genre == GenreType.Entier,
                    GenreType.Chaine => ta.Genre == GenreType.Chaine,
                    _ => ta.EstScalaire
                };
                if (!ok)
                {
                    string nomType = attendu switch { GenreType.Reel => "un nombre", GenreType.Entier => "un entier", GenreType.Chaine => "un texte", _ => "une valeur simple" };
                    Erreur(a.Arguments[i].Position, $"L'argument {i + 1} de « {f.Nom} » doit être {nomType} (ici : {ta}).", f.Description);
                    return TypeAlgo.Erreur;
                }
            }
            return f.TypeResultat(argsTypes);
        }

        /// <summary>Version 5 — Ajouter, Empiler, Depiler… : le premier argument est une liste, puis indices (entiers) et éléments.</summary>
        private TypeAlgo TypeFonctionListe(AppelExpr a, FonctionIntegree f, TypeAlgo[] argsTypes)
        {
            if (a.Arguments.Count != f.AriteMin)
            {
                Erreur(a.Position, $"« {f.Nom} » attend {f.AriteMin} argument(s), mais {a.Arguments.Count} sont donnés.", f.Description);
                return TypeAlgo.Erreur;
            }
            if (argsTypes.Any(t => t.EstErreur)) return TypeAlgo.Erreur;
            var tl = argsTypes[0];
            if (!tl.EstListe)
            {
                Erreur(a.Arguments[0].Position,
                    tl.EstTableau ? $"« {f.Nom} » agit sur une liste, or « {Texte(a.Arguments[0])} » est un tableau de taille fixe."
                                  : $"Le premier argument de « {f.Nom} » doit être une liste (ici : {tl}).",
                    $"Déclarez-la avec : {Texte(a.Arguments[0])} : liste de {(tl.EstTableau ? tl.Element?.ToString() : "entier")}");
                return TypeAlgo.Erreur;
            }
            if (!(a.Arguments[0] is VariableExpr))
            {
                Erreur(a.Arguments[0].Position, $"« {f.Nom} » attend le nom d'une liste.");
                return TypeAlgo.Erreur;
            }
            for (int i = 1; i < argsTypes.Length; i++)
            {
                var attendu = f.TypeArgument(i);
                if (attendu == GenreType.Entier && argsTypes[i].Genre != GenreType.Entier)
                {
                    Erreur(a.Arguments[i].Position, $"L'argument {i + 1} de « {f.Nom} » est une position : il doit être un entier (ici : {argsTypes[i]}).", f.Description);
                    return TypeAlgo.Erreur;
                }
                if (attendu == GenreType.Vide && !Compatible(tl.Element, argsTypes[i]))
                {
                    Erreur(a.Arguments[i].Position, $"« {Texte(a.Arguments[i])} » ({argsTypes[i]}) ne peut pas aller dans « {Texte(a.Arguments[0])} », une liste de {tl.Element}.", f.Description);
                    return TypeAlgo.Erreur;
                }
            }
            if (f.ModifieListe && Racine(a.Arguments[0])?.Symbole is Symbole s)
            {
                if (s.Genre == GenreSymbole.Constante) Erreur(a.Position, $"Impossible de modifier « {s.Nom} » : c'est une constante.");
                NoterModification(s);
                if (_routine != null && s.Genre == GenreSymbole.Parametre) _routine.ParametresModifiesParIntegrees.Add(s);
            }
            return f.TypeResultat(argsTypes);
        }

        /// <summary>Une valeur de type <paramref name="source"/> peut-elle être rangée dans une variable de type <paramref name="cible"/> ?</summary>
        private static bool Compatible(TypeAlgo cible, TypeAlgo source) =>
            cible != null && source != null && (cible.MemeType(source) || (cible.Genre == GenreType.Reel && source.Genre == GenreType.Entier));

        /// <summary>
        /// Statistiques sur un tableau (Somme, Moyenne, Mediane…) : Somme(t) porte sur tout le tableau, Somme(t, début, fin)
        /// sur les cases début à fin. La première forme est complétée ici en Somme(t, 0, Longueur(t) - 1) :
        /// l'interpréteur et les traducteurs ne voient que la seconde.
        /// </summary>
        private TypeAlgo TypeStatistique(AppelExpr a, FonctionIntegree f, TypeAlgo[] argsTypes)
        {
            string exemple = $"Exemple : {f.Nom}(notes) ou {f.Nom}(notes, 0, 4)";
            if (a.Arguments.Count != 1 && a.Arguments.Count != 3)
            {
                Erreur(a.Position, $"« {f.Nom} » attend un tableau, ou un tableau suivi des indices de début et de fin (ici : {a.Arguments.Count} argument(s)).", exemple);
                return TypeAlgo.Erreur;
            }
            if (argsTypes.Any(t => t.EstErreur)) return TypeAlgo.Erreur;
            var tt = argsTypes[0];
            if (!tt.EstTableau || tt.NbDimensions != 1 || tt.Element == null || !tt.Element.EstNumerique)
            {
                Erreur(a.Arguments[0].Position, $"Le premier argument de « {f.Nom} » doit être un tableau de nombres à une dimension (ici : {tt}).", exemple);
                return TypeAlgo.Erreur;
            }
            if (a.Arguments.Count == 1)
            {
                if (!VerifierTailleConnue(a.Arguments[0], $"« {f.Nom} »")) return TypeAlgo.Erreur;
                var pos = a.Arguments[0].Position;
                var longueur = new AppelExpr { Nom = "Longueur", Position = pos };
                longueur.Arguments.Add(a.Arguments[0]);
                a.Arguments.Add(new Litteral { Valeur = 0, Texte = "0", Position = pos });
                a.Arguments.Add(new BinaireExpr { Operateur = "-", Gauche = longueur, Droite = new Litteral { Valeur = 1, Texte = "1", Position = pos }, Position = pos });
                TypeDe(a.Arguments[1]);
                TypeDe(a.Arguments[2]);
            }
            else
            {
                for (int i = 1; i < 3; i++)
                    if (argsTypes[i].Genre != GenreType.Entier)
                    {
                        Erreur(a.Arguments[i].Position, $"L'argument {i + 1} de « {f.Nom} » est un indice : il doit être un entier (ici : {argsTypes[i]}).", exemple);
                        return TypeAlgo.Erreur;
                    }
            }
            return f.TypeResultat(new[] { tt });
        }

        /// <summary>Texte approximatif d'une expression, pour les messages.</summary>
        public static string Texte(Expression e) => e switch
        {
            Litteral l => l.Valeur is string s ? $"\"{s}\"" : l.Texte,
            VariableExpr v => v.Nom,
            IndexExpr i => $"{Texte(i.Objet)}[{string.Join(", ", i.Indices.Select(Texte))}]",
            ChampExpr c => $"{Texte(c.Objet)}.{c.Champ}",
            AppelExpr a => $"{a.Nom}({string.Join(", ", a.Arguments.Select(Texte))})",
            UnaireExpr u => u.Operateur == "-" ? "-" + Texte(u.Operande) : "NON " + Texte(u.Operande),
            TableauExpr t => "{" + string.Join(", ", t.Elements.Select(Texte)) + "}",
            BinaireExpr b => $"{Texte(b.Gauche)} {(b.Operateur == "&" ? "+" : b.Operateur)} {Texte(b.Droite)}",
            _ => "?"
        };
    }
}

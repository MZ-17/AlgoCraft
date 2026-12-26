using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using AlgoCraft.Core.Diagnostics;
using AlgoCraft.Core.Semantique;
using AlgoCraft.Core.Syntaxe;

namespace AlgoCraft.Core.Execution
{
    /// <summary>Ce que l'interpréteur demande à l'interface pour lire une valeur.</summary>
    public sealed class DemandeLecture
    {
        /// <summary>Ce qui est lu, tel qu'écrit dans le code : « age », « t[3] », « p.nom ».</summary>
        public string Cible { get; init; }
        public TypeAlgo Type { get; init; }
        /// <summary>Raison du refus de la saisie précédente (null au premier essai).</summary>
        public string Refus { get; init; }
        public int Ligne { get; init; }
    }

    /// <summary>Entrées-sorties de l'algorithme (console de l'application, fichiers de test…).</summary>
    public interface IEntreeSortie
    {
        /// <summary>Affiche du texte (il contient déjà ses retours à la ligne).</summary>
        void Ecrire(string texte);
        /// <summary>Renvoie le texte saisi, ou null si l'utilisateur annule.</summary>
        string Lire(DemandeLecture demande);
        /// <summary>Procédure « Pause » : attend que l'utilisateur continue (rien par défaut).</summary>
        void Pause() { }
        /// <summary>Procédures de dessin (TracerPoint, TracerSegment, EffacerDessin) : rien par défaut.</summary>
        void Dessiner(Trace trace) { }
    }

    /// <summary>Élément dessiné dans le repère de l'onglet Graphique.</summary>
    public sealed class Trace
    {
        public enum Forme { Point, Segment, Effacer }
        public Forme Genre { get; init; }
        public double X1 { get; init; }
        public double Y1 { get; init; }
        public double X2 { get; init; }
        public double Y2 { get; init; }
        /// <summary>Nom de couleur tel qu'écrit par l'élève (« rouge », "blue"…), ou null.</summary>
        public string Couleur { get; init; }
    }

    /// <summary>Entrées-sorties en mémoire : sortie accumulée, entrées fournies à l'avance (tests, traductions).</summary>
    public sealed class EntreeSortieMemoire : IEntreeSortie
    {
        private readonly Queue<string> _entrees;
        public StringBuilder Sortie { get; } = new StringBuilder();
        /// <summary>Éléments dessinés (tests).</summary>
        public List<Trace> Traces { get; } = new List<Trace>();
        public void Dessiner(Trace trace) { if (trace.Genre == Trace.Forme.Effacer) Traces.Clear(); else Traces.Add(trace); }
        public EntreeSortieMemoire(params string[] entrees) { _entrees = new Queue<string>(entrees ?? Array.Empty<string>()); }
        public void Ecrire(string texte) => Sortie.Append(texte);
        public string Lire(DemandeLecture d) => _entrees.Count > 0 ? _entrees.Dequeue() : null;
    }

    /// <summary>
    /// Interpréteur : exécute l'arbre d'un programme déjà vérifié par l'analyse sémantique.
    /// Les variables occupent des emplacements fixes (globales, puis un cadre par appel) : pas de recherche par nom.
    /// </summary>
    public sealed class MoteurExecution
    {
        private readonly Programme _prog;
        private readonly IEntreeSortie _es;
        private object[] _globales;
        private object[] _cadre;          // cadre de la routine en cours (null dans le programme principal)
        private Routine _routineCourante;
        private int _profondeur;
        private object _valeurRetour;
        private readonly Stopwatch _chrono = new Stopwatch();
        private long _compteurBoucles;

        // ── Version 5 : observation (pile d'appels, arbre des appels, accès aux tableaux, rejeu) ──
        private sealed class AppelEnCours
        {
            public Routine Routine;
            public object[] Cadre;
            public int Ligne;
            public string[] Cibles;   // paramètres par référence : texte de l'argument (« a », « t[i] »)
        }
        private readonly List<AppelEnCours> _pile = new List<AppelEnCours>();
        private NoeudAppel _noeudCourant;
        private int _nbNoeuds;
        /// <summary>Nombre maximal d'appels gardés dans l'arbre (une récursivité profonde en produit beaucoup).</summary>
        public int NoeudsMax { get; set; } = 3000;

        /// <summary>Nombre d'instructions exécutées depuis le début : le retour en arrière rejoue jusqu'à N - 1.</summary>
        public long CompteurInstructions { get; private set; }
        /// <summary>Construire l'arbre des appels (<see cref="ArbreAppels"/>) pendant l'exécution.</summary>
        public bool ObserverAppels { get; set; }
        /// <summary>Racine de l'arbre des appels : ses enfants sont les appels faits par le programme principal.</summary>
        public NoeudAppel ArbreAppels { get; private set; }
        /// <summary>Appelé à chaque lecture ou écriture d'une case de tableau (null : aucune surveillance, aucun coût).</summary>
        public Action<AccesTableau> SurAccesTableau { get; set; }

        /// <summary>Appelé avant chaque instruction (pas-à-pas, surlignage). Peut bloquer : le temps passé n'est pas compté.</summary>
        public Action<Instruction> AvantInstruction { get; set; }
        public CancellationToken Annulation { get; set; }
        /// <summary>Temps de calcul maximal avant d'arrêter une boucle sans fin (0 = illimité). Les saisies ne comptent pas.</summary>
        public double DureeMaxSecondes { get; set; } = 0;
        public int ProfondeurMax { get; set; } = 2000;
        /// <summary>Recopie dans la sortie la valeur lue (utile quand la saisie se fait dans une boîte de dialogue).</summary>
        public bool AfficherSaisies { get; set; }
        public bool Anglais { get; set; }
        public Random Hasard { get; set; } = new Random();
        /// <summary>
        /// Version 5 — dossier où LireFichier / EcrireFichier… travaillent (celui de l'algorithme enregistré).
        /// Null : les fonctions de fichiers expliquent qu'il faut d'abord enregistrer l'algorithme.
        /// </summary>
        public string DossierFichiers { get; set; }
        private AccesFichiers _fichiers;
        private AccesFichiers Fichiers => _fichiers ??= new AccesFichiers(DossierFichiers, Anglais);

        /// <summary>Une routine modifie-t-elle un tableau global ? (un tableau passé par valeur doit alors être copié
        /// même si la routine ne touche pas au paramètre, pour ne pas voir les modifications faites à l'original).</summary>
        private bool ModifieGlobales => _modifieGlobales ??= _prog.Routines.Any(r => r.GlobalesModifiees.Any(g => g.Type.EstTableau));
        private bool? _modifieGlobales;

        public MoteurExecution(Programme prog, IEntreeSortie es)
        {
            _prog = prog;
            _es = es;
        }

        /// <summary>
        /// Ce qui se passe après une instruction : on continue normalement, on quitte la routine (Retourne),
        /// on quitte la boucle (Sortir) ou on passe au tour suivant (Continuer).
        /// </summary>
        private enum Suite { Continuer, Retourner, SortirBoucle, TourSuivant }

        public void Executer()
        {
            _globales = new object[_prog.Globales.Count];
            foreach (var s in _prog.Globales) _globales[s.Index] = Valeurs.ParDefaut(s.Type);
            _cadre = null;
            _routineCourante = null;
            _profondeur = 0;
            _pile.Clear();
            CompteurInstructions = 0;
            ArbreAppels = new NoeudAppel { Routine = "", Arguments = "" };
            _noeudCourant = ArbreAppels;
            _nbNoeuds = 0;
            _chrono.Restart();
            ExecuterBloc(_prog.Corps);
        }

        // ── État visible (pas-à-pas) ─────────────────────────────────────────

        /// <summary>Variables visibles à l'instant présent : nom → « type = valeur ».</summary>
        public Dictionary<string, string> EtatVariables()
        {
            var etat = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (_globales == null) return etat;
            foreach (var s in _prog.Globales.Where(s => !s.Cache)) etat[s.Nom] = $"{s.Type} = {Afficher(_globales[s.Index])}";
            if (_routineCourante != null && _cadre != null)
                foreach (var s in _routineCourante.Symboles.Where(s => !s.Cache))
                {
                    var p = _routineCourante.Parametres.FirstOrDefault(x => x.Symbole == s);
                    string cible = (_cadre[s.Index] as ReferenceValeur)?.Cible;
                    string fleche = cible == null ? "" : " → " + cible;
                    string mode = p == null ? "" : p.ParReference
                        ? (Anglais ? $" (by reference{fleche})" : $" (par référence{fleche})")
                        : (Anglais ? " (by value)" : " (par valeur)");
                    etat[s.Nom] = $"{s.Type}{mode} = {Afficher(Lire(s))}";
                }
            return etat;
        }

        /// <summary>
        /// Version 5 — pile d'appels, du programme principal à la routine en cours. Chaque paramètre indique
        /// s'il est une copie (par valeur) ou un alias de l'original (par référence → « a »).
        /// </summary>
        public IReadOnlyList<CadreObserve> PileAppels()
        {
            var pile = new List<CadreObserve>();
            if (_globales == null) return pile;
            pile.Add(new CadreObserve
            {
                Routine = null,
                Variables = _prog.Globales.Where(s => !s.Cache).Select(s => Observer(s, _globales[s.Index], ModeVariable.Globale, null)).ToList()
            });
            foreach (var a in _pile)
            {
                var vars = new List<VariableObservee>();
                foreach (var s in a.Routine.Symboles.Where(s => !s.Cache))
                {
                    int k = a.Routine.Parametres.FindIndex(x => x.Symbole == s);
                    object v = a.Cadre[s.Index];
                    string cible = (v as ReferenceValeur)?.Cible ?? (k >= 0 ? a.Cibles[k] : null);
                    if (v is ReferenceValeur r) v = r.Lire();
                    var mode = k < 0 ? ModeVariable.Locale : a.Routine.Parametres[k].ParReference ? ModeVariable.ParReference : ModeVariable.ParValeur;
                    vars.Add(Observer(s, v, mode, mode == ModeVariable.ParReference ? cible : null));
                }
                pile.Add(new CadreObserve { Routine = a.Routine.Nom, LigneAppel = a.Ligne, Variables = vars });
            }
            return pile;
        }

        private VariableObservee Observer(Symbole s, object v, ModeVariable mode, string cible) => new VariableObservee
        {
            Nom = s.Nom, Type = s.Type.ToString(), Mode = mode, Cible = cible, Valeur = Afficher(v), Brute = v
        };

        private void SignalerCase(TableauValeur tab, int rang, int[] indices, bool ecriture, Position p)
        {
            var obs = SurAccesTableau;
            if (obs == null) return;
            _chrono.Stop();
            try { obs(new AccesTableau { Tableau = tab, Rang = rang, Indices = indices, Ecriture = ecriture, Valeur = tab.Cases[rang], Ligne = p.Ligne }); }
            finally { _chrono.Start(); }
        }

        /// <summary>Valeurs brutes des variables globales (visualisation des tableaux).</summary>
        public IReadOnlyDictionary<string, object> ValeursGlobales() =>
            _globales == null ? new Dictionary<string, object>() : _prog.Globales.ToDictionary(s => s.Nom, s => _globales[s.Index]);

        private string Afficher(object v) => v == null ? (Anglais ? "(not created yet)" : "(pas encore créé)") : v is string s ? $"\"{s}\"" : Valeurs.Formater(v, Anglais);

        // ── Instructions ─────────────────────────────────────────────────────

        private Suite ExecuterBloc(Bloc b)
        {
            var liste = b.Instructions;
            for (int i = 0; i < liste.Count; i++)
            {
                var suite = Executer(liste[i]);
                if (suite != Suite.Continuer) return suite;   // Retourne, Sortir ou Continuer : on remonte jusqu'à la boucle (ou la routine)
            }
            return Suite.Continuer;
        }

        private void Signaler(Instruction i)
        {
            CompteurInstructions++;
            if (Annulation.IsCancellationRequested) throw new OperationCanceledException(Annulation);
            var avant = AvantInstruction;
            if (avant == null) return;
            _chrono.Stop();
            try { avant(i); }
            finally { _chrono.Start(); }
            if (Annulation.IsCancellationRequested) throw new OperationCanceledException(Annulation);
        }

        private Suite Executer(Instruction instr)
        {
            Signaler(instr);
            switch (instr)
            {
                case Affectation a when a.Valeur is TableauExpr valeurs:
                    RemplirTableau(a, valeurs);
                    return Suite.Continuer;

                case Affectation a:
                    Affecter(a.Cible, Evaluer(a.Valeur));
                    return Suite.Continuer;

                case Ecriture e:
                {
                    var sb = new StringBuilder();
                    bool precedentTexte = true;
                    for (int k = 0; k < e.Elements.Count; k++)
                    {
                        var el = e.Elements[k];
                        bool estTexte = el is Litteral l && l.Valeur is string;
                        if (k > 0 && !estTexte && !precedentTexte) sb.Append(' ');   // Ecrire(a, b) affiche « 5 3 »
                        sb.Append(Valeurs.Formater(Evaluer(el), Anglais));
                        precedentTexte = estTexte;
                    }
                    sb.Append('\n');
                    _es.Ecrire(sb.ToString());
                    return Suite.Continuer;
                }

                case Lecture l:
                    foreach (var c in l.Cibles) Lire(c, l.Position);
                    return Suite.Continuer;

                case AppelInstruction ai:
                    Appeler(ai.Appel);
                    return Suite.Continuer;

                case Retour r:
                    _valeurRetour = r.Valeur != null ? Evaluer(r.Valeur) : null;
                    return Suite.Retourner;

                case Si s:
                    foreach (var br in s.Branches)
                        if (Condition(br.Condition)) return ExecuterBloc(br.Bloc);
                    return s.Sinon != null ? ExecuterBloc(s.Sinon) : Suite.Continuer;

                case TantQue t:
                    while (Condition(t.Condition))
                    {
                        Surveiller(t);
                        var suite = ExecuterBloc(t.Corps);
                        if (suite == Suite.Retourner) return Suite.Retourner;
                        if (suite == Suite.SortirBoucle) break;
                    }
                    return Suite.Continuer;

                case Repeter r:
                    while (true)
                    {
                        Surveiller(r);
                        var suite = ExecuterBloc(r.Corps);
                        if (suite == Suite.Retourner) return Suite.Retourner;
                        if (suite == Suite.SortirBoucle) break;
                        // « Continuer » mène, comme la fin normale du corps, au test du « Jusqu'à »
                        if (Condition(r.Condition)) break;
                    }
                    return Suite.Continuer;

                case Interruption it:
                    return it.Continuer ? Suite.TourSuivant : Suite.SortirBoucle;

                case Pour p:
                    return ExecuterPour(p);

                case Bloc b:
                    return ExecuterBloc(b);
            }
            throw new ErreurExecution(instr.Position, "Instruction non prise en charge par l'interpréteur.");
        }

        private Suite ExecuterPour(Pour p)
        {
            var sym = p.Compteur.Symbole;
            bool entier = sym.Type.Genre == GenreType.Entier;
            double debut = EnNombre(Evaluer(p.Debut), p.Debut.Position);
            double fin = EnNombre(Evaluer(p.Fin), p.Fin.Position);
            double pas;
            if (p.Pas != null)
            {
                pas = EnNombre(Evaluer(p.Pas), p.Pas.Position);
                if (pas == 0) throw new ErreurExecution(p.Pas.Position, "Le pas de la boucle Pour vaut 0 : la boucle ne s'arrêterait jamais.");
            }
            else pas = p.SensImplicite;   // sans « pas » : +1 (ou -1 pour « Pour i de 10 à 1 »)

            double v = debut;
            for (; pas > 0 ? v <= fin + 1e-9 : v >= fin - 1e-9; v += pas)
            {
                Surveiller(p);
                Ecrire(sym, entier ? (object)(int)v : v);
                var suite = ExecuterBloc(p.Corps);
                if (suite == Suite.Retourner) return Suite.Retourner;
                if (suite == Suite.SortirBoucle) return Suite.Continuer;   // le compteur garde sa valeur du moment, comme un « break » en C
                // Le compteur peut avoir été modifié dans la boucle : on repart de sa valeur
                v = EnNombre(Lire(sym), p.Compteur.Position);
            }
            // Comme en C, Java, C# et JavaScript : après la boucle, le compteur vaut la première valeur hors limites
            Ecrire(sym, entier ? (object)(int)v : v);
            return Suite.Continuer;
        }

        private void Surveiller(Instruction boucle)
        {
            if ((++_compteurBoucles & 1023) != 0) return;
            if (Annulation.IsCancellationRequested) throw new OperationCanceledException(Annulation);
            if (DureeMaxSecondes > 0 && _chrono.Elapsed.TotalSeconds > DureeMaxSecondes)
                throw new ErreurExecution(boucle.Position,
                    $"Boucle arrêtée après {DureeMaxSecondes:0} secondes de calcul : elle ne se termine probablement jamais.",
                    "Vérifiez que la condition finit par changer (variable modifiée dans la boucle).");
        }

        private bool Condition(Expression e)
        {
            var v = Evaluer(e);
            if (v is bool b) return b;
            throw new ErreurExecution(e.Position, $"Une condition doit valoir Vrai ou Faux, pas {Valeurs.Decrire(v)}.");
        }

        // ── Lecture ──────────────────────────────────────────────────────────

        private void Lire(Expression cible, Position p)
        {
            var type = cible.Type;
            string refus = null;
            for (int essai = 1; ; essai++)
            {
                _chrono.Stop();
                string saisie;
                try
                {
                    saisie = _es.Lire(new DemandeLecture { Cible = AnalyseurSemantique.Texte(cible), Type = type, Refus = refus, Ligne = p.Ligne });
                }
                finally { _chrono.Start(); }
                if (saisie == null) throw new OperationCanceledException("Lecture annulée par l'utilisateur.");

                if (EssayerConvertir(saisie, type, out object valeur, out refus))
                {
                    Affecter(cible, valeur);
                    if (AfficherSaisies) _es.Ecrire(Valeurs.Formater(valeur, Anglais) + "\n");
                    return;
                }
                if (essai >= 5)
                    throw new ErreurExecution(p, $"Saisie invalide pour « {AnalyseurSemantique.Texte(cible)} » : {refus}.");
            }
        }

        public static bool EssayerConvertir(string saisie, TypeAlgo type, out object valeur, out string refus)
        {
            valeur = null; refus = null;
            string s = saisie.Trim();
            switch (type.Genre)
            {
                case GenreType.Entier:
                    if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int i)) { valeur = i; return true; }
                    refus = long.TryParse(s, out _) ? "nombre trop grand pour un entier" : $"« {s} » n'est pas un nombre entier (ex. 12)";
                    return false;
                case GenreType.Reel:
                    if (double.TryParse(s.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double d)) { valeur = d; return true; }
                    refus = $"« {s} » n'est pas un nombre (ex. 3.5)";
                    return false;
                case GenreType.Booleen:
                    switch (Lexique.AnalyseurLexical.Normaliser(s))
                    {
                        case "vrai": case "true": case "1": case "oui": case "v": valeur = true; return true;
                        case "faux": case "false": case "0": case "non": case "f": valeur = false; return true;
                    }
                    refus = "Vrai ou Faux est attendu";
                    return false;
                default:
                    valeur = saisie;
                    return true;
            }
        }

        // ── Mémoire ──────────────────────────────────────────────────────────

        private object Lire(Symbole s)
        {
            switch (s.Genre)
            {
                case GenreSymbole.Constante: return s.ValeurConstante;
                case GenreSymbole.Globale: return _globales[s.Index];
                default:
                    object v = _cadre[s.Index];
                    return v is ReferenceValeur r ? r.Lire() : v;
            }
        }

        private void Ecrire(Symbole s, object v)
        {
            if (s.Genre == GenreSymbole.Globale) _globales[s.Index] = v;
            else if (_cadre[s.Index] is ReferenceValeur r) r.Ecrire(v);
            else _cadre[s.Index] = v;
        }

        /// <summary>
        /// Référence vers l'argument d'un paramètre S ou E/S : variable, case de tableau ou champ de structure
        /// de l'appelant. Les indices sont calculés une seule fois, au moment de l'appel (comme en C ou en Pascal).
        /// </summary>
        private ReferenceValeur Reference(Expression arg)
        {
            switch (arg)
            {
                case VariableExpr v:
                {
                    var s = v.Symbole;
                    if (s.Genre == GenreSymbole.Globale)
                    {
                        var g = _globales; int i = s.Index;
                        return new ReferenceValeur(() => g[i], x => g[i] = x, s.Nom);
                    }
                    var c = _cadre; int k = s.Index;
                    if (c[k] is ReferenceValeur deja) return deja;   // paramètre E/S transmis à son tour : même original
                    return new ReferenceValeur(() => c[k], x => c[k] = x, s.Nom);
                }
                case IndexExpr ix when ix.Objet.Type.Genre != GenreType.Chaine:
                {
                    var tab = TableauDe(ix.Objet);
                    int rang = tab.Rang(Indices(ix), ix.Position);
                    return new ReferenceValeur(() => tab.Cases[rang], x => tab.Cases[rang] = x, AnalyseurSemantique.Texte(ix));
                }
                case ChampExpr ch:
                {
                    var st = StructureDe(ch.Objet);
                    int k = ch.IndexChamp;
                    return new ReferenceValeur(() => st.Champs[k], x => st.Champs[k] = x, AnalyseurSemantique.Texte(ch));
                }
            }
            throw new ErreurExecution(arg.Position, $"« {AnalyseurSemantique.Texte(arg)} » ne peut pas être passé par référence : il faut une variable.");
        }

        private TableauValeur Tableau(VariableExpr v)
        {
            var s = v.Symbole;
            var existant = Lire(s) as TableauValeur;
            if (existant != null) return existant;

            // Création au premier accès : la taille peut dépendre d'une variable lue avant
            var dims = s.Type.Dimensions;
            if (s.Type.EstListe)
            {
                // Liste : vide au départ, elle grandit avec Ajouter / Empiler / Enfiler
                var liste = new TableauValeur(s.Nom, s.Type.Element, new[] { 0 });
                Ecrire(s, liste);
                return liste;
            }
            if (dims.Count == 0)
                throw new ErreurExecution(v.Position, $"Le tableau « {s.Nom} » n'a pas de taille.");
            var tailles = new int[dims.Count];
            for (int d = 0; d < dims.Count; d++)
            {
                double t = EnNombre(Evaluer(dims[d]), dims[d].Position);
                if (t < 1)
                    throw new ErreurExecution(v.Position,
                        $"Le tableau « {s.Nom} » aurait une taille de {Valeurs.FormaterReel(t)} au moment de sa première utilisation.",
                        $"Donnez d'abord une valeur à {AnalyseurSemantique.Texte(dims[d])} (par exemple avec Lire) avant d'utiliser « {s.Nom} ».");
                tailles[d] = (int)t;
            }
            TableauValeur tab;
            try { tab = new TableauValeur(s.Nom, s.Type.Element, tailles); }
            catch (InvalidOperationException ex) { throw new ErreurExecution(v.Position, ex.Message); }
            Ecrire(s, tab);
            return tab;
        }

        /// <summary>Tableau désigné par une expression (variable ou paramètre).</summary>
        private TableauValeur TableauDe(Expression e)
        {
            if (e is VariableExpr v) return Tableau(v);
            throw new ErreurExecution(e.Position, "Tableau attendu.");
        }

        /// <summary>« t &lt;- {1, 2, 3} » : toutes les valeurs sont calculées, puis rangées dans le tableau (modifié sur place).</summary>
        private void RemplirTableau(Affectation a, TableauExpr valeurs)
        {
            var type = a.Cible.Type;
            var cases = valeurs.Cases().Select(c => (c.Indices, Valeur: Valeurs.Copier(Convertir(Evaluer(c.Valeur), type.Element, c.Valeur.Position)))).ToList();
            var tab = TableauDe(a.Cible);
            if (type.EstListe)
            {
                tab.Vider();
                foreach (var c in cases) tab.Inserer(tab.Cases.Length, c.Valeur);
                return;
            }
            // Taille connue seulement à l'exécution (tableau[n]) : vérifiée ici
            var tailles = valeurs.Tailles(type.NbDimensions);
            for (int d = 0; d < tailles.Length; d++)
                if (tailles[d] != tab.Tailles[d])
                    throw new ErreurExecution(valeurs.Position, $"« {tab.Nom} » a {tab.Tailles[d]} case(s){(tailles.Length == 1 ? "" : $" (dimension {d + 1})")}, mais {tailles[d]} valeur(s) sont données.");
            foreach (var c in cases)
            {
                int rang = tab.Rang(c.Indices, a.Position);
                tab.Cases[rang] = c.Valeur;
                if (SurAccesTableau != null) SignalerCase(tab, rang, c.Indices, true, a.Position);
            }
        }

        private int[] Indices(IndexExpr ix)
        {
            var r = new int[ix.Indices.Count];
            for (int k = 0; k < r.Length; k++) r[k] = EnEntierIndice(Evaluer(ix.Indices[k]), ix.Indices[k].Position);
            return r;
        }

        /// <summary>Structure désignée par une expression, sans copie (pour lire ou modifier un champ).</summary>
        private StructureValeur StructureDe(Expression e)
        {
            object v = e switch
            {
                VariableExpr ve => Lire(ve.Symbole),
                IndexExpr ix => LireCase(ix),
                ChampExpr c => StructureDe(c.Objet).Champs[c.IndexChamp],
                AppelExpr a => Appeler(a),
                _ => Evaluer(e)
            };
            return v as StructureValeur ?? throw new ErreurExecution(e.Position, $"« {AnalyseurSemantique.Texte(e)} » n'est pas une structure.");
        }

        private object LireCase(IndexExpr ix)
        {
            var tab = TableauDe(ix.Objet);
            var indices = Indices(ix);
            int rang = tab.Rang(indices, ix.Position);
            if (SurAccesTableau != null) SignalerCase(tab, rang, indices, false, ix.Position);
            return tab.Cases[rang];
        }

        private void Affecter(Expression cible, object valeur)
        {
            var v = Convertir(valeur, cible.Type, cible.Position);
            switch (cible)
            {
                case VariableExpr ve:
                    Ecrire(ve.Symbole, v);
                    return;
                case IndexExpr ix:
                {
                    var tab = TableauDe(ix.Objet);
                    var indices = Indices(ix);
                    int rang = tab.Rang(indices, ix.Position);
                    tab.Cases[rang] = v;
                    if (SurAccesTableau != null) SignalerCase(tab, rang, indices, true, ix.Position);
                    return;
                }
                case ChampExpr c:
                    StructureDe(c.Objet).Champs[c.IndexChamp] = v;
                    return;
            }
            throw new ErreurExecution(cible.Position, "Cible d'affectation invalide.");
        }

        /// <summary>Conversion d'une valeur vers le type de sa destination (variable, paramètre, résultat).</summary>
        private object Convertir(object v, TypeAlgo t, Position p)
        {
            switch (t.Genre)
            {
                case GenreType.Entier:
                    if (v is int) return v;
                    if (v is double d)
                    {
                        // La partie décimale est tronquée, comme en C (7 / 2 → 3)
                        double tr = Math.Truncate(d);
                        if (double.IsNaN(d) || tr > int.MaxValue || tr < int.MinValue)
                            throw new ErreurExecution(p, $"La valeur {Valeurs.FormaterReel(d)} ne tient pas dans un entier.", "Utilisez une variable de type reel.");
                        return (int)tr;
                    }
                    break;
                case GenreType.Reel:
                    if (v is double) return v;
                    if (v is int i) return (double)i;
                    break;
                case GenreType.Chaine:
                    return v as string ?? Valeurs.Formater(v, Anglais);
                case GenreType.Booleen:
                    if (v is bool) return v;
                    break;
                case GenreType.Structure:
                    if (v is StructureValeur s) return s.Copier();
                    break;
                case GenreType.Tableau:
                    // Version 5 : t2 <- t1 copie le tableau (ou la liste) — avant, les deux noms partageaient les mêmes cases
                    if (v is TableauValeur tv) return tv.Copier();
                    break;
            }
            throw new ErreurExecution(p, $"Impossible de mettre {Valeurs.Decrire(v)} dans un emplacement de type {t}.");
        }

        // ── Appels ───────────────────────────────────────────────────────────

        private void ProcedureIntegree(AppelExpr a, object[] args)
        {
            double N(int k) => EnNombre(args[k], a.Arguments[k].Position);
            string C(int k) => k < args.Length ? args[k] as string : null;
            switch (a.Integree.Nom)
            {
                case "Pause":
                    _chrono.Stop();   // le temps d'attente ne compte pas dans la durée maximale
                    try { _es.Pause(); }
                    finally { _chrono.Start(); }
                    break;
                case "TracerPoint":
                    _es.Dessiner(new Trace { Genre = Trace.Forme.Point, X1 = N(0), Y1 = N(1), Couleur = C(2) });
                    break;
                case "TracerSegment":
                    _es.Dessiner(new Trace { Genre = Trace.Forme.Segment, X1 = N(0), Y1 = N(1), X2 = N(2), Y2 = N(3), Couleur = C(4) });
                    break;
                case "EffacerDessin":
                    _es.Dessiner(new Trace { Genre = Trace.Forme.Effacer });
                    break;
            }
        }

        /// <summary>Version 5 — listes, piles et files (la liste est modifiée sur place).</summary>
        private object OperationListe(AppelExpr a, object[] args)
        {
            var l = (TableauValeur)args[0];
            string nom = AnalyseurSemantique.Texte(a.Arguments[0]);
            object Element(int k) => Valeurs.Copier(Convertir(args[k], l.Element, a.Arguments[k].Position));
            int Position(int k, int max)
            {
                int i = EnEntierIndice(args[k], a.Arguments[k].Position);
                if (i < 0 || i > max)
                    throw new ErreurExecution(a.Arguments[k].Position,
                        Anglais ? $"Position {i} outside the list \"{nom}\" ({l.Cases.Length} element(s), positions 0 to {max})."
                                : $"Position {i} hors de la liste « {nom} » ({l.Cases.Length} élément(s), positions de 0 à {max}).");
                return i;
            }
            void PasVide(string quoi)
            {
                if (l.Cases.Length == 0)
                    throw new ErreurExecution(a.Position,
                        Anglais ? $"{a.Integree.Nom}: the {quoi} \"{nom}\" is empty." : $"{a.Integree.Nom} : la {quoi} « {nom} » est vide.",
                        Anglais ? $"Test it first: If Not IsEmpty({nom}) Then …" : $"Testez-la d'abord : Si Non EstVide({nom}) Alors …");
            }
            try
            {
                switch (a.Integree.Nom)
                {
                    case "Ajouter": case "Empiler": case "Enfiler": l.Inserer(l.Cases.Length, Element(1)); return null;
                    case "Inserer": l.Inserer(Position(1, l.Cases.Length), Element(2)); return null;
                    case "Supprimer": PasVide(Anglais ? "list" : "liste"); l.Retirer(Position(1, l.Cases.Length - 1)); return null;
                    case "Vider": l.Vider(); return null;
                    case "Depiler": PasVide(Anglais ? "stack" : "pile"); return l.Retirer(l.Cases.Length - 1);
                    case "Sommet": PasVide(Anglais ? "stack" : "pile"); return l.Cases[l.Cases.Length - 1];
                    case "Defiler": PasVide(Anglais ? "queue" : "file"); return l.Retirer(0);
                    case "Tete": PasVide(Anglais ? "queue" : "file"); return l.Cases[0];
                    case "EstVide": return l.Cases.Length == 0;
                    case "IndiceDe":
                    {
                        object x = Element(1);
                        for (int i = 0; i < l.Cases.Length; i++) if (Egal(l.Cases[i], x)) return i;
                        return -1;
                    }
                }
            }
            catch (InvalidOperationException ex) { throw new ErreurExecution(a.Position, ex.Message); }
            throw new ErreurExecution(a.Position, $"« {a.Integree.Nom} » inconnue.");
        }

        /// <summary>Version 5 — fichiers texte, limités au dossier de l'algorithme (voir <see cref="AccesFichiers"/>).</summary>
        private object OperationFichier(AppelExpr a, object[] args)
        {
            string nom = Valeurs.Formater(args[0]);
            var p = a.Arguments[0].Position;
            switch (a.Integree.Nom)
            {
                case "LireFichier": return Fichiers.Lire(nom, p);
                case "LignesFichier":
                {
                    var lignes = Fichiers.Lignes(nom, p);
                    var l = new TableauValeur("lignes", TypeAlgo.Chaine, new[] { 0 });
                    foreach (var ligne in lignes) l.Inserer(l.Cases.Length, ligne);
                    return l;
                }
                case "EcrireFichier": Fichiers.Ecrire(nom, Valeurs.Formater(args[1]), false, p); return null;
                case "AjouterFichier": Fichiers.Ecrire(nom, Valeurs.Formater(args[1]), true, p); return null;
                case "FichierExiste": return Fichiers.Existe(nom, p);
            }
            throw new ErreurExecution(a.Position, $"« {a.Integree.Nom} » inconnue.");
        }

        private object Appeler(AppelExpr a)
        {
            if (a.Integree != null)
            {
                var args = new object[a.Arguments.Count];
                for (int k = 0; k < args.Length; k++) args[k] = Evaluer(a.Arguments[k]);
                if (a.Integree.SurListe) return OperationListe(a, args);
                if (a.Integree.SurFichier) return OperationFichier(a, args);
                if (a.Integree.EstProcedure) { ProcedureIntegree(a, args); return null; }
                return Integrees.Appeler(a.Integree, args, a, Hasard);
            }

            var r = a.Routine;
            if (++_profondeur > ProfondeurMax || !System.Runtime.CompilerServices.RuntimeHelpers.TryEnsureSufficientExecutionStack())
            {
                _profondeur = 0;
                throw new ErreurExecution(a.Position, $"Trop d'appels imbriqués de « {r.Nom} » : récursivité sans condition d'arrêt ?",
                    "Vérifiez qu'un cas de base (Si …) arrête les appels récursifs.");
            }

            // Les arguments sont évalués dans le contexte de l'appelant, avant de changer de cadre
            var cadre = new object[r.Symboles.Count];
            for (int k = 0; k < r.Parametres.Count; k++)
            {
                var param = r.Parametres[k];
                var arg = a.Arguments[k];
                if (param.ParReference)
                {
                    // S ou E/S : la routine agit directement sur la variable de l'appelant
                    if (param.Type.EstTableau) cadre[k] = TableauDe(arg);   // le tableau lui-même (pas de copie)
                    else cadre[k] = Reference(arg);
                }
                else if (param.Type.EstTableau)
                {
                    // Passage par valeur d'un tableau : la routine reçoit sa propre copie dès qu'elle peut la modifier
                    var tab = TableauDe(arg);
                    cadre[k] = param.Modifie || ModifieGlobales ? tab.Copier(param.Nom) : tab;
                }
                else cadre[k] = Convertir(Evaluer(arg), param.Type, arg.Position);   // copie (structures comprises)
            }
            for (int k = r.Parametres.Count; k < cadre.Length; k++) cadre[k] = Valeurs.ParDefaut(r.Symboles[k].Type);

            // Observation : pile d'appels et arbre des appels
            var cibles = new string[r.Parametres.Count];
            for (int k = 0; k < cibles.Length; k++)
                if (r.Parametres[k].ParReference) cibles[k] = AnalyseurSemantique.Texte(a.Arguments[k]);
            _pile.Add(new AppelEnCours { Routine = r, Cadre = cadre, Ligne = a.Position.Ligne, Cibles = cibles });
            NoeudAppel noeud = null, noeudParent = _noeudCourant;
            if (ObserverAppels && _nbNoeuds < NoeudsMax && _noeudCourant != null)
            {
                _nbNoeuds++;
                var args = new List<string>();
                for (int k = 0; k < r.Parametres.Count; k++)
                {
                    object v = cadre[k];
                    args.Add(r.Parametres[k].ParReference
                        ? $"{r.Parametres[k].Nom} → {cibles[k]}"
                        : $"{r.Parametres[k].Nom} = {Afficher(v)}");
                }
                noeud = new NoeudAppel { Routine = r.Nom, Arguments = string.Join(", ", args), Ligne = a.Position.Ligne, Profondeur = _pile.Count, Parent = _noeudCourant };
                _noeudCourant.Enfants.Add(noeud);
                _noeudCourant = noeud;
            }

            var ancienCadre = _cadre; var ancienneRoutine = _routineCourante;
            _cadre = cadre; _routineCourante = r;
            object resultat = null;
            try
            {
                _valeurRetour = null;
                bool retour = ExecuterBloc(r.Corps) == Suite.Retourner;
                if (!r.EstFonction) return null;   // les paramètres S et E/S ont déjà modifié l'appelant
                if (!retour || _valeurRetour == null)
                    throw new ErreurExecution(r.Position, $"La fonction « {r.Nom} » s'est terminée sans « Retourne ».",
                        "Chaque chemin de la fonction doit se terminer par « Retourne valeur ».");
                resultat = Convertir(_valeurRetour, r.TypeRetour, a.Position);
                return resultat;
            }
            finally
            {
                _cadre = ancienCadre; _routineCourante = ancienneRoutine;
                _profondeur--;
                if (_pile.Count > 0) _pile.RemoveAt(_pile.Count - 1);
                if (noeud != null)
                {
                    noeud.Termine = true;
                    if (resultat != null) noeud.Resultat = Afficher(resultat);
                }
                _noeudCourant = noeudParent;
            }
        }

        // ── Expressions ──────────────────────────────────────────────────────

        public object Evaluer(Expression e)
        {
            switch (e)
            {
                case Litteral l: return l.Valeur;
                case VariableExpr v:
                    return v.Symbole.Type.EstTableau ? Tableau(v) : Lire(v.Symbole);
                case BinaireExpr b: return Binaire(b);
                case IndexExpr ix:
                    if (ix.Objet.Type.Genre == GenreType.Chaine)
                    {
                        string s = (string)Evaluer(ix.Objet);
                        int i = EnEntierIndice(Evaluer(ix.Indices[0]), ix.Indices[0].Position);
                        if (i < 0 || i >= s.Length)
                            throw new ErreurExecution(ix.Position, $"Indice {i} hors du texte (longueur {s.Length}, indices de 0 à {s.Length - 1}).");
                        return s[i].ToString();
                    }
                    return LireCase(ix);
                case ChampExpr c: return StructureDe(c.Objet).Champs[c.IndexChamp];
                case AppelExpr a: return Appeler(a);
                case UnaireExpr u:
                {
                    var x = Evaluer(u.Operande);
                    if (u.Operateur == "non") return !(bool)x;
                    if (x is int i) return Verifier(-(long)i, u.Position);
                    return -(double)x;
                }
            }
            throw new ErreurExecution(e.Position, "Expression non prise en charge.");
        }

        private object Binaire(BinaireExpr b)
        {
            string op = b.Operateur;
            if (op == "et") return (bool)Evaluer(b.Gauche) && (bool)Evaluer(b.Droite);   // évaluation paresseuse
            if (op == "ou") return (bool)Evaluer(b.Gauche) || (bool)Evaluer(b.Droite);

            object g = Evaluer(b.Gauche), d = Evaluer(b.Droite);
            switch (op)
            {
                case "&": return Valeurs.Formater(g, Anglais) + Valeurs.Formater(d, Anglais);
                case "+":
                    if (g is int a1 && d is int b1) return Verifier((long)a1 + b1, b.Position);
                    return Num(g) + Num(d);
                case "-":
                    if (g is int a2 && d is int b2) return Verifier((long)a2 - b2, b.Position);
                    return Num(g) - Num(d);
                case "*":
                    if (g is int a3 && d is int b3) return Verifier((long)a3 * b3, b.Position);
                    return Num(g) * Num(d);
                case "/":
                {
                    double den = Num(d);
                    if (den == 0) throw new ErreurExecution(b.Position, "Division par zéro.", b.Droite is Litteral ? null : $"Au moment du calcul, « {AnalyseurSemantique.Texte(b.Droite)} » vaut 0.");
                    return Num(g) / den;
                }
                case "div":
                {
                    if (g is int a4 && d is int b4)
                    {
                        if (b4 == 0) throw new ErreurExecution(b.Position, "Division entière par zéro.");
                        return Verifier((long)a4 / b4, b.Position);
                    }
                    double den = Num(d);
                    if (den == 0) throw new ErreurExecution(b.Position, "Division entière par zéro.");
                    return (int)Math.Truncate(Num(g) / den);
                }
                case "mod":
                {
                    if (g is int a5 && d is int b5)
                    {
                        if (b5 == 0) throw new ErreurExecution(b.Position, "Reste d'une division par zéro (mod 0).");
                        return a5 % b5;
                    }
                    double den = Num(d);
                    if (den == 0) throw new ErreurExecution(b.Position, "Reste d'une division par zéro (mod 0).");
                    return Num(g) % den;
                }
                case "^": return Math.Pow(Num(g), Num(d));
                case "=": return Egal(g, d);
                case "<>": return !Egal(g, d);
                case "<": return Comparer(g, d) < 0;
                case ">": return Comparer(g, d) > 0;
                case "<=": return Comparer(g, d) <= 0;
                case ">=": return Comparer(g, d) >= 0;
            }
            throw new ErreurExecution(b.Position, $"Opérateur « {op} » non pris en charge.");
        }

        private static bool Egal(object g, object d)
        {
            if ((g is int || g is double) && (d is int || d is double)) return Num(g) == Num(d);
            return Equals(g, d);
        }

        private static int Comparer(object g, object d)
        {
            if (g is string sg && d is string sd) return string.CompareOrdinal(sg, sd);
            return Num(g).CompareTo(Num(d));
        }

        private static double Num(object v) => v is int i ? i : (double)v;

        private static object Verifier(long r, Position p)
        {
            if (r > int.MaxValue || r < int.MinValue)
                throw new ErreurExecution(p, $"Dépassement de capacité : le résultat ({r}) dépasse les limites d'un entier (±2 147 483 647).",
                    "Pour de très grands nombres, utilisez le type reel.");
            return (int)r;
        }

        internal static double EnNombre(object v, Position p)
        {
            if (v is int i) return i;
            if (v is double d) return d;
            throw new ErreurExecution(p, $"Un nombre est attendu, pas {Valeurs.Decrire(v)}.");
        }

        private static int EnEntierIndice(object v, Position p)
        {
            if (v is int i) return i;
            double d = EnNombre(v, p);
            if (Math.Abs(d - Math.Round(d)) > 1e-9) throw new ErreurExecution(p, $"Indice de tableau non entier : {Valeurs.FormaterReel(d)}.");
            return (int)Math.Round(d);
        }
    }
}

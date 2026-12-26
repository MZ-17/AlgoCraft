using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using AlgoCraft.Core.Semantique;
using AlgoCraft.Core.Syntaxe;

namespace AlgoCraft.Core.Generation
{
    /// <summary>Traduction d'un programme vérifié vers un langage cible.</summary>
    public interface IGenerateurCode
    {
        /// <summary>Nom affiché : « Python », « C », « C# »…</summary>
        string Langage { get; }
        /// <summary>Extension de fichier, point compris : « .py ».</summary>
        string Extension { get; }
        string Generer(Programme programme);
    }

    /// <summary>
    /// Base commune des générateurs : écriture indentée, noms valides dans le langage cible,
    /// priorités des opérateurs, analyse des boucles et des tableaux de taille variable.
    /// Chaque générateur ne décrit que ce qui est propre à son langage.
    /// </summary>
    public abstract partial class GenerateurCode : IGenerateurCode
    {
        public abstract string Langage { get; }
        public abstract string Extension { get; }

        protected Programme Prog;
        protected Routine RoutineCourante;
        /// <summary>Fonctions d'aide à inclure dans le code produit (« texte », « lire_entier »…).</summary>
        protected readonly HashSet<string> Aides = new HashSet<string>();
        private StringBuilder _sb = new StringBuilder();
        protected int Niveau;
        protected virtual string Retrait => "    ";

        public string Generer(Programme programme)
        {
            if (programme == null) throw new ArgumentNullException(nameof(programme));
            Prog = programme;
            Aides.Clear();
            Biblio.Clear();
            _noms.Clear();
            OublierVerifications();
            RecenserValeursDeclarees();
            _sb = new StringBuilder();
            Niveau = 0;
            CalculerUsages();
            RepartirCommentaires();
            GenererProgramme();
            return _sb.ToString().TrimEnd() + Environment.NewLine;
        }

        protected abstract void GenererProgramme();

        // ── Écriture ─────────────────────────────────────────────────────────

        protected void L(string ligne = "")
        {
            if (ligne.Length == 0) { _sb.AppendLine(); return; }
            for (int i = 0; i < Niveau; i++) _sb.Append(Retrait);
            _sb.AppendLine(ligne);
        }

        protected void Indenter(Action contenu) { Niveau++; try { contenu(); } finally { Niveau--; } }

        /// <summary>Aides de la <see cref="Bibliotheque"/> utilisées (Pgcd, lois de probabilité, statistiques…).</summary>
        protected readonly HashSet<string> Biblio = new HashSet<string>();

        /// <summary>Écrit le code des aides de la bibliothèque utilisées.</summary>
        private protected void EcrireBibliotheque(Bibliotheque.Langue langue)
        {
            if (Biblio.Count == 0) return;
            foreach (var ligne in Bibliotheque.Code(langue, Biblio)) L(ligne);
            L();
        }

        /// <summary>
        /// Procédures de dessin (TracerPoint, TracerSegment, EffacerDessin) : le repère n'existe que dans AlgoCraft.
        /// La traduction garde l'appel en commentaire (le programme traduit affiche exactement la même chose).
        /// </summary>
        /// <summary>
        /// Version 5 — raison pour laquelle ce programme ne peut pas être traduit dans ce langage (null : traduisible).
        /// Exemple : les listes de taille variable n'existent pas en C.
        /// </summary>
        public virtual string NonPrisEnCharge(Programme p) => null;

        /// <summary>Le programme utilise-t-il une liste (variable, paramètre, ou résultat de LignesFichier) ?</summary>
        protected static bool UtiliseListes(Programme p) =>
            p.Globales.Concat(p.Routines.SelectMany(r => r.Symboles)).Any(s => s.Type.EstListe) || p.FonctionsUtilisees.Contains("LignesFichier");

        /// <summary>Version 5 — fonction de liste ou de fichier écrite seule sur une ligne : traduite comme une instruction.</summary>
        protected static bool EstInstructionListeOuFichier(AppelExpr a) => a.Integree != null && (a.Integree.SurListe || a.Integree.SurFichier);

        protected string LigneDessin(AppelExpr a) =>
            $"{MarqueCommentaire} {AnalyseurSemantique.Texte(a)} : dessin visible dans l'onglet Graphique d'AlgoCraft";

        // ── Commentaires de l'élève ──────────────────────────────────────────
        //
        // Chaque commentaire du pseudo-code est rattaché au bloc le plus intérieur qui le contient (corps d'un
        // Si, d'une boucle, d'une routine, du programme), puis réécrit dans le code traduit juste avant
        // l'instruction qui le suit dans ce bloc. Un commentaire placé avant une routine (sa description) va en
        // tête du corps de cette routine ; ceux des sections Variables / Constantes, en tête du programme principal.

        /// <summary>Marque de commentaire du langage cible.</summary>
        protected virtual string MarqueCommentaire => "//";

        private readonly Dictionary<Bloc, List<Commentaire>> _commentaires = new Dictionary<Bloc, List<Commentaire>>(ReferenceEqualityComparer.Instance);

        private void RepartirCommentaires()
        {
            _commentaires.Clear();
            if (Prog.Commentaires.Count == 0) return;
            var blocs = new List<Bloc>();
            void Collecter(Noeud n)
            {
                if (n is Bloc b) blocs.Add(b);
                foreach (var e in Enfants(n)) if (e is Instruction) Collecter(e);
            }
            Collecter(Prog.Corps);
            foreach (var r in Prog.Routines) Collecter(r.Corps);

            foreach (var c in Prog.Commentaires)
            {
                Bloc proprietaire = null;
                foreach (var b in blocs)
                    if (b.LigneDebut <= c.Ligne && c.Ligne <= b.LigneFin
                        && (proprietaire == null || b.LigneFin - b.LigneDebut < proprietaire.LigneFin - proprietaire.LigneDebut))
                        proprietaire = b;
                if (proprietaire == null)
                {
                    // Hors de tout bloc : la routine qui suit (sa description), sinon le programme principal
                    var suivante = Prog.Routines.Where(r => r.Position.Ligne > c.Ligne).OrderBy(r => r.Position.Ligne).FirstOrDefault();
                    bool principalAvant = Prog.Corps.LigneDebut > c.Ligne && (suivante == null || Prog.Corps.LigneDebut < suivante.Position.Ligne);
                    proprietaire = suivante != null && !principalAvant ? suivante.Corps : Prog.Corps;
                }
                if (!_commentaires.TryGetValue(proprietaire, out var liste)) _commentaires[proprietaire] = liste = new List<Commentaire>();
                liste.Add(c);
            }
        }

        /// <summary>Écrit les commentaires du bloc placés avant la ligne donnée (ou sur cette ligne, en fin d'instruction).</summary>
        protected void CommentairesAvant(Bloc b, int ligne)
        {
            if (b == null || !_commentaires.TryGetValue(b, out var liste)) return;
            while (liste.Count > 0 && (liste[0].Ligne < ligne || liste[0].Ligne == ligne && liste[0].FinDeLigne))
            {
                L(MarqueCommentaire + " " + liste[0].Texte);
                liste.RemoveAt(0);
            }
        }

        /// <summary>Écrit les commentaires restants du bloc (placés après sa dernière instruction).</summary>
        protected void CommentairesFin(Bloc b) => CommentairesAvant(b, int.MaxValue);

        /// <summary>Vrai si le bloc a des commentaires à écrire (un bloc Python vide en a besoin pour savoir s'il faut « pass »).</summary>
        protected bool ACommentaires(Bloc b) => b != null && _commentaires.TryGetValue(b, out var l) && l.Count > 0;

        /// <summary>Parcourt les instructions d'un bloc en replaçant les commentaires de l'élève.</summary>
        protected void Parcourir(Bloc b, Action<Instruction> instruction)
        {
            foreach (var i in b.Instructions)
            {
                CommentairesAvant(b, i.Position.Ligne);
                instruction(i);
            }
            CommentairesFin(b);
        }

        /// <summary>Écrit dans un tampon séparé (pour placer après coup les en-têtes qui dépendent du contenu).</summary>
        protected string Capturer(Action contenu)
        {
            var ancien = _sb; int niveau = Niveau;
            _sb = new StringBuilder();
            try { contenu(); return _sb.ToString(); }
            finally { _sb = ancien; Niveau = niveau; }
        }

        protected void Brut(string texte) => _sb.Append(texte);

        // ── Noms ─────────────────────────────────────────────────────────────

        private readonly Dictionary<object, string> _noms = new Dictionary<object, string>(ReferenceEqualityComparer.Instance);

        /// <summary>Mots réservés du langage cible (un nom identique reçoit un « _ » final).</summary>
        protected abstract ISet<string> MotsReserves { get; }
        protected virtual bool SensibleCasseReserves => true;

        protected string Assainir(string nom)
        {
            var d = nom.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (char c in d)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                sb.Append(c < 128 && (char.IsLetterOrDigit(c) || c == '_') ? c : '_');
            }
            if (sb.Length == 0 || char.IsDigit(sb[0])) sb.Insert(0, '_');
            string r = sb.ToString();
            bool reserve = SensibleCasseReserves ? MotsReserves.Contains(r) : MotsReserves.Contains(r.ToLowerInvariant());
            return reserve || NomsAides.Contains(r) ? r + "_" : r;
        }

        /// <summary>Noms des fonctions d'aide générées : une variable ne doit pas les masquer.</summary>
        protected virtual ISet<string> NomsAides => new HashSet<string>();

        protected string Nom(Symbole s) => NomPour(s, s.Nom);
        protected string Nom(Routine r) => NomPour(r, r.Nom);
        protected string Nom(StructureDef s) => NomPour(s, s.Nom);
        protected string NomChamp(StructureDef s, int k) => NomPour(s.Champs[k], s.Champs[k].Nom);

        private string NomPour(object cle, string nom)
        {
            if (!_noms.TryGetValue(cle, out var r)) { r = Assainir(nom); _noms[cle] = r; }
            return r;
        }

        // ── Expressions : priorités ──────────────────────────────────────────

        protected const int P_OU = 1, P_ET = 2, P_NON = 3, P_CMP = 4, P_ADD = 5, P_MUL = 6, P_UNAIRE = 7, P_PUIS = 8, P_ATOME = 9;

        protected readonly struct R
        {
            public readonly string T; public readonly int P;
            public R(string t, int p) { T = t; P = p; }
            public override string ToString() => T;
        }

        protected static string Par(R r, int min) => r.P < min ? "(" + r.T + ")" : r.T;

        protected abstract R Expr(Expression e);
        protected string E(Expression e) => Expr(e).T;

        protected static int PrioriteComparaison(string op) => P_CMP;

        protected static bool EstEntier(Expression e) => e.Type?.Genre == GenreType.Entier;
        protected static bool EstReel(Expression e) => e.Type?.Genre == GenreType.Reel;
        protected static bool EstChaine(Expression e) => e.Type?.Genre == GenreType.Chaine;
        protected static bool EstBooleen(Expression e) => e.Type?.Genre == GenreType.Booleen;

        protected static string Reel(double d)
        {
            string s = d.ToString("R", CultureInfo.InvariantCulture);
            if (s.Contains('E')) s = s.Replace("E", "e");
            return s.Contains('.') || s.Contains('e') || s.Contains("Infinity") || s.Contains("NaN") ? s : s + ".0";
        }

        /// <summary>Littéral réel conservant l'écriture de l'élève quand c'est possible (« 0.5 » plutôt que « 0.5000000001 »).</summary>
        protected static string LitteralReel(Litteral l)
        {
            if (l.Texte != null && double.TryParse(l.Texte, NumberStyles.Float, CultureInfo.InvariantCulture, out _))
                return l.Texte.Contains('.') || l.Texte.Contains('e') || l.Texte.Contains('E') ? l.Texte : l.Texte + ".0";
            return Reel((double)l.Valeur);
        }

        /// <summary>Texte entre guillemets doubles, avec les échappements courants (\" \\ \n \t).</summary>
        protected static string ChaineC(string s)
        {
            var sb = new StringBuilder("\"");
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\t': sb.Append("\\t"); break;
                    case '\r': sb.Append("\\r"); break;
                    default: sb.Append(c); break;
                }
            }
            return sb.Append('"').ToString();
        }

        // ── Boucles Pour ─────────────────────────────────────────────────────

        /// <summary>Sens de la boucle : +1, -1, ou 0 si le pas est une expression dont le signe est inconnu.</summary>
        protected static int Sens(Pour p)
        {
            if (p.Pas == null) return p.SensImplicite;
            if (p.Pas is Litteral l) return Convert.ToDouble(l.Valeur, CultureInfo.InvariantCulture) > 0 ? 1 : -1;
            return 0;
        }

        /// <summary>Valeur absolue du pas quand elle est connue (« 2 » pour « pas -2 »), sinon null.</summary>
        protected string PasAbsolu(Pour p)
        {
            if (p.Pas == null) return "1";
            if (p.Pas is Litteral l)
            {
                if (l.Valeur is int i) return Math.Abs(i).ToString(CultureInfo.InvariantCulture);
                return Reel(Math.Abs((double)l.Valeur));
            }
            return null;
        }

        /// <summary>Vrai si la routine modifie ce paramètre passé par valeur (il faut alors en passer une copie).</summary>
        protected static bool ParametreModifie(Routine r, int k) =>
            !r.Parametres[k].ParReference && (r.Parametres[k].Modifie || Modifie(r.Corps, r.Parametres[k].Symbole));

        /// <summary>Tableau passé par valeur que la routine modifie : il faut lui en passer une copie.</summary>
        protected static bool TableauACopier(Routine r, int k) => r.Parametres[k].Type.EstTableau && ParametreModifie(r, k);

        /// <summary>Paramètres qu'une procédure modifie : leur nouvelle valeur revient à l'appelant.</summary>
        protected static List<Parametre> ParametresReference(Routine r) =>
            r == null || r.EstFonction ? new List<Parametre>() : r.Parametres.Where(EstRendu).ToList();

        /// <summary>Paramètre S ou E/S dont la nouvelle valeur doit être rendue à l'appelant dans les langages sans
        /// passage par référence (Python, Java, JavaScript). Un tableau n'en fait pas partie : il est partagé.</summary>
        protected static bool EstRendu(Parametre p) => p.ParReference && !p.Type.EstTableau;

        protected static bool EstParametreReference(Symbole s) =>
            s?.Genre == GenreSymbole.Parametre && s.Routine != null && !s.Routine.EstFonction &&
            s.Routine.Parametres.Any(p => p.Symbole == s && p.ParReference && !p.Type.EstTableau);

        /// <summary>Vrai si le compteur est modifié dans le corps de la boucle.</summary>
        protected static bool CompteurModifie(Pour p) => Modifie(p.Corps, p.Compteur.Symbole);

        protected static bool Modifie(Instruction i, Symbole s) => i switch
        {
            Bloc b => b.Instructions.Any(x => Modifie(x, s)),
            Affectation a => AnalyseurSemantique.Racine(a.Cible)?.Symbole == s,
            Lecture l => l.Cibles.Any(c => AnalyseurSemantique.Racine(c)?.Symbole == s),
            Si si => si.Branches.Any(br => Modifie(br.Bloc, s)) || (si.Sinon != null && Modifie(si.Sinon, s)),
            Pour p => p.Compteur.Symbole == s || Modifie(p.Corps, s),
            TantQue t => Modifie(t.Corps, s),
            Repeter r => Modifie(r.Corps, s),
            AppelInstruction ai => ai.Appel.Routine != null && ai.Appel.Routine.Parametres.Count == ai.Appel.Arguments.Count &&
                ai.Appel.Routine.Parametres.Where((p, k) => p.ParReference && AnalyseurSemantique.Racine(ai.Appel.Arguments[k])?.Symbole == s).Any(),
            _ => false
        };

        /// <summary>
        /// Vrai si le compteur est utilisé ailleurs que dans les boucles Pour dont il est le compteur
        /// (sa valeur après la boucle compte alors : il vaut « fin + 1 », comme en C).
        /// </summary>
        protected static bool CompteurUtiliseAilleurs(Bloc corps, Symbole s)
        {
            bool trouve = false;
            void Visiter(Noeud n)
            {
                if (trouve || n == null) return;
                switch (n)
                {
                    case Pour p when p.Compteur.Symbole == s:
                        // Les lectures du compteur pendant la boucle ne comptent pas
                        Visiter(p.Debut); Visiter(p.Fin); Visiter(p.Pas); return;
                    case VariableExpr v: if (v.Symbole == s) trouve = true; return;
                }
                foreach (var enfant in Enfants(n)) Visiter(enfant);
            }
            Visiter(corps);
            return trouve;
        }

        protected static IEnumerable<Noeud> Enfants(Noeud n)
        {
            switch (n)
            {
                case Bloc b: foreach (var i in b.Instructions) yield return i; break;
                case Affectation a: yield return a.Cible; yield return a.Valeur; break;
                case Ecriture e: foreach (var x in e.Elements) yield return x; break;
                case Lecture l: foreach (var x in l.Cibles) yield return x; break;
                case Retour r: if (r.Valeur != null) yield return r.Valeur; break;
                case AppelInstruction ai: yield return ai.Appel; break;
                case Si s:
                    foreach (var br in s.Branches) { yield return br.Condition; yield return br.Bloc; }
                    if (s.Sinon != null) yield return s.Sinon; break;
                case Pour p:
                    yield return p.Compteur; yield return p.Debut; yield return p.Fin;
                    if (p.Pas != null) yield return p.Pas; yield return p.Corps; break;
                case TantQue t: yield return t.Condition; yield return t.Corps; break;
                case Repeter r: yield return r.Corps; yield return r.Condition; break;
                case IndexExpr ix: yield return ix.Objet; foreach (var i in ix.Indices) yield return i; break;
                case TableauExpr te: foreach (var x in te.Elements) yield return x; break;
                case ChampExpr c: yield return c.Objet; break;
                case AppelExpr ap: foreach (var a in ap.Arguments) yield return a; break;
                case UnaireExpr u: yield return u.Operande; break;
                case BinaireExpr bi: yield return bi.Gauche; yield return bi.Droite; break;
            }
        }

        // ── Tableaux de taille variable ──────────────────────────────────────

        private readonly Dictionary<Routine, HashSet<Symbole>> _globalesUtilisees = new Dictionary<Routine, HashSet<Symbole>>();

        private void CalculerUsages()
        {
            _globalesUtilisees.Clear();
            var directes = Prog.Routines.ToDictionary(r => r, r => { var h = new HashSet<Symbole>(); Collecter(r.Corps, h, null); return h; });
            var appels = Prog.Routines.ToDictionary(r => r, r => { var h = new HashSet<Routine>(); Collecter(r.Corps, null, h); return h; });
            foreach (var r in Prog.Routines)
            {
                var vus = new HashSet<Routine>(); var res = new HashSet<Symbole>();
                var pile = new Stack<Routine>(); pile.Push(r);
                while (pile.Count > 0)
                {
                    var x = pile.Pop();
                    if (!vus.Add(x)) continue;
                    res.UnionWith(directes[x].Where(s => s.Genre == GenreSymbole.Globale));
                    foreach (var y in appels[x]) pile.Push(y);
                }
                _globalesUtilisees[r] = res;
            }
        }

        /// <summary>Variables globales utilisées par une routine, y compris par les routines qu'elle appelle.</summary>
        protected IReadOnlyCollection<Symbole> GlobalesUtilisees(Routine r) =>
            _globalesUtilisees.TryGetValue(r, out var h) ? h : (IReadOnlyCollection<Symbole>)Array.Empty<Symbole>();

        private static void Collecter(Noeud n, HashSet<Symbole> symboles, HashSet<Routine> appels)
        {
            switch (n)
            {
                case null: return;
                case Bloc b: foreach (var i in b.Instructions) Collecter(i, symboles, appels); return;
                case Affectation a: Collecter(a.Cible, symboles, appels); Collecter(a.Valeur, symboles, appels); return;
                case Ecriture e: foreach (var x in e.Elements) Collecter(x, symboles, appels); return;
                case Lecture l: foreach (var x in l.Cibles) Collecter(x, symboles, appels); return;
                case Retour r: Collecter(r.Valeur, symboles, appels); return;
                case AppelInstruction ai: Collecter(ai.Appel, symboles, appels); return;
                case Si s:
                    foreach (var br in s.Branches) { Collecter(br.Condition, symboles, appels); Collecter(br.Bloc, symboles, appels); }
                    Collecter(s.Sinon, symboles, appels); return;
                case Pour p:
                    Collecter(p.Compteur, symboles, appels); Collecter(p.Debut, symboles, appels); Collecter(p.Fin, symboles, appels);
                    Collecter(p.Pas, symboles, appels); Collecter(p.Corps, symboles, appels); return;
                case TantQue t: Collecter(t.Condition, symboles, appels); Collecter(t.Corps, symboles, appels); return;
                case Repeter r: Collecter(r.Corps, symboles, appels); Collecter(r.Condition, symboles, appels); return;
                case VariableExpr v: if (v.Symbole != null) symboles?.Add(v.Symbole); return;
                case IndexExpr ix: Collecter(ix.Objet, symboles, appels); foreach (var i in ix.Indices) Collecter(i, symboles, appels); return;
                case TableauExpr te: foreach (var x in te.Elements) Collecter(x, symboles, appels); return;
                case ChampExpr c: Collecter(c.Objet, symboles, appels); return;
                case AppelExpr ap:
                    if (ap.Routine != null) appels?.Add(ap.Routine);
                    foreach (var a in ap.Arguments) Collecter(a, symboles, appels); return;
                case UnaireExpr u: Collecter(u.Operande, symboles, appels); return;
                case BinaireExpr bi: Collecter(bi.Gauche, symboles, appels); Collecter(bi.Droite, symboles, appels); return;
            }
        }

        /// <summary>Vrai si l'instruction utilise le symbole, directement ou par une routine appelée.</summary>
        protected bool Utilise(Instruction i, Symbole s)
        {
            var symboles = new HashSet<Symbole>(); var appels = new HashSet<Routine>();
            Collecter(i, symboles, appels);
            return symboles.Contains(s) || (s.Genre == GenreSymbole.Globale && appels.Any(r => GlobalesUtilisees(r).Contains(s)));
        }

        /// <summary>Tableau dont la taille dépend de variables : il est créé juste avant sa première utilisation.</summary>
        protected static bool TailleVariable(Symbole s) => s.Type.EstTableau && !s.Type.TaillesConstantes && s.Type.Dimensions.Count > 0;

        /// <summary>
        /// Pour un corps (programme ou routine), indique avant quelle instruction de premier niveau créer
        /// chacun des tableaux de taille variable déclarés à ce niveau.
        /// </summary>
        protected Dictionary<int, List<Symbole>> PointsDeCreation(Bloc corps, IEnumerable<Symbole> tableaux)
        {
            var res = new Dictionary<int, List<Symbole>>();
            foreach (var s in tableaux.Where(TailleVariable))
            {
                int k = corps.Instructions.FindIndex(i => Utilise(i, s));
                if (k < 0) continue;
                if (!res.TryGetValue(k, out var l)) res[k] = l = new List<Symbole>();
                l.Add(s);
            }
            return res;
        }

        // ── Écrire : morceaux à afficher ─────────────────────────────────────

        /// <summary>Éléments d'un Ecrire, avec les espaces ajoutés entre deux valeurs calculées (comme l'interpréteur).</summary>
        protected static List<Expression> MorceauxEcriture(Ecriture e)
        {
            var res = new List<Expression>();
            bool precedentTexte = true;
            for (int k = 0; k < e.Elements.Count; k++)
            {
                var el = e.Elements[k];
                bool estTexte = el is Litteral l && l.Valeur is string;
                if (k > 0 && !estTexte && !precedentTexte) res.Add(new Litteral { Valeur = " ", Texte = " ", Type = TypeAlgo.Chaine });
                res.Add(el);
                precedentTexte = estTexte;
            }
            // Fusion des textes voisins : Ecrire("a", " ") → "a "
            var fusion = new List<Expression>();
            foreach (var m in res)
            {
                if (m is Litteral lm && lm.Valeur is string sm && fusion.Count > 0 && fusion[^1] is Litteral lp && lp.Valeur is string sp)
                    fusion[^1] = new Litteral { Valeur = sp + sm, Texte = sp + sm, Type = TypeAlgo.Chaine };
                else fusion.Add(m);
            }
            return fusion;
        }

        /// <summary>Commentaire d'en-tête commun.</summary>
        protected string EnTete => $"Traduit depuis l'algorithme « {Prog.Nom} » par AlgoCraft";
    }
}

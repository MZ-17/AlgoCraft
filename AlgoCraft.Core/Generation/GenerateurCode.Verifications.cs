using System;
using System.Collections.Generic;
using System.Linq;
using AlgoCraft.Core.Semantique;
using AlgoCraft.Core.Syntaxe;

namespace AlgoCraft.Core.Generation
{
    /// <summary>
    /// Ce qu'il faut savoir du programme pour que la traduction donne le même résultat qu'AlgoCraft :
    ///  • bornes d'une boucle Pour qui changent pendant la boucle (AlgoCraft les calcule une seule fois, au début) ;
    ///  • calculs entiers qui peuvent dépasser la capacité d'un entier (AlgoCraft arrête le programme avec une erreur) ;
    ///  • routines récursives (Python limite le nombre d'appels imbriqués).
    /// </summary>
    public abstract partial class GenerateurCode
    {
        /// <summary>
        /// Vrai : en C, C++, C# et Java, un calcul entier qui peut déborder est vérifié (« Math.multiplyExact(f, i) »,
        /// « checked(f * i) »…). Faux : opérateurs simples, plus lisibles, mais un résultat trop grand est faux sans erreur.
        /// </summary>
        public static bool VerifierDebordements { get; set; } = true;

        // ── Bornes de boucle ─────────────────────────────────────────────────

        private readonly HashSet<string> _nomsPris = new HashSet<string>();

        /// <summary>
        /// Vrai si l'expression (borne de fin ou pas de la boucle) peut changer de valeur pendant la boucle :
        /// elle doit alors être calculée une fois pour toutes dans une variable.
        /// </summary>
        protected bool ChangePendantBoucle(Pour p, Expression e)
        {
            if (e == null || e is Litteral) return false;
            var lus = new HashSet<Symbole>(); var appels = new HashSet<Routine>();
            Collecter(e, lus, appels);
            // Fonction de l'élève ou tirage au hasard : à n'appeler qu'une fois
            if (appels.Count > 0 || Tous(e).OfType<AppelExpr>().Any(a => a.Integree != null &&
                    (a.Integree.Nom is "Alea" or "AleaEntre" || a.Integree.SurFichier || a.Integree.ModifieListe))) return true;
            var ecrits = new HashSet<Symbole> { p.Compteur.Symbole };
            SymbolesEcrits(p.Corps, ecrits);
            return lus.Any(s => s.Genre != GenreSymbole.Constante && ecrits.Contains(s));
        }

        /// <summary>Nom libre pour une variable ajoutée par la traduction (« fin_i », « pas_i »).</summary>
        protected string NomLibre(string souhait)
        {
            if (_nomsPris.Count == 0)
            {
                foreach (var s in Prog.Globales.Concat(Prog.Routines.SelectMany(r => r.Symboles)).Concat(Prog.Constantes.Select(c => c.Symbole))) _nomsPris.Add(Nom(s));
                foreach (var r in Prog.Routines) _nomsPris.Add(Nom(r));
                foreach (var s in Prog.Structures) _nomsPris.Add(Nom(s));
            }
            string nom = souhait;
            for (int k = 2; !_nomsPris.Add(nom); k++) nom = souhait + k;
            return nom;
        }

        private static IEnumerable<Noeud> Tous(Noeud n)
        {
            if (n == null) yield break;
            yield return n;
            foreach (var e in Enfants(n)) foreach (var x in Tous(e)) yield return x;
        }

        /// <summary>Variables modifiées par ces instructions, y compris par les routines appelées.</summary>
        private void SymbolesEcrits(Noeud n, HashSet<Symbole> ecrits)
        {
            void Ajouter(Expression cible) { if (AnalyseurSemantique.Racine(cible)?.Symbole is Symbole s) ecrits.Add(s); }
            foreach (var x in Tous(n))
                switch (x)
                {
                    case Affectation a: Ajouter(a.Cible); break;
                    case Lecture l: foreach (var c in l.Cibles) Ajouter(c); break;
                    case Pour p: ecrits.Add(p.Compteur.Symbole); break;
                    case AppelExpr a when a.Routine != null:
                        for (int k = 0; k < a.Arguments.Count && k < a.Routine.Parametres.Count; k++)
                            if (a.Routine.Parametres[k].ParReference) Ajouter(a.Arguments[k]);
                        foreach (var r in RoutinesAtteintes(a.Routine)) ecrits.UnionWith(r.GlobalesModifiees);
                        break;
                    case AppelExpr a when a.Integree != null && a.Integree.ModifieListe && a.Arguments.Count > 0: Ajouter(a.Arguments[0]); break;
                }
        }

        // ── Récursivité ──────────────────────────────────────────────────────

        private static HashSet<Routine> Appelees(Routine r) { var h = new HashSet<Routine>(); Collecter(r.Corps, null, h); return h; }

        /// <summary>La routine et toutes celles qu'elle appelle, directement ou non.</summary>
        private static HashSet<Routine> RoutinesAtteintes(Routine depart)
        {
            var vues = new HashSet<Routine>(); var pile = new Stack<Routine>(); pile.Push(depart);
            while (pile.Count > 0) { var r = pile.Pop(); if (vues.Add(r)) foreach (var y in Appelees(r)) pile.Push(y); }
            return vues;
        }

        /// <summary>Le programme contient-il une routine qui s'appelle elle-même, directement ou par une autre ?</summary>
        protected static bool EstRecursif(Programme p) =>
            p.Routines.Any(r => Appelees(r).Any(a => RoutinesAtteintes(a).Contains(r)));

        // ── Débordement des entiers ──────────────────────────────────────────
        //
        // Pour ne pas alourdir la traduction, un calcul n'est vérifié que s'il peut vraiment déborder : on calcule
        // l'intervalle des valeurs possibles de chaque variable d'après tout ce qui lui est affecté
        // (« Pour i de 1 à 10 » → i de 1 à 11, donc « i * i » n'a pas besoin de vérification).

        private const long Min = int.MinValue, Max = int.MaxValue;
        private static readonly (long min, long max) ToutEntier = (Min, Max);
        private Dictionary<Symbole, List<Func<(long min, long max)>>> _ecritures;
        private readonly Dictionary<Symbole, (long min, long max)> _intervalles = new Dictionary<Symbole, (long min, long max)>();

        private void OublierVerifications() { _ecritures = null; _intervalles.Clear(); _nomsPris.Clear(); }

        /// <summary>Vrai si ce calcul (+, - ou * entre entiers) peut dépasser la capacité d'un entier.</summary>
        protected bool PeutDeborder(BinaireExpr b)
        {
            if (!VerifierDebordements || !EstEntier(b.Gauche) || !EstEntier(b.Droite)) return false;
            // « i + 1 », « n - 1 » : il faudrait déjà être à la limite ; on garde l'écriture simple
            if (b.Operateur is "+" or "-" && (PetitLitteral(b.Gauche) || PetitLitteral(b.Droite))) return false;
            var (min, max) = Calculer(b);
            return min < Min || max > Max;
        }

        private static bool PetitLitteral(Expression e) => e is Litteral l && l.Valeur is int n && Math.Abs((long)n) <= 1000;

        private (long min, long max) Calculer(BinaireExpr b)
        {
            var g = Intervalle(b.Gauche); var d = Intervalle(b.Droite);
            switch (b.Operateur)
            {
                case "+": return (g.min + d.min, g.max + d.max);
                case "-": return (g.min - d.max, g.max - d.min);
                default:
                    long a = g.min * d.min, x = g.min * d.max, y = g.max * d.min, z = g.max * d.max;
                    return (Math.Min(Math.Min(a, x), Math.Min(y, z)), Math.Max(Math.Max(a, x), Math.Max(y, z)));
            }
        }

        private static (long min, long max) Limiter((long min, long max) i) => (Math.Max(Min, Math.Min(Max, i.min)), Math.Max(Min, Math.Min(Max, i.max)));

        /// <summary>Plus petite et plus grande valeurs possibles d'une expression entière.</summary>
        private (long min, long max) Intervalle(Expression e)
        {
            if (!EstEntier(e)) return ToutEntier;
            switch (e)
            {
                case Litteral l when l.Valeur is int n: return (n, n);
                case VariableExpr v when v.Symbole != null: return Intervalle(v.Symbole);
                case UnaireExpr u when u.Operateur != "non": { var o = Intervalle(u.Operande); return Limiter((-o.max, -o.min)); }
                case BinaireExpr b when b.Operateur is "+" or "-" or "*": return Limiter(Calculer(b));
                case BinaireExpr b when b.Operateur == "div" && EstEntier(b.Gauche):
                {
                    var g = Intervalle(b.Gauche); long m = Math.Max(Math.Abs(g.min), Math.Abs(g.max));
                    return Limiter((-m, m));
                }
                case BinaireExpr b when b.Operateur == "mod" && EstEntier(b.Droite) && EstEntier(b.Gauche):
                {
                    var g = Intervalle(b.Gauche); var d = Intervalle(b.Droite);
                    long m = Math.Max(0, Math.Max(Math.Abs(d.min), Math.Abs(d.max)) - 1);
                    return Limiter((g.min >= 0 ? 0 : -m, m));
                }
                case AppelExpr a when a.Integree?.Nom == "AleaEntre": return (Intervalle(a.Arguments[0]).min, Intervalle(a.Arguments[1]).max);
                case AppelExpr a when a.Integree?.Nom == "Alea" && a.Arguments.Count == 1: return (0, Math.Max(0, Intervalle(a.Arguments[0]).max - 1));
            }
            return ToutEntier;
        }

        private (long min, long max) Intervalle(Symbole s)
        {
            if (s.Genre == GenreSymbole.Constante) return s.ValeurConstante is int c ? (c, c) : ToutEntier;
            if (s.Genre == GenreSymbole.Parametre) return ToutEntier;
            if (_intervalles.TryGetValue(s, out var connu)) return connu;
            _ecritures ??= RecenserEcritures();
            _intervalles[s] = ToutEntier;   // valeur utilisée si la variable dépend d'elle-même (« s <- s + x »)
            (long min, long max) r = (0, 0);   // valeur de départ
            if (_ecritures.TryGetValue(s, out var liste))
                foreach (var f in liste) { var i = f(); r = (Math.Min(r.min, i.min), Math.Max(r.max, i.max)); }
            return _intervalles[s] = r;
        }

        private Dictionary<Symbole, List<Func<(long min, long max)>>> RecenserEcritures()
        {
            var res = new Dictionary<Symbole, List<Func<(long min, long max)>>>();
            void Noter(Expression cible, Func<(long min, long max)> valeur)
            {
                if (!(cible is VariableExpr v) || v.Symbole == null) return;   // une case de tableau peut tout contenir
                if (!res.TryGetValue(v.Symbole, out var l)) res[v.Symbole] = l = new List<Func<(long min, long max)>>();
                l.Add(valeur);
            }
            foreach (var corps in Prog.Routines.Select(r => r.Corps).Prepend(Prog.Corps))
                foreach (var n in Tous(corps))
                    switch (n)
                    {
                        case Affectation a: Noter(a.Cible, () => Intervalle(a.Valeur)); break;
                        case Lecture l: foreach (var c in l.Cibles) Noter(c, () => ToutEntier); break;
                        case Pour p: Noter(p.Compteur, () => IntervalleCompteur(p)); break;
                        case AppelExpr a when a.Routine != null:
                            for (int k = 0; k < a.Arguments.Count && k < a.Routine.Parametres.Count; k++)
                                if (a.Routine.Parametres[k].ParReference) Noter(a.Arguments[k], () => ToutEntier);
                            break;
                    }
            return res;
        }

        private (long min, long max) IntervalleCompteur(Pour p)
        {
            var ecrits = new HashSet<Symbole>();
            SymbolesEcrits(p.Corps, ecrits);
            if (ecrits.Contains(p.Compteur.Symbole)) return ToutEntier;
            var d = Intervalle(p.Debut); var f = Intervalle(p.Fin);
            var pas = p.Pas == null ? (min: 1L, max: 1L) : Intervalle(p.Pas);
            long m = Math.Max(Math.Abs(pas.min), Math.Abs(pas.max));
            // Après la boucle, le compteur vaut la première valeur au-delà de la fin
            return Limiter((Math.Min(d.min, f.min - m), Math.Max(d.max, f.max + m)));
        }
    }
}

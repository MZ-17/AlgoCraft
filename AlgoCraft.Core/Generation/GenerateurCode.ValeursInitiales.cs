using System;
using System.Collections.Generic;
using System.Linq;
using AlgoCraft.Core.Semantique;
using AlgoCraft.Core.Syntaxe;

namespace AlgoCraft.Core.Generation
{
    /// <summary>
    /// Valeurs données d'un coup : « x : entier &lt;- 5 » et « t : tableau[3] de entier &lt;- {1, 2, 3} ».
    /// Quand ce sont des valeurs écrites en dur, elles passent directement dans la déclaration du langage cible
    /// (« int t[3] = {1, 2, 3}; ») ; sinon elles restent une affectation au début du programme.
    /// </summary>
    public abstract partial class GenerateurCode
    {
        private readonly Dictionary<Symbole, Expression> _valeursDeclarees = new Dictionary<Symbole, Expression>();
        private readonly HashSet<Instruction> _dansDeclaration = new HashSet<Instruction>(ReferenceEqualityComparer.Instance);

        private void RecenserValeursDeclarees()
        {
            _valeursDeclarees.Clear(); _dansDeclaration.Clear();
            foreach (var corps in Prog.Routines.Select(r => r.Corps).Prepend(Prog.Corps))
                foreach (var a in corps.Instructions.OfType<Affectation>().Where(a => a.DansDeclaration))
                {
                    if (!(a.Cible is VariableExpr v) || v.Symbole == null || TailleVariable(v.Symbole)) continue;
                    if (a.Valeur is TableauExpr t ? t.Elements.Count == 0 || !t.Cases().All(c => EcritEnDur(c.Valeur)) : !EcritEnDur(a.Valeur)) continue;
                    // Un tableau de structures n'a pas de valeurs écrites en dur : le cas ne se présente pas ici
                    if (_valeursDeclarees.TryAdd(v.Symbole, a.Valeur)) _dansDeclaration.Add(a);
                }
        }

        private static bool EcritEnDur(Expression e) => e is Litteral || (e is UnaireExpr u && u.Operateur == "-" && u.Operande is Litteral);

        /// <summary>Valeur à écrire dans la déclaration de la variable, ou null.</summary>
        protected Expression ValeurDeclaree(Symbole s) => _valeursDeclarees.TryGetValue(s, out var e) ? e : null;

        /// <summary>Vrai si l'affectation est déjà faite par la déclaration : il ne faut pas la réécrire.</summary>
        protected bool DejaDeclaree(Instruction i) => _dansDeclaration.Contains(i);

        /// <summary>« {1, 2, 3} » ou « {{1, 2}, {3, 4}} », avec les crochets du langage.</summary>
        protected static string EntreCrochets(TableauExpr t, string ouvrante, string fermante, Func<Expression, string> valeur) =>
            ouvrante + string.Join(", ", t.Elements.Select(e => e is TableauExpr l ? EntreCrochets(l, ouvrante, fermante, valeur) : valeur(e))) + fermante;
    }
}

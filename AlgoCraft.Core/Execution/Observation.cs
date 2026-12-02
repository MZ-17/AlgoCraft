using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AlgoCraft.Core.Syntaxe;

namespace AlgoCraft.Core.Execution
{
    // ═════════════════════════════════════════════════════════════════════════
    // Version 5 — observation pédagogique de l'exécution (pas-à-pas)
    //
    //  • pile d'appels avec, pour chaque routine, ses paramètres (par valeur / par référence → original) ;
    //  • arbre des appels (récursivité) avec arguments et résultat ;
    //  • accès aux tableaux (lecture / écriture d'une case) pour les animer ;
    //  • retour en arrière par rejeu : on relance le programme avec les mêmes saisies et le même hasard,
    //    et on s'arrête une instruction plus tôt.
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Comment une variable est arrivée dans le cadre : c'est ce que l'élève doit voir.</summary>
    public enum ModeVariable { Globale, Locale, ParValeur, ParReference }

    /// <summary>Une variable visible dans un cadre de la pile d'appels.</summary>
    public sealed class VariableObservee
    {
        public string Nom { get; init; }
        public string Type { get; init; }
        public ModeVariable Mode { get; init; }
        /// <summary>Pour un paramètre par référence : l'original de l'appelant (« a », « t[3] », « p.x »).</summary>
        public string Cible { get; init; }
        /// <summary>Valeur affichable (« 5 », « "abc" », « [1, 2, 3] »).</summary>
        public string Valeur { get; init; }
        /// <summary>Valeur brute (TableauValeur, StructureValeur, nombre…) : pour dessiner les tableaux.</summary>
        public object Brute { get; init; }
        public bool EstTableau => Brute is TableauValeur;
    }

    /// <summary>Un cadre de la pile : le programme principal, puis une routine par appel en cours.</summary>
    public sealed class CadreObserve
    {
        /// <summary>Nom de la routine, ou null pour le programme principal.</summary>
        public string Routine { get; init; }
        /// <summary>Ligne de l'appel dans l'appelant (0 pour le programme principal).</summary>
        public int LigneAppel { get; init; }
        public IReadOnlyList<VariableObservee> Variables { get; init; }
        public override string ToString() => Routine ?? "Programme principal";
    }

    /// <summary>Un appel de routine, avec ses appels internes : l'arbre montre la récursivité.</summary>
    public sealed class NoeudAppel
    {
        public string Routine { get; init; }
        /// <summary>Arguments au moment de l'appel : « n = 3, t = [1, 2] ».</summary>
        public string Arguments { get; init; }
        public int Ligne { get; init; }
        public int Profondeur { get; init; }
        /// <summary>Résultat d'une fonction (null pour une procédure ou un appel pas encore terminé).</summary>
        public string Resultat { get; internal set; }
        public bool Termine { get; internal set; }
        public NoeudAppel Parent { get; internal set; }
        public List<NoeudAppel> Enfants { get; } = new List<NoeudAppel>();

        public override string ToString()
        {
            string s = $"{Routine}({Arguments})";
            return Resultat != null ? $"{s} → {Resultat}" : s;
        }

        /// <summary>Arbre en texte indenté (tests, export).</summary>
        public string EnTexte()
        {
            var sb = new StringBuilder();
            void Ecrire(NoeudAppel n, int niveau)
            {
                sb.Append(new string(' ', 2 * niveau)).Append(n).Append('\n');
                foreach (var e in n.Enfants) Ecrire(e, niveau + 1);
            }
            foreach (var e in Enfants) Ecrire(e, 0);
            return sb.ToString().TrimEnd('\n');
        }
    }

    /// <summary>Lecture ou écriture d'une case de tableau (ou de liste).</summary>
    public sealed class AccesTableau
    {
        /// <summary>Le tableau lui-même : un paramètre par référence désigne le même objet que l'original.</summary>
        public TableauValeur Tableau { get; init; }
        /// <summary>Rang de la case dans <see cref="TableauValeur.Cases"/> (cases rangées à plat).</summary>
        public int Rang { get; init; }
        public int[] Indices { get; init; }
        public bool Ecriture { get; init; }
        public object Valeur { get; init; }
        public int Ligne { get; init; }
    }

    /// <summary>
    /// Entrées / sorties pour le retour en arrière : les saisies déjà faites sont rejouées dans le même ordre,
    /// puis on revient à l'entrée réelle. Les sorties sont transmises normalement (la console est vidée avant le rejeu).
    /// </summary>
    public sealed class EntreeSortieRejeu : IEntreeSortie
    {
        private readonly IEntreeSortie _reelle;
        private readonly List<string> _saisies;
        private int _position;

        /// <param name="reelle">Entrées / sorties de l'interface.</param>
        /// <param name="saisies">Saisies d'une exécution précédente (complétées au fur et à mesure).</param>
        public EntreeSortieRejeu(IEntreeSortie reelle, List<string> saisies = null)
        {
            _reelle = reelle;
            _saisies = saisies ?? new List<string>();
        }

        /// <summary>Toutes les saisies faites jusqu'ici (à passer au rejeu suivant).</summary>
        public List<string> Saisies => _saisies;
        public bool EnRejeu => _position < _saisies.Count;

        public void Ecrire(string texte) => _reelle.Ecrire(texte);
        public void Pause() => _reelle.Pause();
        public void Dessiner(Trace trace) => _reelle.Dessiner(trace);

        public string Lire(DemandeLecture d)
        {
            if (_position < _saisies.Count) return _saisies[_position++];
            string s = _reelle.Lire(d);
            if (s != null) { _saisies.Add(s); _position++; }
            return s;
        }
    }

    /// <summary>Peut-on rejouer ce programme à l'identique pour revenir en arrière ?</summary>
    public static class Rejeu
    {
        /// <summary>
        /// Raison pour laquelle le retour en arrière est impossible (null : possible).
        /// Écrire dans un fichier pendant le rejeu modifierait le fichier une deuxième fois.
        /// </summary>
        public static string Impossible(Programme p, bool anglais = false) =>
            p.FonctionsUtilisees.Contains("AjouterFichier") || p.FonctionsUtilisees.Contains("EcrireFichier")
                ? (anglais ? "Stepping back is disabled: this algorithm writes to files (replaying it would write them again)."
                           : "Retour en arrière désactivé : cet algorithme écrit dans des fichiers (le rejouer les écrirait une seconde fois).")
                : null;

        /// <summary>Graine aléatoire à réutiliser pour que Alea() donne les mêmes nombres au rejeu.</summary>
        public static int NouvelleGraine() => Environment.TickCount & int.MaxValue;
    }
}

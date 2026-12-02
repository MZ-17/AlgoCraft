using System;
using System.Collections.Generic;
using System.Linq;

namespace Compilation
{
    /// <summary>
    /// Registre des traducteurs (un par langage cible). Interface publique conservée ;
    /// toutes les traductions passent par l'arbre syntaxique d'AlgoCraft.Core.
    /// </summary>
    public class GestionnaireTraduction
    {
        private readonly Dictionary<string, ILangageTraducteur> _traducteurs;

        public GestionnaireTraduction()
        {
            _traducteurs = new ILangageTraducteur[]
            {
                new CTraducteur(), new CppTraducteur(), new PythonTraducteur(),
                new JavaTraducteur(), new CSharpTraducteur(), new JavaScriptTraducteur()
            }.ToDictionary(t => t.NomLangage, StringComparer.OrdinalIgnoreCase);
        }

        public List<string> GetLangagesSupportes() => _traducteurs.Keys.ToList();

        public string Traduire(string codeAlgo, string langageCible)
        {
            if (!_traducteurs.TryGetValue(langageCible ?? "", out var t))
                throw new ArgumentException($"Langage non supporté : {langageCible}. Langages disponibles : {string.Join(", ", _traducteurs.Keys)}.");
            return t.Traduire(codeAlgo);
        }

        public string GetExtension(string langageCible) =>
            _traducteurs.TryGetValue(langageCible ?? "", out var t) ? t.ExtensionFichier : ".txt";

        /// <summary>
        /// Conservé pour compatibilité : la traduction n'est plus faite instruction par instruction.
        /// Renvoie une seule entrée (texte d'origine vide, programme traduit complet).
        /// </summary>
        public List<Tuple<string, string>> TraduireParInstructionVers(string codeAlgo, string langageCible) =>
            new List<Tuple<string, string>> { Tuple.Create(string.Empty, Traduire(codeAlgo, langageCible)) };

        /// <summary>Conservé pour compatibilité : (algorithme, traduction C, traduction C++).</summary>
        public List<Tuple<string, string, string>> TraduireParInstruction(string codeAlgo) =>
            new List<Tuple<string, string, string>> { Tuple.Create(codeAlgo, Traduire(codeAlgo, "C"), Traduire(codeAlgo, "C++")) };
    }
}

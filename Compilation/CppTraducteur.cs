using AlgoCraft.Core.Generation;

namespace Compilation
{
    /// <summary>
    /// Traduction du pseudo-code vers C++.
    /// Depuis la version 3, la traduction s'appuie sur l'arbre syntaxique vérifié (AlgoCraft.Core) :
    /// voir <see cref="GenerateurCpp"/>. Le nom de la classe et l'interface <see cref="ILangageTraducteur"/> sont inchangés.
    /// </summary>
    public class CppTraducteur : ILangageTraducteur
    {
        public string NomLangage => "C++";
        public string ExtensionFichier => ".cpp";

        /// <summary>Code C++ complet, ou un commentaire listant les erreurs qui empêchent la traduction.</summary>
        public string Traduire(string codeAlgo) => TraductionComplete.Traduire(codeAlgo, NomLangage);
    }
}

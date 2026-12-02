using AlgoCraft.Core.Generation;

namespace Compilation
{
    /// <summary>
    /// Traduction du pseudo-code vers JavaScript.
    /// Depuis la version 3, la traduction s'appuie sur l'arbre syntaxique vérifié (AlgoCraft.Core) :
    /// voir <see cref="GenerateurJavaScript"/>. Le nom de la classe et l'interface <see cref="ILangageTraducteur"/> sont inchangés.
    /// </summary>
    public class JavaScriptTraducteur : ILangageTraducteur
    {
        public string NomLangage => "JavaScript";
        public string ExtensionFichier => ".js";

        /// <summary>Code JavaScript complet, ou un commentaire listant les erreurs qui empêchent la traduction.</summary>
        public string Traduire(string codeAlgo) => TraductionComplete.Traduire(codeAlgo, NomLangage);
    }
}

using AlgoCraft.Core.Generation;

namespace Compilation
{
    /// <summary>
    /// Traduction du pseudo-code vers Java.
    /// Depuis la version 3, la traduction s'appuie sur l'arbre syntaxique vérifié (AlgoCraft.Core) :
    /// voir <see cref="GenerateurJava"/>. Le nom de la classe et l'interface <see cref="ILangageTraducteur"/> sont inchangés.
    /// </summary>
    public class JavaTraducteur : ILangageTraducteur
    {
        public string NomLangage => "Java";
        public string ExtensionFichier => ".java";

        /// <summary>Code Java complet, ou un commentaire listant les erreurs qui empêchent la traduction.</summary>
        public string Traduire(string codeAlgo) => TraductionComplete.Traduire(codeAlgo, NomLangage);
    }
}

using AlgoCraft.Core.Generation;

namespace Compilation
{
    /// <summary>
    /// Traduction du pseudo-code vers C#.
    /// Depuis la version 3, la traduction s'appuie sur l'arbre syntaxique vérifié (AlgoCraft.Core) :
    /// voir <see cref="GenerateurCSharp"/>. Le nom de la classe et l'interface <see cref="ILangageTraducteur"/> sont inchangés.
    /// </summary>
    public class CSharpTraducteur : ILangageTraducteur
    {
        public string NomLangage => "C#";
        public string ExtensionFichier => ".cs";

        /// <summary>Code C# complet, ou un commentaire listant les erreurs qui empêchent la traduction.</summary>
        public string Traduire(string codeAlgo) => TraductionComplete.Traduire(codeAlgo, NomLangage);
    }
}

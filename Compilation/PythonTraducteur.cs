using AlgoCraft.Core.Generation;

namespace Compilation
{
    /// <summary>
    /// Traduction du pseudo-code vers Python.
    /// Depuis la version 3, la traduction s'appuie sur l'arbre syntaxique vérifié (AlgoCraft.Core) :
    /// voir <see cref="GenerateurPython"/>. Le nom de la classe et l'interface <see cref="ILangageTraducteur"/> sont inchangés.
    /// </summary>
    public class PythonTraducteur : ILangageTraducteur
    {
        public string NomLangage => "Python";
        public string ExtensionFichier => ".py";

        /// <summary>Code Python complet, ou un commentaire listant les erreurs qui empêchent la traduction.</summary>
        public string Traduire(string codeAlgo) => TraductionComplete.Traduire(codeAlgo, NomLangage);
    }
}

using System;

namespace Compilation
{
    public interface ILangageTraducteur
    {
        string NomLangage { get; }
        string ExtensionFichier { get; }
        string Traduire(string codeAlgo);
    }
}
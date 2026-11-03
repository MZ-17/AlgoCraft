using System.Collections.Generic;

namespace Services
{
    public interface IAutoCompletionProvider
    {
        List<string> GetNomsVariables();
        List<string> GetNomsStructures();
        Dictionary<string, List<string>> GetChampsStructures();
    }
}
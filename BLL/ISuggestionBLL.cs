using System.Collections.Generic;
using Models;

namespace BLL
{
    public interface ISuggestionBLL
    {
        List<Suggestion> GetSuggestions(string codeActuel);
        List<Suggestion> GetSuggestionsFiltrees(string prefix);
        void AjouterSuggestionPersonnalisee(Suggestion suggestion);
    }
}
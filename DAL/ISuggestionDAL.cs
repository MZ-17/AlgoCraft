using System.Collections.Generic;
using Models;

namespace DAL
{
    public interface ISuggestionDAL
    {
        List<Suggestion> GetSuggestionsByPrefix(string prefix);
        List<Suggestion> GetAllSuggestions();
        void AddSuggestion(Suggestion suggestion);
    }
}

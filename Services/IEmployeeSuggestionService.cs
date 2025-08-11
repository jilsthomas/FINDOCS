using System.Collections.Generic;
using System.Threading.Tasks;

namespace HRM.Services
{
    public interface IEmployeeSuggestionService
    {
        Task<List<object>> GetSuggestionsAsync(string query, string userType);
    }
}
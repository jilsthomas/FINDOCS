using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HRM.Data;
using Microsoft.Extensions.Logging;

namespace HRM.Services
{
    public class EmployeeSuggestionService : IEmployeeSuggestionService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<EmployeeSuggestionService> _logger;

        public EmployeeSuggestionService(ApplicationDbContext context, ILogger<EmployeeSuggestionService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<List<object>> GetSuggestionsAsync(string query, string userType)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(query) || query.Length < 2)
                {
                    _logger.LogInformation("Query too short or empty, returning empty suggestions.");
                    return new List<object>();
                }

                query = query.ToLowerInvariant();

                if (userType == "Branch")
                {
                    var branches = await _context.emp_master
                        .Where(e => e.BRANCH_ID != null &&
                                    (e.BRANCH_ID.ToString().Contains(query) ||
                                     (e.BRANCH != null && e.BRANCH.ToLower().Contains(query))))
                        .GroupBy(e => new { e.BRANCH_ID, e.BRANCH })
                        .Select(g => new
                        {
                            id = g.Key.BRANCH_ID.ToString(),
                            name = g.Key.BRANCH ?? $"Branch_{g.Key.BRANCH_ID}"
                        })
                        .Distinct()
                        .Take(10)
                        .ToListAsync();

                    _logger.LogInformation($"Found {branches.Count} branch suggestions for query: {query}");
                    return branches.Cast<object>().ToList();
                }
                else if (userType == "HR")
                {
                    var employees = await _context.emp_master
                        .Where(e => e.EMP_CODE != null &&
                                    (e.EMP_CODE.ToLower().Contains(query) ||
                                     (e.EMP_NAME != null && e.EMP_NAME.ToLower().Contains(query))))
                        .Select(e => new
                        {
                            id = e.EMP_CODE,
                            name = e.EMP_NAME ?? "Unknown"
                        })
                        .Distinct()
                        .Take(10)
                        .ToListAsync();

                    _logger.LogInformation($"Found {employees.Count} HR suggestions for query: {query}");
                    return employees.Cast<object>().ToList();
                }

                _logger.LogWarning($"Invalid userType: {userType}");
                return new List<object>();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error fetching suggestions for query: {query}, userType: {userType}");
                return new List<object>();
            }
        }
    }
}
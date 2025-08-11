using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using HRM.Models;
using HRM.Services;
using Microsoft.Extensions.Logging;

namespace HRM.Data
{
    public class SeedData
    {
        private readonly ApplicationDbContext _context;
        private readonly IAuthService _authService;
        private readonly ILogger<SeedData> _logger;

        public SeedData(ApplicationDbContext context, IAuthService authService, ILogger<SeedData> logger)
        {
            _context = context;
            _authService = authService;
            _logger = logger;
        }

        public async Task InitializeAsync()
        {
            try
            {
                await _context.Database.EnsureCreatedAsync();

                if (!await _context.Admins.AnyAsync(a => a.EmployeeCode == "150000"))
                {
                    var adminPasswordHash = await _authService.HashPasswordAsync("Admin@123");
                    _context.Admins.Add(new Admin
                    {
                        EmployeeCode = "150000",
                        EmployeeName = "Admin User",
                        PasswordHash = adminPasswordHash,
                        Role = "Admin",
                        CreatedAt = DateTime.Now
                    });
                    _logger.LogInformation("Seeded default admin (150000).");
                }

                if (!await _context.HRUsers.AnyAsync(h => h.EmployeeCode == "HR001"))
                {
                    var hrPasswordHash = await _authService.HashPasswordAsync("Mahofin@1");
                    _context.HRUsers.Add(new HRUser
                    {
                        EmployeeCode = "HR001",
                        EmployeeName = "John Doe",
                        PasswordHash = hrPasswordHash,
                        Role = "HR",
                        CreatedAt = DateTime.Now
                    });
                    _logger.LogInformation("Seeded default HR user (HR001).");
                }

                var branchPasswordHash = await _authService.HashPasswordAsync("Mahofin@1");

                var branches = await _context.emp_master
                    .Where(e => e.BRANCH_ID != null)
                    .GroupBy(e => new { e.BRANCH_ID, e.BRANCH, e.BRANCH_DISTRICT })
                    .Select(g => new Branch
                    {
                        BranchId = g.Key.BRANCH_ID.Value,
                        BranchName = g.Key.BRANCH ?? $"Branch_{g.Key.BRANCH_ID}",
                        BranchDistrict = g.Key.BRANCH_DISTRICT ?? "Unknown",
                        BranchLocation = g.Key.BRANCH_DISTRICT ?? "Unknown",
                        PasswordHash = branchPasswordHash,
                        CreatedAt = DateTime.Now
                    })
                    .ToListAsync();

                foreach (var branch in branches)
                {
                    if (!await _context.Branches.AnyAsync(b => b.BranchId == branch.BranchId))
                    {
                        _context.Branches.Add(branch);
                        _logger.LogInformation($"Seeded branch {branch.BranchId}: {branch.BranchName}");
                    }
                }

                await _context.SaveChangesAsync();
                _logger.LogInformation("Seed data completed successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to seed data.");
                throw;
            }
        }
    }
}
using Microsoft.AspNetCore.Identity;
using System.Threading.Tasks;
using HRM.Data;
using HRM.Models;
using Microsoft.Extensions.Logging;

namespace HRM.Services
{
    public class AuthService : IAuthService
    {
        private readonly ApplicationDbContext _context;
        private readonly IPasswordHasher<ApplicationUser> _passwordHasher;
        private readonly ILogger<AuthService> _logger;

        public AuthService(ApplicationDbContext context, IPasswordHasher<ApplicationUser> passwordHasher, ILogger<AuthService> logger)
        {
            _context = context;
            _passwordHasher = passwordHasher;
            _logger = logger;
        }

        public async Task<bool> ValidateBranchCredentialsAsync(int branchId, string password)
        {
            var (isValid, _) = await ValidateBranchCredentialsWithDetailsAsync(branchId, password);
            return isValid;
        }

        public async Task<(bool IsValid, string BranchName)> ValidateBranchCredentialsWithDetailsAsync(int branchId, string password)
        {
            var branch = await _context.Branches.FindAsync(branchId);
            if (branch == null)
            {
                _logger.LogWarning($"Branch {branchId} not found.");
                return (false, null);
            }

            var result = _passwordHasher.VerifyHashedPassword(null, branch.PasswordHash, password);
            if (result == PasswordVerificationResult.Success)
            {
                _logger.LogInformation($"Branch {branchId} login successful.");
                return (true, branch.BranchName);
            }
            _logger.LogWarning($"Invalid password for Branch {branchId}.");
            return (false, null);
        }

        public async Task<bool> ValidateHRCredentialsAsync(string employeeCode, string password)
        {
            var hrUser = await _context.HRUsers.FindAsync(employeeCode);
            if (hrUser == null)
            {
                _logger.LogWarning($"HR User {employeeCode} not found.");
                return false;
            }

            var result = _passwordHasher.VerifyHashedPassword(null, hrUser.PasswordHash, password);
            if (result == PasswordVerificationResult.Success)
            {
                _logger.LogInformation($"HR User {employeeCode} login successful.");
                return true;
            }
            _logger.LogWarning($"Invalid password for HR User {employeeCode}.");
            return false;
        }

        public async Task<bool> ValidateAdminCredentialsAsync(string employeeCode, string password)
        {
            var admin = await _context.Admins.FindAsync(employeeCode);
            if (admin == null)
            {
                _logger.LogWarning($"Admin {employeeCode} not found.");
                return false;
            }

            var result = _passwordHasher.VerifyHashedPassword(null, admin.PasswordHash, password);
            if (result == PasswordVerificationResult.Success)
            {
                _logger.LogInformation($"Admin {employeeCode} login successful.");
                return true;
            }
            _logger.LogWarning($"Invalid password for Admin {employeeCode}.");
            return false;
        }

        public async Task<string> HashPasswordAsync(string password)
        {
            var hash = _passwordHasher.HashPassword(null, password);
            _logger.LogInformation("Password hashed successfully.");
            return hash;
        }
    }
}
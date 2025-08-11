using System.Threading.Tasks;

namespace HRM.Services
{
    public interface IAuthService
    {
        Task<bool> ValidateBranchCredentialsAsync(int branchId, string password);
        Task<(bool IsValid, string BranchName)> ValidateBranchCredentialsWithDetailsAsync(int branchId, string password);
        Task<bool> ValidateHRCredentialsAsync(string employeeCode, string password);
        Task<bool> ValidateAdminCredentialsAsync(string employeeCode, string password);
        Task<string> HashPasswordAsync(string password);
    }
}
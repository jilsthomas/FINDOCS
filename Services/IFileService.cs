using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;

namespace HRM.Services
{
    public interface IFileService
    {
        Task<string> SaveFileAsync(IFormFile file, long formId);
    }
}
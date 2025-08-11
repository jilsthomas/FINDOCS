using Microsoft.AspNetCore.Http;
using System;
using System.IO;
using System.Threading.Tasks;
using HRM.Data;
using HRM.Models;
using Microsoft.Extensions.Logging;

namespace HRM.Services
{
    public class FileService : IFileService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<FileService> _logger;

        public FileService(ApplicationDbContext context, ILogger<FileService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<string> SaveFileAsync(IFormFile file, long formId)
        {
            if (file == null || file.Length == 0)
            {
                _logger.LogWarning("Invalid file: File is null or empty.");
                throw new ArgumentException("Invalid file: File is null or empty.");
            }

            try
            {
                using var memoryStream = new MemoryStream();
                await file.CopyToAsync(memoryStream);
                var fileContent = memoryStream.ToArray();

                var formFile = new HRM.Models.FormFile
                {
                    FormId = formId,
                    FileName = file.FileName,
                    FileSize = file.Length,
                    UploadedAt = DateTime.Now,
                    FileContent = fileContent
                };

                _context.FormFiles.Add(formFile);
                await _context.SaveChangesAsync();

                _logger.LogInformation("File {FileName} saved successfully with FileId {FileId} for Form {FormId}.", file.FileName, formFile.FileId, formId);
                return formFile.FileId.ToString();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save file {FileName} for Form {FormId}. Inner exception: {InnerException}",
                    file.FileName, formId, ex.InnerException?.Message ?? "No inner exception");
                throw new InvalidOperationException($"Failed to save file {file.FileName}: {ex.Message}", ex);
            }
        }
    }
}
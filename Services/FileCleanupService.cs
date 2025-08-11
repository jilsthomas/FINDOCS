using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.EntityFrameworkCore;
using HRM.Data;
using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using HRM.Models;

namespace HRM.Services
{
    public class FileCleanupService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<FileCleanupService> _logger;

        public FileCleanupService(IServiceProvider serviceProvider, ILogger<FileCleanupService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                    var cutoffDate = DateTime.Now.AddDays(-3);
                    var filesToDelete = await context.FormFiles
                        .Include(f => f.FormSubmission)
                        .Where(f => f.FormSubmission.Status != "Pending" && f.FormSubmission.VerifiedAt != null && f.FormSubmission.VerifiedAt < cutoffDate)
                        .ToListAsync();

                    foreach (var file in filesToDelete)
                    {
                        context.FormFiles.Remove(file);
                        context.AuditLogs.Add(new AuditLog
                        {
                            Action = "FileDeleted",
                            UserId = "System",
                            UserRole = "System",
                            Details = $"File {file.FileId} for Form {file.FormId} deleted after 3 days post-verification.",
                            ActionDate = DateTime.Now
                        });
                        _logger.LogInformation($"Deleted file {file.FileId} for Form {file.FormId}.");
                    }

                    await context.SaveChangesAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in file cleanup service.");
                }

                await Task.Delay(TimeSpan.FromHours(24), stoppingToken); // Run daily
            }
        }
    }
}
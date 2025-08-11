using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HRM.Data;
using HRM.Models;
using HRM.ViewModels;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using System;
using Microsoft.AspNetCore.Http;

namespace HRM.Controllers
{
    [Authorize(Roles = "HR")]
    public class HRController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<HRController> _logger;

        public HRController(ApplicationDbContext context, ILogger<HRController> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            var currentHREmployeeCode = User.FindFirst("EmployeeCode")?.Value;
            if (string.IsNullOrEmpty(currentHREmployeeCode))
            {
                _logger.LogWarning("Unauthorized access: Invalid HR EmployeeCode.");
                return Unauthorized();
            }

            var forms = await _context.FormSubmissions
                .Where(f => f.HREmployeeCode == currentHREmployeeCode)
                .Select(f => new FormSubmissionViewModel
                {
                    FormId = f.FormId,
                    BranchId = f.BranchId,
                    EmployeeCode = f.EmployeeCode ?? "Unknown",
                    EmployeeName = f.EmployeeName ?? "Unknown",
                    SubmissionDate = f.SubmissionDate,
                    Status = f.Status ?? "Pending",
                    HREmployeeCode = f.HREmployeeCode ?? "Unknown",
                    Comment = f.Comment ?? "",
                    BranchName = f.BranchName ?? "Unknown",
                    BranchDistrict = f.BranchDistrict ?? "Unknown",
                    BranchLocation = f.BranchLocation ?? "Unknown",
                    HRComment = f.HRComment ?? "",
                    Files = _context.FormFiles
                        .Where(ff => ff.FormId == f.FormId)
                        .Select(ff => new FormFileViewModel
                        {
                            FileId = ff.FileId,
                            FormId = ff.FormId,
                            FileName = ff.FileName,
                            FileSize = ff.FileSize,
                            UploadedAt = ff.UploadedAt
                        }).ToList()
                })
                .ToListAsync();

            _logger.LogInformation("Retrieved {FormCount} forms for HR {EmployeeCode}.", forms.Count, currentHREmployeeCode);
            return View(forms);
        }

        [HttpGet]
        public async Task<IActionResult> ViewForm(long formId)
        {
            var currentHREmployeeCode = User.FindFirst("EmployeeCode")?.Value;
            if (string.IsNullOrEmpty(currentHREmployeeCode))
            {
                _logger.LogWarning("Unauthorized access: Invalid HR EmployeeCode.");
                return Unauthorized();
            }

            var form = await _context.FormSubmissions
                .Where(f => f.FormId == formId && f.HREmployeeCode == currentHREmployeeCode)
                .Select(f => new FormSubmissionViewModel
                {
                    FormId = f.FormId,
                    BranchId = f.BranchId,
                    EmployeeCode = f.EmployeeCode ?? "Unknown",
                    EmployeeName = f.EmployeeName ?? "Unknown",
                    HREmployeeCode = f.HREmployeeCode ?? "Unknown",
                    Comment = f.Comment ?? "",
                    BranchName = f.BranchName ?? "Unknown",
                    BranchDistrict = f.BranchDistrict ?? "Unknown",
                    BranchLocation = f.BranchLocation ?? "Unknown",
                    Status = f.Status ?? "Pending",
                    HRComment = f.HRComment ?? "",
                    SubmissionDate = f.SubmissionDate,
                    Files = _context.FormFiles
                        .Where(ff => ff.FormId == f.FormId)
                        .Select(ff => new FormFileViewModel
                        {
                            FileId = ff.FileId,
                            FormId = ff.FormId,
                            FileName = ff.FileName,
                            FileSize = ff.FileSize,
                            UploadedAt = ff.UploadedAt
                        }).ToList()
                })
                .FirstOrDefaultAsync();

            if (form == null)
            {
                _logger.LogWarning("Form {FormId} not found for HR {EmployeeCode}.", formId, currentHREmployeeCode);
                return NotFound();
            }

            _context.AuditLogs.Add(new AuditLog
            {
                Action = "FormDetailsViewed",
                UserId = currentHREmployeeCode,
                UserRole = "HR",
                Details = $"Form {formId} details viewed by HR {currentHREmployeeCode}.",
                ActionDate = DateTime.Now
            });
            await _context.SaveChangesAsync();

            return View(form);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateFormStatus(long formId, string status, string hrComment)
        {
            try
            {
                var currentHREmployeeCode = User.FindFirst("EmployeeCode")?.Value;
                if (string.IsNullOrEmpty(currentHREmployeeCode))
                {
                    _logger.LogWarning("Unauthorized access: Invalid HR EmployeeCode.");
                    return Unauthorized();
                }

                var form = await _context.FormSubmissions
                    .Where(f => f.FormId == formId && f.HREmployeeCode == currentHREmployeeCode)
                    .FirstOrDefaultAsync();

                if (form == null)
                {
                    _logger.LogWarning("Form {FormId} not found for HR {EmployeeCode}.", formId, currentHREmployeeCode);
                    return NotFound();
                }

                if (status != "Approved" && status != "Rejected" && status != "Pending")
                {
                    _logger.LogWarning("Invalid status {Status} for Form {FormId}.", status, formId);
                    ModelState.AddModelError("", "Invalid status. Use 'Approved', 'Rejected', or 'Pending'.");
                    var viewModel = await GetFormViewModel(formId, currentHREmployeeCode);
                    return View("ViewForm", viewModel);
                }

                form.Status = status;
                form.HRComment = hrComment ?? "";
                form.VerifiedAt = status != "Pending" ? DateTime.Now : null;

                _context.AuditLogs.Add(new AuditLog
                {
                    Action = "FormStatusUpdated",
                    UserId = currentHREmployeeCode,
                    UserRole = "HR",
                    Details = $"Form {formId} status updated to {status} with comment: {hrComment ?? "None"}",
                    ActionDate = DateTime.Now
                });

                _context.Notifications.Add(new Notification
                {
                    UserId = form.BranchId.ToString(),
                    UserRole = "Branch",
                    Message = $"Form {formId} status updated to {status} by HR {currentHREmployeeCode}. Comment: {hrComment ?? "None"}",
                    IsRead = false,
                    CreatedAt = DateTime.Now
                });

                await _context.SaveChangesAsync();
                _logger.LogInformation("Form {FormId} status updated to {Status} by HR {EmployeeCode}.", formId, status, currentHREmployeeCode);
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update form {FormId} status for HR {EmployeeCode}.", formId, User.FindFirst("EmployeeCode")?.Value);
                ModelState.AddModelError("", $"Failed to update form status: {ex.Message}");
                var viewModel = await GetFormViewModel(formId, User.FindFirst("EmployeeCode")?.Value);
                return View("ViewForm", viewModel);
            }
        }

        private async Task<FormSubmissionViewModel> GetFormViewModel(long formId, string hrEmployeeCode)
        {
            return await _context.FormSubmissions
                .Where(f => f.FormId == formId && f.HREmployeeCode == hrEmployeeCode)
                .Select(f => new FormSubmissionViewModel
                {
                    FormId = f.FormId,
                    BranchId = f.BranchId,
                    EmployeeCode = f.EmployeeCode ?? "Unknown",
                    EmployeeName = f.EmployeeName ?? "Unknown",
                    HREmployeeCode = f.HREmployeeCode ?? "Unknown",
                    Comment = f.Comment ?? "",
                    BranchName = f.BranchName ?? "Unknown",
                    BranchDistrict = f.BranchDistrict ?? "Unknown",
                    BranchLocation = f.BranchLocation ?? "Unknown",
                    Status = f.Status ?? "Pending",
                    HRComment = f.HRComment ?? "",
                    SubmissionDate = f.SubmissionDate,
                    Files = _context.FormFiles
                        .Where(ff => ff.FormId == f.FormId)
                        .Select(ff => new FormFileViewModel
                        {
                            FileId = ff.FileId,
                            FormId = ff.FormId,
                            FileName = ff.FileName,
                            FileSize = ff.FileSize,
                            UploadedAt = ff.UploadedAt
                        }).ToList()
                })
                .FirstOrDefaultAsync();
        }

        [HttpGet]
        public async Task<IActionResult> DownloadFile(long fileId)
        {
            try
            {
                var currentHREmployeeCode = User.FindFirst("EmployeeCode")?.Value;
                if (string.IsNullOrEmpty(currentHREmployeeCode))
                {
                    _logger.LogWarning("Unauthorized access: Invalid HR EmployeeCode.");
                    return Unauthorized();
                }

                var file = await _context.FormFiles
                    .Include(f => f.FormSubmission)
                    .Where(f => f.FileId == fileId && f.FormSubmission.HREmployeeCode == currentHREmployeeCode)
                    .FirstOrDefaultAsync();

                if (file == null)
                {
                    _logger.LogWarning("File {FileId} not found for HR {EmployeeCode}.", fileId, currentHREmployeeCode);
                    return NotFound();
                }

                _context.AuditLogs.Add(new AuditLog
                {
                    Action = "FileDownloaded",
                    UserId = currentHREmployeeCode,
                    UserRole = "HR",
                    Details = $"File {fileId} ({file.FileName}) downloaded for Form {file.FormId}.",
                    ActionDate = DateTime.Now
                });
                await _context.SaveChangesAsync();

                var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
                var contentType = extension switch
                {
                    ".pdf" => "application/pdf",
                    ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                    ".doc" => "application/msword",
                    ".jpg" => "image/jpeg",
                    ".jpeg" => "image/jpeg",
                    ".png" => "image/png",
                    ".txt" => "text/plain",
                    _ => "application/octet-stream"
                };

                _logger.LogInformation("File {FileId} downloaded by HR {EmployeeCode}.", fileId, currentHREmployeeCode);
                return File(file.FileContent, contentType, file.FileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to download file {FileId} for HR {EmployeeCode}.", fileId, User.FindFirst("EmployeeCode")?.Value);
                return StatusCode(500, "An error occurred while downloading the file.");
            }
        }

        [HttpGet]
        public async Task<IActionResult> Notifications()
        {
            var currentHREmployeeCode = User.FindFirst("EmployeeCode")?.Value;
            if (string.IsNullOrEmpty(currentHREmployeeCode))
            {
                _logger.LogWarning("Unauthorized access: Invalid HR EmployeeCode in Notifications action.");
                return Unauthorized();
            }

            var notifications = await _context.Notifications
                .Where(n => n.UserId == currentHREmployeeCode && n.UserRole == "HR")
                .Select(n => new NotificationViewModel
                {
                    NotificationId = n.NotificationId,
                    Message = n.Message,
                    IsRead = n.IsRead,
                    CreatedAt = n.CreatedAt
                })
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();

            // Fetch current HR user details for the view
            var hrUser = await _context.HRUsers
                .Where(u => u.EmployeeCode == currentHREmployeeCode)
                .Select(u => new HRUserViewModel
                {
                    EmployeeCode = u.EmployeeCode,
                    EmployeeName = u.EmployeeName ?? "HR User",
                    CreatedAt = u.CreatedAt
                })
                .FirstOrDefaultAsync() ?? new HRUserViewModel
                {
                    EmployeeCode = currentHREmployeeCode,
                    EmployeeName = "HR User",
                    CreatedAt = DateTime.Now
                };

            ViewBag.CurrentHRUser = hrUser;
            ViewBag.UnreadNotificationCount = notifications.Count(n => !n.IsRead);

            _logger.LogInformation("Retrieved {NotificationCount} notifications for HR {EmployeeCode}.", notifications.Count, currentHREmployeeCode);
            return View(notifications);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkNotificationAsRead(long notificationId)
        {
            try
            {
                var currentHREmployeeCode = User.FindFirst("EmployeeCode")?.Value;
                if (string.IsNullOrEmpty(currentHREmployeeCode))
                {
                    _logger.LogWarning("Unauthorized access: Invalid or missing EmployeeCode claim for notification {NotificationId}.", notificationId);
                    return Json(new { success = false, message = "Unauthorized: EmployeeCode claim is missing or invalid." }, StatusCodes.Status401Unauthorized);
                }

                _logger.LogDebug("Attempting to mark notification {NotificationId} as read for HR {EmployeeCode}.", notificationId, currentHREmployeeCode);

                var notification = await _context.Notifications
                    .Where(n => n.NotificationId == notificationId && n.UserId == currentHREmployeeCode && n.UserRole == "HR")
                    .FirstOrDefaultAsync();

                if (notification == null)
                {
                    _logger.LogWarning("Notification {NotificationId} not found for HR {EmployeeCode} or does not match UserId/UserRole.", notificationId, currentHREmployeeCode);
                    return Json(new { success = false, message = "Notification not found or you lack permission to modify it." }, StatusCodes.Status404NotFound);
                }

                if (notification.IsRead)
                {
                    _logger.LogInformation("Notification {NotificationId} already marked as read for HR {EmployeeCode}.", notificationId, currentHREmployeeCode);
                    return Json(new { success = true, message = "Notification is already marked as read." });
                }

                notification.IsRead = true;
                _context.Notifications.Update(notification);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Notification {NotificationId} successfully marked as read by HR {EmployeeCode}.", notificationId, currentHREmployeeCode);
                return Json(new { success = true, message = "Notification marked as read." });
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Database error while marking notification {NotificationId} as read for HR {EmployeeCode}.", notificationId, User.FindFirst("EmployeeCode")?.Value);
                return Json(new { success = false, message = "Database error: Unable to save changes. Please try again." }, StatusCodes.Status500InternalServerError);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while marking notification {NotificationId} as read for HR {EmployeeCode}.", notificationId, User.FindFirst("EmployeeCode")?.Value);
                return Json(new { success = false, message = $"Unexpected error: {ex.Message}. Please try again." }, StatusCodes.Status500InternalServerError);
            }
        }
    }
}
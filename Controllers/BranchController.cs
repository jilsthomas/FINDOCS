using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HRM.Data;
using HRM.Models;
using HRM.Services;
using HRM.ViewModels;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using System.IO;
using Microsoft.Extensions.Logging;

namespace HRM.Controllers
{
    [Authorize(Roles = "Branch")]
    public class BranchController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IFileService _fileService;
        private readonly ILogger<BranchController> _logger;

        public BranchController(ApplicationDbContext context, IFileService fileService, ILogger<BranchController> logger)
        {
            _context = context;
            _fileService = fileService;
            _logger = logger;
        }

        public async Task<IActionResult> Dashboard()
        {
            var branchId = User.FindFirst("BranchId")?.Value;
            if (!int.TryParse(branchId, out int parsedBranchId))
            {
                _logger.LogWarning("Unauthorized access: Invalid BranchId.");
                return Unauthorized();
            }

            var branch = await _context.Branches
                .FirstOrDefaultAsync(b => b.BranchId == parsedBranchId);

            if (branch == null)
            {
                _logger.LogWarning($"Branch {parsedBranchId} not found.");
                return NotFound();
            }

            var employees = await _context.emp_master
                .Where(e => e.BRANCH_ID == parsedBranchId && e.STATUS == "Active")
                .Select(e => new EmployeeViewModel
                {
                    EmployeeCode = e.EMP_CODE,
                    EmployeeName = e.EMP_NAME ?? "Unknown",
                    Post = e.POST ?? "Unknown",
                    JoinDate = e.JOIN_DATE
                })
                .ToListAsync();

            var viewModel = new BranchDashboardViewModel
            {
                BranchId = branch.BranchId,
                BranchName = branch.BranchName ?? "Unknown",
                BranchDistrict = branch.BranchDistrict ?? "Unknown",
                BranchLocation = branch.BranchLocation ?? "Unknown",
                Employees = employees
            };

            return View(viewModel);
        }

        [HttpGet]
        public async Task<IActionResult> SubmitForm()
        {
            var branchId = User.FindFirst("BranchId")?.Value;
            if (!int.TryParse(branchId, out int parsedBranchId))
            {
                _logger.LogWarning("Unauthorized access: Invalid BranchId.");
                return Unauthorized();
            }

            var branch = await _context.Branches
                .FirstOrDefaultAsync(b => b.BranchId == parsedBranchId);
            if (branch == null)
            {
                _logger.LogWarning($"Branch {parsedBranchId} not found.");
                return NotFound();
            }

            var hrUsers = await _context.HRUsers
                .Select(h => new { h.EmployeeCode, h.EmployeeName })
                .ToListAsync();
            ViewBag.HRUsers = hrUsers;

            var model = new FormSubmissionViewModel
            {
                BranchId = parsedBranchId,
                BranchName = branch.BranchName ?? "Unknown",
                BranchDistrict = branch.BranchDistrict ?? "Unknown",
                BranchLocation = branch.BranchLocation ?? "Unknown",
                Status = "Pending"
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitForm(FormSubmissionViewModel model, IFormFile[] files)
        {
            var branchId = User.FindFirst("BranchId")?.Value;
            if (!int.TryParse(branchId, out int parsedBranchId))
            {
                _logger.LogWarning("Unauthorized access: Invalid BranchId.");
                return Json(new { message = "Unauthorized access." });
            }

            try
            {
                ModelState.Remove("SubmissionDate");
                ModelState.Remove("FormId");
                ModelState.Remove("BranchId");
                ModelState.Remove("HRComment");

                _logger.LogInformation("Form submission input: EmployeeCode={EmployeeCode}, BranchName={BranchName}, BranchDistrict={BranchDistrict}, BranchLocation={BranchLocation}, HREmployeeCode={HREmployeeCode}, Comment={Comment}",
                    model.EmployeeCode, model.BranchName, model.BranchDistrict, model.BranchLocation, model.HREmployeeCode, model.Comment);

                if (!ModelState.IsValid)
                {
                    var errors = ModelState.Values.SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .ToDictionary(e => Guid.NewGuid().ToString(), e => e);
                    _logger.LogWarning("Form submission failed due to invalid model state: {Errors}", string.Join("; ", errors.Values));
                    return Json(new { message = "Invalid form data.", errors });
                }

                var branch = await _context.Branches
                    .FirstOrDefaultAsync(b => b.BranchId == parsedBranchId);
                if (branch == null)
                {
                    _logger.LogWarning($"Branch {parsedBranchId} not found.");
                    return Json(new { message = "Branch not found." });
                }

                var hrUser = await _context.HRUsers
                    .FirstOrDefaultAsync(h => h.EmployeeCode == model.HREmployeeCode);
                if (hrUser == null)
                {
                    _logger.LogWarning($"HR User {model.HREmployeeCode} not found.");
                    return Json(new { message = "HR Employee code does not exist.", errors = new { HREmployeeCode = "HR Employee code does not exist." } });
                }

                // Check employee code but allow submission even if not found
                var employeeExists = await _context.emp_master
                    .AnyAsync(e => e.EMP_CODE == model.EmployeeCode && e.BRANCH_ID == parsedBranchId && e.STATUS == "Active");
                if (!employeeExists)
                {
                    _logger.LogWarning($"Employee {model.EmployeeCode} not found or inactive for Branch {parsedBranchId}. Proceeding with submission.");
                }

                if (files != null && files.Length > 5)
                {
                    _logger.LogWarning("Attempted to upload more than 5 files.");
                    return Json(new { message = "Cannot upload more than 5 files." });
                }

                long totalSize = files?.Sum(f => f?.Length ?? 0) ?? 0;
                if (totalSize > 10 * 1024 * 1024)
                {
                    _logger.LogWarning("Total file size exceeds 10MB.");
                    return Json(new { message = "Total file size exceeds 10MB." });
                }

                var branchName = string.IsNullOrWhiteSpace(model.BranchName) ? branch.BranchName ?? "Unknown" : model.BranchName;
                var branchDistrict = string.IsNullOrWhiteSpace(model.BranchDistrict) ? branch.BranchDistrict ?? "Unknown" : model.BranchDistrict;
                var branchLocation = string.IsNullOrWhiteSpace(model.BranchLocation) ? branch.BranchLocation ?? "Unknown" : model.BranchLocation;

                if (string.IsNullOrWhiteSpace(branchName) || string.IsNullOrWhiteSpace(branchDistrict) || string.IsNullOrWhiteSpace(branchLocation))
                {
                    _logger.LogWarning($"Invalid branch data for Branch {parsedBranchId}: BranchName={branchName}, BranchDistrict={branchDistrict}, BranchLocation={branchLocation}");
                    return Json(new { message = "Branch Name, District, and Location cannot be empty. Contact the administrator." });
                }

                var form = new FormSubmission
                {
                    BranchId = parsedBranchId,
                    EmployeeCode = model.EmployeeCode,
                    EmployeeName = model.EmployeeName,
                    HREmployeeCode = model.HREmployeeCode,
                    Comment = model.Comment ?? "",
                    BranchName = branchName,
                    BranchDistrict = branchDistrict,
                    BranchLocation = branchLocation,
                    SubmissionDate = DateTime.Now,
                    Status = "Pending",
                    HRComment = ""
                };

                _context.FormSubmissions.Add(form);
                await _context.SaveChangesAsync();

                if (files != null && files.Length > 0)
                {
                    foreach (var file in files)
                    {
                        if (file != null && file.Length > 0)
                        {
                            var allowedExtensions = new[] { ".pdf", ".docx", ".jpg", ".jpeg", ".png", ".doc", ".txt", ".xlsx", ".xls" };
                            var extension = Path.GetExtension(file.FileName)?.ToLowerInvariant();
                            if (string.IsNullOrEmpty(extension) || !allowedExtensions.Contains(extension))
                            {
                                _logger.LogWarning("Unsupported file type: {FileName} for Form {FormId}.", file.FileName, form.FormId);
                                _context.FormSubmissions.Remove(form);
                                await _context.SaveChangesAsync();
                                return Json(new { message = $"Unsupported file type: {file.FileName}. Allowed types: PDF, DOCX, JPG, PNG, DOC, TXT, XLSX, XLS." });
                            }

                            try
                            {
                                var fileId = await _fileService.SaveFileAsync(file, form.FormId);
                                _logger.LogInformation("File {FileName} saved with FileId {FileId} for Form {FormId}.", file.FileName, fileId, form.FormId);
                            }
                            catch (Exception ex)
                            {
                                _logger.LogError(ex, "Failed to save file {FileName} for Form {FormId}. Inner exception: {InnerException}",
                                    file.FileName, form.FormId, ex.InnerException?.Message ?? "No inner exception");
                                _context.FormSubmissions.Remove(form);
                                await _context.SaveChangesAsync();
                                return Json(new { message = $"Failed to save file {file.FileName}: {ex.Message}" });
                            }
                        }
                    }
                }

                _context.AuditLogs.Add(new AuditLog
                {
                    Action = "FormSubmitted",
                    UserId = parsedBranchId.ToString(),
                    UserRole = "Branch",
                    Details = $"Form {form.FormId} submitted by Branch {parsedBranchId} for HR {model.HREmployeeCode}.",
                    ActionDate = DateTime.Now
                });

                _context.Notifications.Add(new Notification
                {
                    UserId = model.HREmployeeCode,
                    UserRole = "HR",
                    Message = $"New form {form.FormId} submitted by Branch {branchName} for Employee {model.EmployeeCode}.",
                    IsRead = false,
                    CreatedAt = DateTime.Now
                });

                _context.Notifications.Add(new Notification
                {
                    UserId = parsedBranchId.ToString(),
                    UserRole = "Branch",
                    Message = $"Form {form.FormId} submitted successfully for Employee {model.EmployeeCode}.",
                    IsRead = false,
                    CreatedAt = DateTime.Now
                });

                await _context.SaveChangesAsync();
                _logger.LogInformation("Form {FormId} submitted by Branch {BranchId}.", form.FormId, parsedBranchId);
                return Json(new { redirectUrl = Url.Action("Dashboard") });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Form submission failed for Branch {BranchId}. Inner exception: {InnerException}",
                    parsedBranchId, ex.InnerException?.Message ?? "No inner exception");
                return Json(new { message = $"Submission failed: {ex.Message}" });
            }
        }

        [HttpGet]
        public async Task<IActionResult> EditForm(long formId)
        {
            var branchId = User.FindFirst("BranchId")?.Value;
            if (!int.TryParse(branchId, out int parsedBranchId))
            {
                _logger.LogWarning("Unauthorized access: Invalid BranchId.");
                return Unauthorized();
            }

            var branch = await _context.Branches
                .FirstOrDefaultAsync(b => b.BranchId == parsedBranchId);
            if (branch == null)
            {
                _logger.LogWarning($"Branch {parsedBranchId} not found.");
                return NotFound();
            }

            var form = await _context.FormSubmissions
                .Where(f => f.FormId == formId && f.BranchId == parsedBranchId && f.Status == "Pending")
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
                _logger.LogWarning("Form {FormId} not found or not editable for Branch {BranchId}.", formId, parsedBranchId);
                return NotFound();
            }

            var hrUsers = await _context.HRUsers
                .Select(h => new { h.EmployeeCode, h.EmployeeName })
                .ToListAsync();
            ViewBag.HRUsers = hrUsers;

            return View(form);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditForm(FormSubmissionViewModel model, IFormFile[] files, long[] filesToDelete)
        {
            var branchId = User.FindFirst("BranchId")?.Value;
            if (!int.TryParse(branchId, out int parsedBranchId))
            {
                _logger.LogWarning("Unauthorized access: Invalid BranchId.");
                return Json(new { message = "Unauthorized access." });
            }

            try
            {
                var branch = await _context.Branches
                    .FirstOrDefaultAsync(b => b.BranchId == parsedBranchId);
                if (branch == null)
                {
                    _logger.LogWarning($"Branch {parsedBranchId} not found.");
                    return Json(new { message = "Branch not found." });
                }

                ModelState.Remove("SubmissionDate");
                ModelState.Remove("BranchId");
                ModelState.Remove("HRComment");

                if (!ModelState.IsValid)
                {
                    var errors = ModelState.Values.SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .ToDictionary(e => Guid.NewGuid().ToString(), e => e);
                    _logger.LogWarning("Form edit failed due to invalid model state: {Errors}", string.Join("; ", errors.Values));
                    return Json(new { message = "Invalid form data.", errors });
                }

                var form = await _context.FormSubmissions
                    .Include(f => f.Files)
                    .Where(f => f.FormId == model.FormId && f.BranchId == parsedBranchId && f.Status == "Pending")
                    .FirstOrDefaultAsync();

                if (form == null)
                {
                    _logger.LogWarning("Form {FormId} not found or not editable for Branch {BranchId}.", model.FormId, parsedBranchId);
                    return Json(new { message = "Form not found or not editable." });
                }

                var employeeExists = await _context.emp_master
                    .AnyAsync(e => e.EMP_CODE == model.EmployeeCode && e.BRANCH_ID == parsedBranchId && e.STATUS == "Active");
                if (!employeeExists)
                {
                    _logger.LogWarning($"Employee {model.EmployeeCode} not found or inactive for Branch {parsedBranchId}. Proceeding with edit.");
                }

                var hrUser = await _context.HRUsers
                    .FirstOrDefaultAsync(h => h.EmployeeCode == model.HREmployeeCode);
                if (hrUser == null)
                {
                    _logger.LogWarning($"HR User {model.HREmployeeCode} not found.");
                    return Json(new { message = "HR Employee code does not exist.", errors = new { HREmployeeCode = "HR Employee code does not exist." } });
                }

                var currentFileCount = form.Files.Count;
                if (filesToDelete != null)
                    currentFileCount -= filesToDelete.Length;
                if (files != null)
                    currentFileCount += files.Length;

                if (currentFileCount > 5)
                {
                    _logger.LogWarning("Attempted to have more than 5 files after edit for Form {FormId}.", model.FormId);
                    return Json(new { message = "Cannot have more than 5 files." });
                }

                long totalSize = files?.Sum(f => f?.Length ?? 0) ?? 0;
                if (totalSize > 10 * 1024 * 1024)
                {
                    _logger.LogWarning("Total file size exceeds 10MB for Form {FormId}.", model.FormId);
                    return Json(new { message = "Total file size exceeds 10MB." });
                }

                form.EmployeeCode = model.EmployeeCode;
                form.EmployeeName = model.EmployeeName;
                form.HREmployeeCode = model.HREmployeeCode;
                form.Comment = model.Comment ?? "";
                form.SubmissionDate = DateTime.Now;

                if (filesToDelete != null && filesToDelete.Length > 0)
                {
                    var filesToRemove = form.Files.Where(f => filesToDelete.Contains(f.FileId)).ToList();
                    _context.FormFiles.RemoveRange(filesToRemove);
                    _logger.LogInformation("Removed {FileCount} files for Form {FormId}.", filesToRemove.Count, form.FormId);
                }

                if (files != null && files.Length > 0)
                {
                    foreach (var file in files)
                    {
                        if (file != null && file.Length > 0)
                        {
                            var allowedExtensions = new[] { ".pdf", ".docx", ".jpg", ".jpeg", ".png", ".doc", ".txt", ".xlsx", ".xls" };
                            var extension = Path.GetExtension(file.FileName)?.ToLowerInvariant();
                            if (string.IsNullOrEmpty(extension) || !allowedExtensions.Contains(extension))
                            {
                                _logger.LogWarning("Unsupported file type: {FileName} for Form {FormId}.", file.FileName, form.FormId);
                                return Json(new { message = $"Unsupported file type: {file.FileName}. Allowed types: PDF, DOCX, JPG, PNG, DOC, TXT, XLSX, XLS." });
                            }

                            try
                            {
                                var fileId = await _fileService.SaveFileAsync(file, form.FormId);
                                _logger.LogInformation("File {FileName} saved with FileId {FileId} for Form {FormId}.", file.FileName, fileId, form.FormId);
                            }
                            catch (Exception ex)
                            {
                                _logger.LogError(ex, "Failed to save file {FileName} for Form {FormId}. Inner exception: {InnerException}",
                                    file.FileName, form.FormId, ex.InnerException?.Message ?? "No inner exception");
                                return Json(new { message = $"Failed to save file {file.FileName}: {ex.Message}" });
                            }
                        }
                    }
                }

                _context.AuditLogs.Add(new AuditLog
                {
                    Action = "FormEdited",
                    UserId = parsedBranchId.ToString(),
                    UserRole = "Branch",
                    Details = $"Form {form.FormId} edited by Branch {parsedBranchId} for HR {model.HREmployeeCode}.",
                    ActionDate = DateTime.Now
                });

                _context.Notifications.Add(new Notification
                {
                    UserId = model.HREmployeeCode,
                    UserRole = "HR",
                    Message = $"Form {form.FormId} edited by Branch {branch.BranchName} for Employee {model.EmployeeCode}.",
                    IsRead = false,
                    CreatedAt = DateTime.Now
                });

                _context.Notifications.Add(new Notification
                {
                    UserId = parsedBranchId.ToString(),
                    UserRole = "Branch",
                    Message = $"Form {form.FormId} edited successfully for Employee {model.EmployeeCode}.",
                    IsRead = false,
                    CreatedAt = DateTime.Now
                });

                await _context.SaveChangesAsync();
                _logger.LogInformation("Form {FormId} edited by Branch {BranchId}.", form.FormId, parsedBranchId);
                return RedirectToAction("ViewFormStatus");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Form edit failed for Form {FormId} by Branch {BranchId}. Inner exception: {InnerException}",
                    model.FormId, parsedBranchId, ex.InnerException?.Message ?? "No inner exception");
                return Json(new { message = $"Edit failed: {ex.Message}" });
            }
        }

        [HttpGet]
        public async Task<IActionResult> ViewFormStatus()
        {
            var branchId = User.FindFirst("BranchId")?.Value;
            if (!int.TryParse(branchId, out int parsedBranchId))
            {
                _logger.LogWarning("Unauthorized access: Invalid BranchId.");
                return Unauthorized();
            }

            var forms = await _context.FormSubmissions
                .Where(f => f.BranchId == parsedBranchId)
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
                .ToListAsync();

            _logger.LogInformation("Retrieved {FormCount} forms for Branch {BranchId}.", forms.Count, parsedBranchId);
            return View(forms);
        }

        [HttpGet]
        public async Task<IActionResult> ViewFormDetails(long formId)
        {
            var branchId = User.FindFirst("BranchId")?.Value;
            if (!int.TryParse(branchId, out int parsedBranchId))
            {
                _logger.LogWarning("Unauthorized access: Invalid BranchId.");
                return Unauthorized();
            }

            var form = await _context.FormSubmissions
                .Where(f => f.FormId == formId && f.BranchId == parsedBranchId)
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
                _logger.LogWarning("Form {FormId} not found for Branch {BranchId}.", formId, parsedBranchId);
                return NotFound();
            }

            _context.AuditLogs.Add(new AuditLog
            {
                Action = "FormDetailsViewed",
                UserId = parsedBranchId.ToString(),
                UserRole = "Branch",
                Details = $"Form {formId} details viewed by Branch {parsedBranchId}.",
                ActionDate = DateTime.Now
            });
            await _context.SaveChangesAsync();

            return View(form);
        }

        [HttpGet]
        public async Task<IActionResult> DownloadFile(long fileId)
        {
            var branchId = User.FindFirst("BranchId")?.Value;
            if (!int.TryParse(branchId, out int parsedBranchId))
            {
                _logger.LogWarning("Unauthorized access: Invalid BranchId.");
                return Unauthorized();
            }

            try
            {
                var file = await _context.FormFiles
                    .Include(f => f.FormSubmission)
                    .Where(f => f.FileId == fileId && f.FormSubmission.BranchId == parsedBranchId)
                    .FirstOrDefaultAsync();

                if (file == null)
                {
                    _logger.LogWarning("File {FileId} not found for Branch {BranchId}.", fileId, parsedBranchId);
                    return NotFound();
                }

                _context.AuditLogs.Add(new AuditLog
                {
                    Action = "FileDownloaded",
                    UserId = parsedBranchId.ToString(),
                    UserRole = "Branch",
                    Details = $"File {fileId} ({file.FileName}) downloaded for Form {file.FormId}.",
                    ActionDate = DateTime.Now
                });
                await _context.SaveChangesAsync();

                var extension = Path.GetExtension(file.FileName)?.ToLowerInvariant();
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

                _logger.LogInformation("File {FileId} downloaded by Branch {BranchId}.", fileId, parsedBranchId);
                return File(file.FileContent, contentType, file.FileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to download file {FileId} for Branch {BranchId}. Inner exception: {InnerException}",
                    fileId, parsedBranchId, ex.InnerException?.Message ?? "No inner exception");
                return Json(new { message = "An error occurred while downloading the file." });
            }
        }

        [HttpGet]
        public async Task<IActionResult> Notifications()
        {
            var branchId = User.FindFirst("BranchId")?.Value;
            if (!int.TryParse(branchId, out int parsedBranchId))
            {
                _logger.LogWarning("Unauthorized access: Invalid BranchId.");
                return Unauthorized();
            }

            var notifications = await _context.Notifications
                .Where(n => n.UserId == branchId && n.UserRole == "Branch")
                .Select(n => new NotificationViewModel
                {
                    NotificationId = n.NotificationId,
                    Message = n.Message,
                    IsRead = n.IsRead,
                    CreatedAt = n.CreatedAt
                })
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();

            _logger.LogInformation("Retrieved {NotificationCount} notifications for Branch {BranchId}.", notifications.Count, parsedBranchId);
            return View(notifications);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkNotificationAsRead(long notificationId)
        {
            var branchId = User.FindFirst("BranchId")?.Value;
            if (!int.TryParse(branchId, out int parsedBranchId))
            {
                _logger.LogWarning("Unauthorized access: Invalid BranchId.");
                return Json(new { message = "Unauthorized access." });
            }

            try
            {
                var notification = await _context.Notifications
                    .Where(n => n.NotificationId == notificationId && n.UserId == branchId && n.UserRole == "Branch")
                    .FirstOrDefaultAsync();

                if (notification == null)
                {
                    _logger.LogWarning("Notification {NotificationId} not found for Branch {BranchId}.", notificationId, parsedBranchId);
                    return Json(new { message = "Notification not found." });
                }

                notification.IsRead = true;
                _context.Notifications.Update(notification);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Notification {NotificationId} marked as read by Branch {BranchId}.", notificationId, parsedBranchId);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to mark notification {NotificationId} as read for Branch {BranchId}. Inner exception: {InnerException}",
                    notificationId, parsedBranchId, ex.InnerException?.Message ?? "No inner exception");
                return Json(new { message = "An error occurred while marking the notification as read." });
            }
        }
    }
}
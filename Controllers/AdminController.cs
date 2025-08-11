using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HRM.Data;
using HRM.Models;
using HRM.Services;
using HRM.ViewModels;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using System.IO;

namespace HRM.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IAuthService _authService;
        private readonly IEmployeeSuggestionService _suggestionService;
        private readonly ILogger<AdminController> _logger;

        public AdminController(ApplicationDbContext context, IAuthService authService, IEmployeeSuggestionService suggestionService, ILogger<AdminController> logger)
        {
            _context = context;
            _authService = authService;
            _suggestionService = suggestionService;
            _logger = logger;
        }

        public async Task<IActionResult> Dashboard()
        {
            try
            {
                var branches = await _context.Branches
                    .Select(b => new BranchViewModel
                    {
                        BranchId = b.BranchId,
                        BranchName = b.BranchName,
                        BranchDistrict = b.BranchDistrict,
                        BranchLocation = b.BranchLocation,
                        CreatedAt = b.CreatedAt
                    })
                    .ToListAsync();

                var hrUsers = await _context.HRUsers
                    .Select(h => new HRUserViewModel
                    {
                        EmployeeCode = h.EmployeeCode,
                        EmployeeName = h.EmployeeName,
                        CreatedAt = h.CreatedAt
                    })
                    .ToListAsync();

                var viewModel = new AdminDashboardViewModel
                {
                    Branches = branches,
                    HRUsers = hrUsers
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load Admin Dashboard.");
                return StatusCode(500, "An error occurred while loading the dashboard.");
            }
        }

        [HttpGet]
        public IActionResult AddBranch()
        {
            return View(new BranchViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddBranch(BranchViewModel model)
        {
            if (!ModelState.IsValid)
            {
                _logger.LogWarning("AddBranch failed due to invalid model state: {Errors}",
                    string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));
                return View(model);
            }

            try
            {
                var existingBranch = await _context.Branches
                    .FirstOrDefaultAsync(b => b.BranchId == model.BranchId || b.BranchName == model.BranchName);
                if (existingBranch != null)
                {
                    _logger.LogWarning($"Branch {model.BranchId} or {model.BranchName} already exists.");
                    ModelState.AddModelError("", $"Branch with ID {model.BranchId} or name {model.BranchName} already exists.");
                    return View(model);
                }

                if (!model.ManualEntry)
                {
                    var existingEmpMaster = await _context.emp_master
                        .AnyAsync(e => e.BRANCH_ID == model.BranchId);
                    if (!existingEmpMaster)
                    {
                        _logger.LogWarning($"Branch ID {model.BranchId} not found in emp_master.");
                        ModelState.AddModelError("BranchId", $"Branch ID {model.BranchId} does not exist in employee master data. Select 'Manual Entry' to add without validation.");
                        return View(model);
                    }
                }

                var passwordHash = await _authService.HashPasswordAsync("Mahofin@1");
                var branch = new Branch
                {
                    BranchId = model.BranchId,
                    BranchName = model.BranchName,
                    BranchDistrict = model.BranchDistrict ?? "Unknown",
                    BranchLocation = model.BranchLocation ?? "Unknown",
                    PasswordHash = passwordHash,
                    CreatedAt = DateTime.Now
                };

                _context.Branches.Add(branch);
                _context.AuditLogs.Add(new AuditLog
                {
                    Action = model.ManualEntry ? "ManualBranchAdded" : "BranchAdded",
                    UserId = User.FindFirst("EmployeeCode")?.Value,
                    UserRole = "Admin",
                    Details = $"Branch {model.BranchId} ({model.BranchName}) added{(model.ManualEntry ? " manually" : "")}.",
                    ActionDate = DateTime.Now
                });
                await _context.SaveChangesAsync();
                _logger.LogInformation($"Branch {model.BranchId} added successfully{(model.ManualEntry ? " manually" : "")}.");

                return RedirectToAction("Dashboard");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to add branch {model.BranchId}.");
                ModelState.AddModelError("", $"Error adding branch: {ex.Message}");
                return View(model);
            }
        }

        [HttpGet]
        public IActionResult AddHRUser()
        {
            return View(new HRUserViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddHRUser(HRUserViewModel model)
        {
            if (!ModelState.IsValid)
            {
                _logger.LogWarning("AddHRUser failed due to invalid model state: {Errors}",
                    string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));
                return View(model);
            }

            try
            {
                var existingHR = await _context.HRUsers
                    .FirstOrDefaultAsync(h => h.EmployeeCode == model.EmployeeCode);
                if (existingHR != null)
                {
                    _logger.LogWarning($"HR User {model.EmployeeCode} already exists.");
                    ModelState.AddModelError("", "Employee code already exists.");
                    return View(model);
                }

                if (!model.ManualEntry)
                {
                    var existingEmpMaster = await _context.emp_master
                        .AnyAsync(e => e.EMP_CODE == model.EmployeeCode);
                    if (!existingEmpMaster)
                    {
                        _logger.LogWarning($"Employee code {model.EmployeeCode} not found in emp_master.");
                        ModelState.AddModelError("EmployeeCode", $"Employee code {model.EmployeeCode} does not exist in employee master data. Select 'Manual Entry' to add without validation.");
                        return View(model);
                    }
                }

                var passwordHash = await _authService.HashPasswordAsync("Mahofin@1");
                var hrUser = new HRUser
                {
                    EmployeeCode = model.EmployeeCode,
                    EmployeeName = model.EmployeeName,
                    PasswordHash = passwordHash,
                    Role = "HR",
                    IsActive = true,
                    CreatedAt = DateTime.Now
                };

                _context.HRUsers.Add(hrUser);
                _context.AuditLogs.Add(new AuditLog
                {
                    Action = model.ManualEntry ? "ManualHRUserAdded" : "HRUserAdded",
                    UserId = User.FindFirst("EmployeeCode")?.Value,
                    UserRole = "Admin",
                    Details = $"HR User {model.EmployeeCode} ({model.EmployeeName}) added{(model.ManualEntry ? " manually" : "")}.",
                    ActionDate = DateTime.Now
                });
                await _context.SaveChangesAsync();
                _logger.LogInformation($"HR User {model.EmployeeCode} added successfully{(model.ManualEntry ? " manually" : "")}.");

                return RedirectToAction("Dashboard");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to add HR user {model.EmployeeCode}.");
                ModelState.AddModelError("", $"Error adding HR user: {ex.Message}");
                return View(model);
            }
        }

        [HttpGet]
        public IActionResult ResetPassword()
        {
            return View(new ResetPasswordViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                _logger.LogWarning("ResetPassword failed due to invalid model state: {Errors}",
                    string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));
                return View(model);
            }

            try
            {
                var hrUser = await _context.HRUsers.FindAsync(model.EmployeeCode);
                if (hrUser != null)
                {
                    hrUser.PasswordHash = await _authService.HashPasswordAsync(model.NewPassword);
                    _context.HRUsers.Update(hrUser);
                    _context.AuditLogs.Add(new AuditLog
                    {
                        Action = "PasswordReset",
                        UserId = User.FindFirst("EmployeeCode")?.Value,
                        UserRole = "Admin",
                        Details = $"Password reset for HR User {model.EmployeeCode}.",
                        ActionDate = DateTime.Now
                    });
                    await _context.SaveChangesAsync();
                    _logger.LogInformation($"Password reset for HR User {model.EmployeeCode}.");
                    return RedirectToAction("Dashboard");
                }

                var admin = await _context.Admins.FindAsync(model.EmployeeCode);
                if (admin != null)
                {
                    admin.PasswordHash = await _authService.HashPasswordAsync(model.NewPassword);
                    _context.Admins.Update(admin);
                    _context.AuditLogs.Add(new AuditLog
                    {
                        Action = "PasswordReset",
                        UserId = User.FindFirst("EmployeeCode")?.Value,
                        UserRole = "Admin",
                        Details = $"Password reset for Admin {model.EmployeeCode}.",
                        ActionDate = DateTime.Now
                    });
                    await _context.SaveChangesAsync();
                    _logger.LogInformation($"Password reset for Admin {model.EmployeeCode}.");
                    return RedirectToAction("Dashboard");
                }

                var branchId = int.TryParse(model.EmployeeCode, out int parsedBranchId) ? parsedBranchId : 0;
                var branch = await _context.Branches.FindAsync(branchId);
                if (branch != null)
                {
                    branch.PasswordHash = await _authService.HashPasswordAsync(model.NewPassword);
                    _context.Branches.Update(branch);
                    _context.AuditLogs.Add(new AuditLog
                    {
                        Action = "PasswordReset",
                        UserId = User.FindFirst("EmployeeCode")?.Value,
                        UserRole = "Admin",
                        Details = $"Password reset for Branch {model.EmployeeCode}.",
                        ActionDate = DateTime.Now
                    });
                    await _context.SaveChangesAsync();
                    _logger.LogInformation($"Password reset for Branch {model.EmployeeCode}.");
                    return RedirectToAction("Dashboard");
                }

                _logger.LogWarning($"User {model.EmployeeCode} not found for password reset.");
                ModelState.AddModelError("", "User not found.");
                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to reset password for user {model.EmployeeCode}.");
                ModelState.AddModelError("", $"Error resetting password: {ex.Message}");
                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetSuggestions(string query, string userType)
        {
            try
            {
                var suggestions = await _suggestionService.GetSuggestionsAsync(query, userType);
                return Json(suggestions);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to fetch suggestions for query: {query}, userType: {userType}");
                return StatusCode(500, "Error fetching suggestions.");
            }
        }

        [HttpGet]
        public async Task<IActionResult> AuditLogs(string actionFilter, string userIdFilter, string roleFilter, DateTime? startDate, DateTime? endDate)
        {
            var currentAdminId = User.FindFirst("EmployeeCode")?.Value;
            if (string.IsNullOrEmpty(currentAdminId))
            {
                _logger.LogWarning("Unauthorized access: Invalid Admin EmployeeCode.");
                return Unauthorized();
            }

            try
            {
                var query = _context.AuditLogs.AsQueryable();

                if (!string.IsNullOrEmpty(actionFilter))
                    query = query.Where(l => l.Action.Contains(actionFilter));
                if (!string.IsNullOrEmpty(userIdFilter))
                    query = query.Where(l => l.UserId.Contains(userIdFilter));
                if (!string.IsNullOrEmpty(roleFilter))
                    query = query.Where(l => l.UserRole == roleFilter);
                if (startDate.HasValue)
                    query = query.Where(l => l.ActionDate >= startDate.Value);
                if (endDate.HasValue)
                    query = query.Where(l => l.ActionDate <= endDate.Value);

                var logs = await query
                    .Select(l => new AuditLogViewModel
                    {
                        LogId = l.LogId,
                        Action = l.Action,
                        UserId = l.UserId,
                        UserRole = l.UserRole,
                        Details = l.Details,
                        ActionDate = l.ActionDate
                    })
                    .OrderByDescending(l => l.ActionDate)
                    .ToListAsync();

                ViewBag.ActionFilter = actionFilter;
                ViewBag.UserIdFilter = userIdFilter;
                ViewBag.RoleFilter = roleFilter;
                ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
                ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");

                _logger.LogInformation("Retrieved {LogCount} audit logs for Admin {AdminId}.", logs.Count, currentAdminId);
                return View(logs);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve audit logs for Admin {AdminId}.", currentAdminId);
                return StatusCode(500, "An error occurred while retrieving audit logs.");
            }
        }

        [HttpGet]
        public async Task<IActionResult> ViewFormDetails(long formId)
        {
            var currentAdminId = User.FindFirst("EmployeeCode")?.Value;
            if (string.IsNullOrEmpty(currentAdminId))
            {
                _logger.LogWarning("Unauthorized access: Invalid Admin EmployeeCode.");
                return Unauthorized();
            }

            try
            {
                var form = await _context.FormSubmissions
                    .Where(f => f.FormId == formId)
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
                    _logger.LogWarning("Form {FormId} not found for Admin {AdminId}.", formId, currentAdminId);
                    return NotFound();
                }

                _context.AuditLogs.Add(new AuditLog
                {
                    Action = "FormDetailsViewed",
                    UserId = currentAdminId,
                    UserRole = "Admin",
                    Details = $"Form {formId} details viewed by Admin {currentAdminId}.",
                    ActionDate = DateTime.Now
                });
                await _context.SaveChangesAsync();

                _logger.LogInformation("Form {FormId} details viewed by Admin {AdminId}.", formId, currentAdminId);
                return View(form);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve form {FormId} details for Admin {AdminId}.", formId, currentAdminId);
                return StatusCode(500, "An error occurred while retrieving form details.");
            }
        }

        [HttpGet]
        public async Task<IActionResult> DownloadFile(long fileId)
        {
            try
            {
                var currentAdminId = User.FindFirst("EmployeeCode")?.Value;
                if (string.IsNullOrEmpty(currentAdminId))
                {
                    _logger.LogWarning("Unauthorized access: Invalid Admin EmployeeCode.");
                    return Unauthorized();
                }

                var file = await _context.FormFiles
                    .Include(f => f.FormSubmission)
                    .Where(f => f.FileId == fileId)
                    .FirstOrDefaultAsync();

                if (file == null)
                {
                    _logger.LogWarning("File {FileId} not found for Admin {AdminId}.", fileId, currentAdminId);
                    return NotFound();
                }

                _context.AuditLogs.Add(new AuditLog
                {
                    Action = "FileDownloaded",
                    UserId = currentAdminId,
                    UserRole = "Admin",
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

                _logger.LogInformation("File {FileId} downloaded by Admin {AdminId}.", fileId, currentAdminId);
                return File(file.FileContent, contentType, file.FileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to download file {FileId} for Admin {AdminId}.", fileId, User.FindFirst("EmployeeCode")?.Value);
                return StatusCode(500, "An error occurred while downloading the file.");
            }
        }
    }
}
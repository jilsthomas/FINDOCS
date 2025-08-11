using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using HRM.Services;
using HRM.ViewModels;

namespace HRM.Controllers
{
    public class AccountController : Controller
    {
        private readonly IAuthService _authService;

        public AccountController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View(new LoginViewModel());
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ModelState.AddModelError("", "Please fill all required fields.");
                return View(model);
            }

            bool isValid = false;
            var claims = new List<Claim>();

            try
            {
                if (model.UserType == "Branch")
                {
                    if (int.TryParse(model.EmployeeCode, out int branchId))
                    {
                        var (isValidCredentials, branchName) = await _authService.ValidateBranchCredentialsWithDetailsAsync(branchId, model.Password);
                        isValid = isValidCredentials;
                        if (isValid)
                        {
                            claims.Add(new Claim(ClaimTypes.Name, branchId.ToString()));
                            claims.Add(new Claim(ClaimTypes.Role, "Branch"));
                            claims.Add(new Claim("BranchId", branchId.ToString()));
                            claims.Add(new Claim("BranchName", branchName ?? ""));
                        }
                    }
                }
                else if (model.UserType == "HR")
                {
                    isValid = await _authService.ValidateHRCredentialsAsync(model.EmployeeCode, model.Password);
                    if (isValid)
                    {
                        claims.Add(new Claim(ClaimTypes.Name, model.EmployeeCode));
                        claims.Add(new Claim(ClaimTypes.Role, "HR"));
                        claims.Add(new Claim("EmployeeCode", model.EmployeeCode));
                    }
                }
                else if (model.UserType == "Admin")
                {
                    isValid = await _authService.ValidateAdminCredentialsAsync(model.EmployeeCode, model.Password);
                    if (isValid)
                    {
                        claims.Add(new Claim(ClaimTypes.Name, model.EmployeeCode));
                        claims.Add(new Claim(ClaimTypes.Role, "Admin"));
                        claims.Add(new Claim("EmployeeCode", model.EmployeeCode));
                    }
                }
                else
                {
                    ModelState.AddModelError("", "Invalid User Type.");
                    return View(model);
                }

                if (isValid)
                {
                    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                    var principal = new ClaimsPrincipal(identity);
                    await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, new AuthenticationProperties
                    {
                        IsPersistent = true,
                        ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
                    });

                    if (model.UserType == "Branch")
                        return RedirectToAction("Dashboard", "Branch");
                    if (model.UserType == "HR")
                        return RedirectToAction("Index", "HR");
                    if (model.UserType == "Admin")
                        return RedirectToAction("Dashboard", "Admin");
                }

                ModelState.AddModelError("", "Invalid Employee Code/Branch ID or Password.");
                return View(model);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"Login failed: {ex.Message}");
                return View(model);
            }
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
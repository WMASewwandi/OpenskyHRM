using Microsoft.AspNetCore.Mvc;
using OpenskyHRM.Models.ViewModels;
using OpenskyHRM.Services;

namespace OpenskyHRM.Controllers;

public class AccountController : Controller
{
    private readonly ICompanyRegistrationService _registrationService;
    private readonly IAuthenticationService _authService;
    private readonly IPermissionSeederService _permissionSeeder;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        ICompanyRegistrationService registrationService,
        IAuthenticationService authService,
        IPermissionSeederService permissionSeeder,
        ILogger<AccountController> logger)
    {
        _registrationService = registrationService;
        _authService = authService;
        _permissionSeeder = permissionSeeder;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        // If already logged in, redirect to dashboard
        if (HttpContext.Session.GetString("UserId") != null)
        {
            return RedirectToAction("Dashboard", "Home");
        }

        var model = new LoginViewModel
        {
            ReturnUrl = returnUrl
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var (success, message, company, user) = await _authService.ValidateLoginAsync(
            model.UsernameOrEmail, 
            model.Password);

        if (!success)
        {
            model.ErrorMessage = message;
            return View(model);
        }

        // Set session
        HttpContext.Session.SetString("UserId", user!.UserId.ToString());
        HttpContext.Session.SetString("Username", user.Username);
        HttpContext.Session.SetString("FullName", user.FullName);
        HttpContext.Session.SetString("Email", user.Email);
        HttpContext.Session.SetString("CompanyId", company!.CompanyId.ToString());
        HttpContext.Session.SetString("CompanyName", company.CompanyName);
        HttpContext.Session.SetString("CompanyDatabase", company.CompanyDatabaseName);
        HttpContext.Session.SetString("IsTrial", company.IsTrial.ToString());
        
        if (company.IsTrial)
        {
            HttpContext.Session.SetString("TrialDaysRemaining", company.RemainingTrialDays.ToString());
        }

        // Fetch and store user roles
        var userRoles = await _authService.GetUserRolesAsync(company.CompanyDatabaseName, user.UserId);
        var roleDisplay = userRoles.Any() ? string.Join(", ", userRoles) : "User";
        HttpContext.Session.SetString("UserRole", roleDisplay);

        // Seed permissions (creates tables if needed, updates permissions if new ones added)
        await _permissionSeeder.SeedPermissionsAsync(company.CompanyDatabaseName);

        _logger.LogInformation("User {Username} logged in successfully", user.Username);

        // Redirect to return URL or dashboard
        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return Redirect(model.ReturnUrl);
        }

        return RedirectToAction("Dashboard", "Home");
    }

    [HttpGet]
    public IActionResult Register()
    {
        return RedirectToAction("FreeTrial", "Home");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegistrationViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View("~/Views/Home/FreeTrial.cshtml", model);
        }

        var (success, message, company) = await _registrationService.RegisterCompanyAsync(model);

        if (!success)
        {
            ModelState.AddModelError(string.Empty, message);
            return View("~/Views/Home/FreeTrial.cshtml", model);
        }

        // Store success message and redirect to login
        TempData["SuccessMessage"] = message;
        TempData["RegisteredEmail"] = model.BusinessEmail;

        return RedirectToAction("RegistrationSuccess");
    }

    [HttpGet]
    public IActionResult RegistrationSuccess()
    {
        if (TempData["SuccessMessage"] == null)
        {
            return RedirectToAction("FreeTrial", "Home");
        }

        ViewBag.SuccessMessage = TempData["SuccessMessage"];
        ViewBag.RegisteredEmail = TempData["RegisteredEmail"];

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Logout()
    {
        var username = HttpContext.Session.GetString("Username");
        
        HttpContext.Session.Clear();
        
        _logger.LogInformation("User {Username} logged out", username);

        return RedirectToAction("Login");
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }

    // AJAX endpoints for validation
    [HttpGet]
    public async Task<IActionResult> CheckUsername(string username)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            return Json(new { available = false, message = "Username is required" });
        }

        var isAvailable = await _registrationService.IsUsernameAvailableAsync(username);
        return Json(new { 
            available = isAvailable, 
            message = isAvailable ? "Username is available" : "Username is already taken" 
        });
    }

    [HttpGet]
    public async Task<IActionResult> CheckEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return Json(new { available = false, message = "Email is required" });
        }

        var isAvailable = await _registrationService.IsEmailAvailableAsync(email);
        return Json(new { 
            available = isAvailable, 
            message = isAvailable ? "Email is available" : "Email is already registered" 
        });
    }

    [HttpGet]
    public async Task<IActionResult> CheckCompanyName(string companyName)
    {
        if (string.IsNullOrWhiteSpace(companyName))
        {
            return Json(new { available = true, message = "" });
        }

        var isAvailable = await _registrationService.IsCompanyNameAvailableAsync(companyName);
        return Json(new { 
            available = isAvailable, 
            message = isAvailable ? "Company name is available" : "Company name is already registered" 
        });
    }
}

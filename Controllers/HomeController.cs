using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using OpenskyHRM.Models;
using OpenskyHRM.Models.ViewModels;

namespace OpenskyHRM.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;

    public HomeController(ILogger<HomeController> logger)
    {
        _logger = logger;
    }

    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [HttpGet]
    public IActionResult FreeTrial()
    {
        var model = new RegistrationViewModel();
        return View(model);
    }

    public IActionResult Dashboard()
    {
        // Check if user is logged in
        if (HttpContext.Session.GetString("UserId") == null)
        {
            return RedirectToAction("Login", "Account");
        }

        // Redirect to HR Administration
        return RedirectToAction("Index", "HRAdministration");
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}

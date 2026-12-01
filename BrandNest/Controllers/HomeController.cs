using Microsoft.AspNetCore.Mvc;

namespace BrandNest.Controllers;

/// <summary>
/// Home controller for the landing page.
/// </summary>
public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }
}

using BrandNest.Services;
using BrandNest.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BrandNest.Controllers;

/// <summary>
/// R1: Brand Directory &amp; Discovery. Open to everyone, including guests.
/// Each brand card links to its brand page (R2: /BrandPage/Details/{id}).
/// </summary>
[AllowAnonymous]
public class BrandDirectoryController : Controller
{
    private readonly IBrandDirectoryService _directoryService;

    public BrandDirectoryController(IBrandDirectoryService directoryService)
    {
        _directoryService = directoryService;
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] BrandDirectoryFilterViewModel filter)
    {
        // An over-long keyword is simply ignored instead of showing an error on a search page.
        if (!ModelState.IsValid) filter.Keyword = null;
        return View(await _directoryService.SearchAsync(filter));
    }
}

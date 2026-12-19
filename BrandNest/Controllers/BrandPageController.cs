using System.Security.Claims;
using BrandNest.Services;
using BrandNest.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BrandNest.Controllers;

/// <summary>
/// R2: Customizable Brand Identity Pages.
/// Owners create brands and edit their page; anyone (guests included) can view a brand's page.
/// </summary>
public class BrandPageController : Controller
{
    private readonly IBrandPageService _brandPageService;

    public BrandPageController(IBrandPageService brandPageService)
    {
        _brandPageService = brandPageService;
    }

    private string? CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

    // ---- Public --------------------------------------------------------------

    /// <summary>The public tabbed brand mini-site.</summary>
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var model = await _brandPageService.GetPublicPageAsync(id, CurrentUserId);
        if (model == null) return NotFound();
        return View(model);
    }

    // ---- Owner: My Brands hub --------------------------------------------------

    [Authorize(Roles = "BrandOwner")]
    [HttpGet]
    public async Task<IActionResult> Mine()
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();
        return View(await _brandPageService.GetMineAsync(userId));
    }

    // ---- Owner: Create brand -------------------------------------------------

    [Authorize(Roles = "BrandOwner")]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        return View(new BrandCreateViewModel { Categories = await _brandPageService.GetCategoriesAsync() });
    }

    [Authorize(Roles = "BrandOwner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BrandCreateViewModel model)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        if (ModelState.IsValid)
        {
            var result = await _brandPageService.CreateBrandAsync(userId, model);
            if (result.Ok)
            {
                TempData["SuccessMessage"] = "Brand created. Now customize its page.";
                return RedirectToAction(nameof(Edit), new { id = result.BrandId });
            }
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
        }

        model.Categories = await _brandPageService.GetCategoriesAsync();
        return View(model);
    }

    // ---- Owner: Edit brand page ----------------------------------------------

    [Authorize(Roles = "BrandOwner")]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var model = await _brandPageService.GetForEditAsync(userId, id);
        if (model == null) return NotFound(); // not found or not the owner
        return View(model);
    }

    [Authorize(Roles = "BrandOwner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6 * 1024 * 1024)] // two images of up to 2 MB each, plus form fields
    public async Task<IActionResult> Edit(int id, BrandPageEditViewModel model)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();
        model.BrandId = id;

        if (ModelState.IsValid)
        {
            var result = await _brandPageService.UpdateAsync(userId, model);
            if (result.Ok)
            {
                TempData["SuccessMessage"] = "Brand page saved.";
                return RedirectToAction(nameof(Details), new { id });
            }
            if (result.ErrorMessage == "Brand not found.") return NotFound();
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
        }

        // Re-populate display-only fields from the database.
        var current = await _brandPageService.GetForEditAsync(userId, id);
        if (current == null) return NotFound();
        model.Categories = current.Categories;
        model.CurrentLogoPath = current.CurrentLogoPath;
        model.CurrentBannerPath = current.CurrentBannerPath;
        return View(model);
    }
}

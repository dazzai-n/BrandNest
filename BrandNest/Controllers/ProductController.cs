using System.Security.Claims;
using BrandNest.Services;
using BrandNest.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BrandNest.Controllers;

/// <summary>
/// R3: Brand Products &amp; Collections.
/// Owners manage products and collections of their own brands (others get 404);
/// everyone, including guests, can view products and explore them by category.
/// </summary>
public class ProductController : Controller
{
    private readonly IProductService _productService;

    public ProductController(IProductService productService)
    {
        _productService = productService;
    }

    private string? CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

    // ---- Public ---------------------------------------------------------------

    /// <summary>Explore products across brands by category, keyword and price.</summary>
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Browse([FromQuery] ProductBrowseFilterViewModel filter)
    {
        if (!ModelState.IsValid)
        {
            // Ignore invalid filter values instead of showing errors on a browse page.
            filter.Keyword = null;
            filter.MinPrice = null;
            filter.MaxPrice = null;
        }
        return View(await _productService.BrowseAsync(filter));
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var model = await _productService.GetDetailsAsync(id, CurrentUserId);
        if (model == null) return NotFound();
        return View(model);
    }

    // ---- Owner: products -------------------------------------------------------

    /// <summary>Products and collections of one of the owner's brands.</summary>
    [Authorize(Roles = "BrandOwner")]
    [HttpGet]
    public async Task<IActionResult> Manage(int id)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var model = await _productService.GetManageAsync(userId, id);
        if (model == null) return NotFound();
        return View(model);
    }

    [Authorize(Roles = "BrandOwner")]
    [HttpGet]
    public async Task<IActionResult> Create(int brandId)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var model = await _productService.GetCreateFormAsync(userId, brandId);
        if (model == null) return NotFound();
        return View("Form", model);
    }

    [Authorize(Roles = "BrandOwner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(3 * 1024 * 1024)]
    public async Task<IActionResult> Create(ProductFormViewModel model)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();
        model.Id = 0;

        if (ModelState.IsValid)
        {
            var result = await _productService.CreateProductAsync(userId, model);
            if (result.NotFound) return NotFound();
            if (result.Ok)
            {
                TempData["SuccessMessage"] = "Product added.";
                return RedirectToAction(nameof(Manage), new { id = result.BrandId });
            }
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
        }

        return await RedisplayFormAsync(userId, model);
    }

    [Authorize(Roles = "BrandOwner")]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var model = await _productService.GetEditFormAsync(userId, id);
        if (model == null) return NotFound();
        return View("Form", model);
    }

    [Authorize(Roles = "BrandOwner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(3 * 1024 * 1024)]
    public async Task<IActionResult> Edit(int id, ProductFormViewModel model)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();
        model.Id = id;

        if (ModelState.IsValid)
        {
            var result = await _productService.UpdateProductAsync(userId, model);
            if (result.NotFound) return NotFound();
            if (result.Ok)
            {
                TempData["SuccessMessage"] = "Product saved.";
                return RedirectToAction(nameof(Manage), new { id = result.BrandId });
            }
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
        }

        return await RedisplayFormAsync(userId, model);
    }

    [Authorize(Roles = "BrandOwner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var result = await _productService.DeleteProductAsync(userId, id);
        if (result.NotFound) return NotFound();
        TempData["SuccessMessage"] = "Product deleted.";
        return RedirectToAction(nameof(Manage), new { id = result.BrandId });
    }

    // ---- Owner: collections ------------------------------------------------------

    /// <summary>Posted from the inline "New collection" form on the Manage page.</summary>
    [Authorize(Roles = "BrandOwner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCollection([Bind(Prefix = "NewCollection")] CollectionFormViewModel model)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Manage), new { id = model.BrandId });
        }

        var result = await _productService.CreateCollectionAsync(userId, model);
        if (result.NotFound) return NotFound();
        if (result.Ok) TempData["SuccessMessage"] = "Collection created.";
        else TempData["ErrorMessage"] = result.ErrorMessage;
        return RedirectToAction(nameof(Manage), new { id = model.BrandId });
    }

    [Authorize(Roles = "BrandOwner")]
    [HttpGet]
    public async Task<IActionResult> EditCollection(int id)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var model = await _productService.GetCollectionFormAsync(userId, id);
        if (model == null) return NotFound();
        return View(model);
    }

    [Authorize(Roles = "BrandOwner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditCollection(int id, CollectionFormViewModel model)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();
        model.Id = id;

        if (ModelState.IsValid)
        {
            var result = await _productService.UpdateCollectionAsync(userId, model);
            if (result.NotFound) return NotFound();
            if (result.Ok)
            {
                TempData["SuccessMessage"] = "Collection saved.";
                return RedirectToAction(nameof(Manage), new { id = result.BrandId });
            }
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
        }

        var current = await _productService.GetCollectionFormAsync(userId, id);
        if (current == null) return NotFound();
        model.BrandId = current.BrandId;
        model.BrandName = current.BrandName;
        return View(model);
    }

    [Authorize(Roles = "BrandOwner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCollection(int id)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var result = await _productService.DeleteCollectionAsync(userId, id);
        if (result.NotFound) return NotFound();
        TempData["SuccessMessage"] = "Collection deleted. Its products were kept.";
        return RedirectToAction(nameof(Manage), new { id = result.BrandId });
    }

    // ---- Helpers ------------------------------------------------------------------

    /// <summary>Re-shows the product form after an error, re-filling display data from the database.</summary>
    private async Task<IActionResult> RedisplayFormAsync(string userId, ProductFormViewModel model)
    {
        var fresh = model.Id == 0
            ? await _productService.GetCreateFormAsync(userId, model.BrandId)
            : await _productService.GetEditFormAsync(userId, model.Id);
        if (fresh == null) return NotFound();

        model.BrandId = fresh.BrandId;
        model.BrandName = fresh.BrandName;
        model.Collections = fresh.Collections;
        model.CurrentImagePath = fresh.CurrentImagePath;
        return View("Form", model);
    }
}

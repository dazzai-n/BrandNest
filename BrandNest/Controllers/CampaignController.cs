using System.Security.Claims;
using BrandNest.Services;
using BrandNest.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BrandNest.Controllers;

/// <summary>
/// R4: Brand Campaigns &amp; Promotions.
/// Owners manage campaigns of their own brands (others get 404); members and guests view active campaigns.
/// </summary>
public class CampaignController : Controller
{
    private readonly ICampaignService _campaignService;

    public CampaignController(ICampaignService campaignService)
    {
        _campaignService = campaignService;
    }

    private string? CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

    // ---- Public -----------------------------------------------------------------

    /// <summary>Active campaigns across all brands.</summary>
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] CampaignBrowseFilterViewModel filter)
    {
        if (!ModelState.IsValid)
        {
            filter.Keyword = null;
            filter.Type = null;
        }
        return View(await _campaignService.BrowseAsync(filter));
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var model = await _campaignService.GetDetailsAsync(id, CurrentUserId);
        if (model == null) return NotFound();
        return View(model);
    }

    // ---- Owner: campaigns ----------------------------------------------------------

    [Authorize(Roles = "BrandOwner")]
    [HttpGet]
    public async Task<IActionResult> Manage(int id)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var model = await _campaignService.GetManageAsync(userId, id);
        if (model == null) return NotFound();
        return View(model);
    }

    [Authorize(Roles = "BrandOwner")]
    [HttpGet]
    public async Task<IActionResult> Create(int brandId)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var model = await _campaignService.GetCreateFormAsync(userId, brandId);
        if (model == null) return NotFound();
        return View("Form", model);
    }

    [Authorize(Roles = "BrandOwner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CampaignFormViewModel model)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();
        model.Id = 0;

        if (ModelState.IsValid)
        {
            var result = await _campaignService.CreateAsync(userId, model);
            if (result.NotFound) return NotFound();
            if (result.Ok)
            {
                TempData["SuccessMessage"] = "Campaign saved as a draft. Add promotions, then launch it.";
                return RedirectToAction(nameof(Details), new { id = result.CampaignId });
            }
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
        }

        var fresh = await _campaignService.GetCreateFormAsync(userId, model.BrandId);
        if (fresh == null) return NotFound();
        model.BrandName = fresh.BrandName;
        return View("Form", model);
    }

    [Authorize(Roles = "BrandOwner")]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var model = await _campaignService.GetEditFormAsync(userId, id);
        if (model == null) return NotFound();
        return View("Form", model);
    }

    [Authorize(Roles = "BrandOwner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CampaignFormViewModel model)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();
        model.Id = id;

        if (ModelState.IsValid)
        {
            var result = await _campaignService.UpdateAsync(userId, model);
            if (result.NotFound) return NotFound();
            if (result.Ok)
            {
                TempData["SuccessMessage"] = "Campaign saved.";
                return RedirectToAction(nameof(Details), new { id });
            }
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
        }

        var fresh = await _campaignService.GetEditFormAsync(userId, id);
        if (fresh == null) return NotFound();
        model.BrandId = fresh.BrandId;
        model.BrandName = fresh.BrandName;
        // Keep the token the user loaded, so a stale form stays stale until they refresh.
        return View("Form", model);
    }

    [Authorize(Roles = "BrandOwner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Launch(int id, Guid concurrencyToken)
        => DetailsRedirect(await _campaignService.LaunchAsync(CurrentUserId!, id, concurrencyToken), "Campaign launched. It is now visible to members.");

    [Authorize(Roles = "BrandOwner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id, Guid concurrencyToken)
        => DetailsRedirect(await _campaignService.CompleteAsync(CurrentUserId!, id, concurrencyToken), "Campaign marked as completed.");

    [Authorize(Roles = "BrandOwner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, Guid concurrencyToken)
        => DetailsRedirect(await _campaignService.CancelAsync(CurrentUserId!, id, concurrencyToken), "Campaign cancelled.");

    [Authorize(Roles = "BrandOwner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, Guid concurrencyToken)
    {
        var result = await _campaignService.DeleteAsync(CurrentUserId!, id, concurrencyToken);
        if (result.NotFound) return NotFound();
        if (!result.Ok)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Details), new { id });
        }
        TempData["SuccessMessage"] = "Draft campaign deleted.";
        return RedirectToAction(nameof(Manage), new { id = result.BrandId });
    }

    // ---- Owner: promotions -------------------------------------------------------------

    [Authorize(Roles = "BrandOwner")]
    [HttpGet]
    public async Task<IActionResult> AddPromotion(int campaignId)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var model = await _campaignService.GetAddPromotionFormAsync(userId, campaignId);
        if (model == null) return NotFound();
        return View("PromotionForm", model);
    }

    [Authorize(Roles = "BrandOwner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddPromotion(PromotionFormViewModel model)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();
        model.Id = 0;

        if (ModelState.IsValid)
        {
            var result = await _campaignService.AddPromotionAsync(userId, model);
            if (result.NotFound) return NotFound();
            if (result.Ok)
            {
                TempData["SuccessMessage"] = "Promotion added.";
                return RedirectToAction(nameof(Details), new { id = result.CampaignId });
            }
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
        }

        var fresh = await _campaignService.GetAddPromotionFormAsync(userId, model.CampaignId);
        if (fresh == null) return NotFound();
        CopyCampaignInfo(fresh, model);
        return View("PromotionForm", model);
    }

    [Authorize(Roles = "BrandOwner")]
    [HttpGet]
    public async Task<IActionResult> EditPromotion(int id)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var model = await _campaignService.GetEditPromotionFormAsync(userId, id);
        if (model == null) return NotFound();
        return View("PromotionForm", model);
    }

    [Authorize(Roles = "BrandOwner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditPromotion(int id, PromotionFormViewModel model)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();
        model.Id = id;

        if (ModelState.IsValid)
        {
            var result = await _campaignService.UpdatePromotionAsync(userId, model);
            if (result.NotFound) return NotFound();
            if (result.Ok)
            {
                TempData["SuccessMessage"] = "Promotion saved.";
                return RedirectToAction(nameof(Details), new { id = result.CampaignId });
            }
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
        }

        var fresh = await _campaignService.GetEditPromotionFormAsync(userId, id);
        if (fresh == null) return NotFound();
        CopyCampaignInfo(fresh, model);
        return View("PromotionForm", model);
    }

    [Authorize(Roles = "BrandOwner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeletePromotion(int id, Guid concurrencyToken)
        => DetailsRedirect(await _campaignService.DeletePromotionAsync(CurrentUserId!, id, concurrencyToken), "Promotion deleted.");

    // ---- Helpers --------------------------------------------------------------------

    /// <summary>After a POST action: 404 when missing/not owned, otherwise back to the campaign with a message.</summary>
    private IActionResult DetailsRedirect(ICampaignService.CampaignActionResult result, string successMessage)
    {
        if (result.NotFound) return NotFound();
        if (result.Ok) TempData["SuccessMessage"] = successMessage;
        else TempData["ErrorMessage"] = result.ErrorMessage;
        return RedirectToAction(nameof(Details), new { id = result.CampaignId });
    }

    /// <summary>Display-only campaign fields come from the database, never from the posted form.</summary>
    private static void CopyCampaignInfo(PromotionFormViewModel fresh, PromotionFormViewModel model)
    {
        model.CampaignId = fresh.CampaignId;
        model.CampaignTitle = fresh.CampaignTitle;
        model.CampaignStart = fresh.CampaignStart;
        model.CampaignEnd = fresh.CampaignEnd;
    }
}

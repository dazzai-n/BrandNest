using System;
using System.Threading.Tasks;
using BrandNest.Models;
using BrandNest.Services;
using BrandNest.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BrandNest.Controllers;

/// <summary>
/// R19 brand verification &amp; trust.
/// Thin controller: validates input and delegates all rules to IVerificationService.
/// </summary>
[Authorize(Roles = "BrandOwner,Admin")]
public class VerificationController : Controller
{
    private readonly IVerificationService _verificationService;

    private const int PageSize = 10;

    public VerificationController(IVerificationService verificationService)
    {
        _verificationService = verificationService;
    }

    private string? CurrentUserId => User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

    // ---- BrandOwner: submit ----------------------------------------------

    [Authorize(Roles = "BrandOwner")]
    [HttpGet]
    public async Task<IActionResult> Submit()
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var model = new VerificationSubmitViewModel();
        await PopulateBrandsAsync(userId, model);
        return View(model);
    }

    [Authorize(Roles = "BrandOwner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(VerificationSubmitViewModel model)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        if (!ModelState.IsValid)
        {
            await PopulateBrandsAsync(userId, model);
            return View(model);
        }

        var result = await _verificationService.SubmitAsync(
            userId, model.BrandId, model.BusinessName, model.RegistrationNumber,
            model.DocumentsDescription, model.DocumentLinks);
        if (result == null || !result.Success)
        {
            ModelState.AddModelError("", result?.ErrorMessage ?? "Could not submit the request.");
            await PopulateBrandsAsync(userId, model);
            return View(model);
        }

        TempData["SuccessMessage"] = "Verification request submitted.";
        return RedirectToAction(nameof(Details), new { id = result.RequestId });
    }

    // ---- BrandOwner: resubmit --------------------------------------------

    [Authorize(Roles = "BrandOwner")]
    [HttpGet]
    public async Task<IActionResult> Resubmit(int id)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var details = await _verificationService.GetDetailsAsync(userId, id);
        if (details == null) return NotFound();
        if (details.Status != VerificationStatus.NeedsMoreInfo)
        {
            TempData["ErrorMessage"] = "Only requests that need more information can be resubmitted.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var model = new VerificationResubmitViewModel
        {
            RequestId = id,
            DocumentsDescription = details.DocumentsDescription,
            DocumentLinks = details.DocumentLinks,
            ConcurrencyToken = details.ConcurrencyToken
        };
        ViewData["BusinessName"] = details.BusinessName;
        return View(model);
    }

    [Authorize(Roles = "BrandOwner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Resubmit(VerificationResubmitViewModel model)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Please correct the errors and try again.";
            return RedirectToAction(nameof(Resubmit), new { id = model.RequestId });
        }

        var result = await _verificationService.ResubmitAsync(
            userId, model.RequestId, model.ConcurrencyToken, model.DocumentsDescription, model.DocumentLinks);
        if (result == null) return NotFound();
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Details), new { id = model.RequestId });
        }

        TempData["SuccessMessage"] = "Request resubmitted.";
        return RedirectToAction(nameof(Details), new { id = model.RequestId });
    }

    // ---- BrandOwner: my requests -----------------------------------------

    [Authorize(Roles = "BrandOwner")]
    [HttpGet]
    public async Task<IActionResult> Mine(VerificationStatus? status)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var items = await _verificationService.GetMineAsync(userId, status);
        var availableBrands = await _verificationService.GetAvailableBrandsAsync(userId);
        ViewData["StatusFilter"] = status;
        ViewData["AvailableBrandsCount"] = availableBrands.Count;
        return View(items);
    }

    // ---- Admin: queue -----------------------------------------------------

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> Queue(VerificationStatus? status, int page = 1)
    {
        if (page < 1) page = 1;
        var items = await _verificationService.GetQueueAsync(status, page, PageSize);
        ViewData["StatusFilter"] = status;
        ViewData["Page"] = page;
        ViewData["PendingCount"] = await _verificationService.GetPendingCountAsync();
        return View(items);
    }

    // ---- Details (owner or admin) ----------------------------------------

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var vm = await _verificationService.GetDetailsAsync(userId, id);
        if (vm == null) return NotFound();
        return View(vm);
    }

    // ---- Admin: decisions -------------------------------------------------

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id, Guid concurrencyToken)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var result = await _verificationService.ApproveAsync(userId, id, concurrencyToken);
        if (result == null) return NotFound();
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Details), new { id });
        }

        TempData["SuccessMessage"] = "Brand verified.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(VerificationRejectViewModel model)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "A reason is required when rejecting.";
            return RedirectToAction(nameof(Details), new { id = model.RequestId });
        }

        var result = await _verificationService.RejectAsync(userId, model.RequestId, model.ConcurrencyToken, model.Reason);
        if (result == null) return NotFound();
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Details), new { id = model.RequestId });
        }

        TempData["SuccessMessage"] = "Request rejected.";
        return RedirectToAction(nameof(Details), new { id = model.RequestId });
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestInfo(VerificationRequestInfoViewModel model)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "A note is required when requesting more information.";
            return RedirectToAction(nameof(Details), new { id = model.RequestId });
        }

        var result = await _verificationService.RequestInfoAsync(userId, model.RequestId, model.ConcurrencyToken, model.Note);
        if (result == null) return NotFound();
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Details), new { id = model.RequestId });
        }

        TempData["SuccessMessage"] = "More information requested.";
        return RedirectToAction(nameof(Details), new { id = model.RequestId });
    }

    // ---- Helper -----------------------------------------------------------

    private async Task PopulateBrandsAsync(string userId, VerificationSubmitViewModel model)
    {
        model.AvailableBrands = await _verificationService.GetAvailableBrandsAsync(userId);
    }
}
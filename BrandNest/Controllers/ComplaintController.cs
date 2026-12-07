using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using BrandNest.Models;
using BrandNest.Services;
using BrandNest.ViewModels;

namespace BrandNest.Controllers;

[Authorize(Roles = "BrandOwner,Member,Influencer,Admin")]
public class ComplaintController : Controller
{
    private const int PageSize = 10;
    private readonly IComplaintService _complaintService;
    private readonly UserManager<ApplicationUser> _userManager;

    public ComplaintController(IComplaintService complaintService, UserManager<ApplicationUser> userManager)
    {
        _complaintService = complaintService;
        _userManager = userManager;
    }

    private string? CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    private bool IsAdmin => User.IsInRole("Admin");

    // ---- Non-Admin: Submit --------------------------------------------------

    [Authorize(Roles = "BrandOwner,Member,Influencer")]
    [HttpGet]
    public async Task<IActionResult> Submit(int? brandId)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var model = new ComplaintSubmitViewModel
        {
            ReportableBrands = await _complaintService.GetReportableBrandsAsync(userId)
        };

        if (brandId.HasValue)
        {
            model.BrandId = brandId.Value;
        }

        return View(model);
    }

    [Authorize(Roles = "BrandOwner,Member,Influencer")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(ComplaintSubmitViewModel model)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        if (!ModelState.IsValid)
        {
            model.ReportableBrands = await _complaintService.GetReportableBrandsAsync(userId);
            return View(model);
        }

        var result = await _complaintService.SubmitAsync(userId, model.BrandId, model.Reason, model.Description);
        if (!result.Ok)
        {
            ModelState.AddModelError("", result.ErrorMessage ?? "Could not submit the complaint.");
            model.ReportableBrands = await _complaintService.GetReportableBrandsAsync(userId);
            return View(model);
        }

        TempData["SuccessMessage"] = "Complaint submitted successfully.";
        return RedirectToAction(nameof(Details), new { id = result.ComplaintId });
    }

    // ---- Non-Admin: Mine ----------------------------------------------------

    [Authorize(Roles = "BrandOwner,Member,Influencer")]
    [HttpGet]
    public async Task<IActionResult> Mine(ComplaintStatus? status)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var items = await _complaintService.GetMineAsync(userId, status);
        ViewData["StatusFilter"] = status;
        return View(items);
    }

    // ---- Admin: Queue -------------------------------------------------------

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> Queue(ComplaintStatus? status, int page = 1)
    {
        if (page < 1) page = 1;

        var (items, totalCount) = await _complaintService.GetQueueAsync(status, page, PageSize);
        ViewData["StatusFilter"] = status;
        ViewData["Page"] = page;
        ViewData["TotalCount"] = totalCount;
        ViewData["PendingCount"] = await _complaintService.GetOpenCountAsync();
        return View(items);
    }

    // ---- Details (Reporter or Admin) ----------------------------------------

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var vm = await _complaintService.GetDetailsAsync(userId, IsAdmin, id);
        if (vm == null) return NotFound();

        return View(vm);
    }

    // ---- Admin: Start Investigation -----------------------------------------

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StartInvestigation(ComplaintStartInvestigationViewModel model)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        if (!ModelState.IsValid)
        {
            return RedirectToAction(nameof(Details), new { id = model.ComplaintId });
        }

        var result = await _complaintService.StartInvestigationAsync(userId, model.ComplaintId, model.ConcurrencyToken, model.Note);
        if (!result.Ok)
        {
            TempData["ErrorMessage"] = result.ErrorMessage ?? "Could not start investigation.";
        }
        else
        {
            TempData["SuccessMessage"] = "Investigation started.";
        }

        return RedirectToAction(nameof(Details), new { id = model.ComplaintId });
    }

    // ---- Admin: Resolve -----------------------------------------------------

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Resolve(ComplaintResolveViewModel model)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        if (!ModelState.IsValid)
        {
            return RedirectToAction(nameof(Details), new { id = model.ComplaintId });
        }

        var result = await _complaintService.ResolveAsync(userId, model.ComplaintId, model.ConcurrencyToken, model.Note, model.ActionTaken);
        if (!result.Ok)
        {
            TempData["ErrorMessage"] = result.ErrorMessage ?? "Could not resolve the complaint.";
        }
        else
        {
            TempData["SuccessMessage"] = "Complaint resolved.";
        }

        return RedirectToAction(nameof(Details), new { id = model.ComplaintId });
    }

    // ---- Admin: Dismiss -----------------------------------------------------

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Dismiss(ComplaintDismissViewModel model)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        if (!ModelState.IsValid)
        {
            return RedirectToAction(nameof(Details), new { id = model.ComplaintId });
        }

        var result = await _complaintService.DismissAsync(userId, model.ComplaintId, model.ConcurrencyToken, model.Note);
        if (!result.Ok)
        {
            TempData["ErrorMessage"] = result.ErrorMessage ?? "Could not dismiss the complaint.";
        }
        else
        {
            TempData["SuccessMessage"] = "Complaint dismissed.";
        }

        return RedirectToAction(nameof(Details), new { id = model.ComplaintId });
    }
}
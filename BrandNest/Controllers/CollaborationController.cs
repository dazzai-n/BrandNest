using System;
using System.Threading.Tasks;
using BrandNest.Models;
using BrandNest.Services;
using BrandNest.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BrandNest.Controllers;

/// <summary>
/// R14 collaboration progress &amp; campaign tracking.
/// Thin controller: validates input and delegates all rules to ICollaborationService.
/// Only the two parties of a collaboration (brand owner + influencer) may access it.
/// </summary>
[Authorize(Roles = "BrandOwner,Influencer")]
public class CollaborationController : Controller
{
    private readonly ICollaborationService _collaborationService;

    public CollaborationController(ICollaborationService collaborationService)
    {
        _collaborationService = collaborationService;
    }

    private string? CurrentUserId => User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

    // ---- Mine (both parties) ---------------------------------------------

    [HttpGet]
    public async Task<IActionResult> Mine(CollaborationStage? stage)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var items = await _collaborationService.GetMineAsync(userId, stage);
        ViewData["StageFilter"] = stage;
        return View(items);
    }

    // ---- Details (both parties, 404 for outsiders) -----------------------

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var vm = await _collaborationService.GetDetailsAsync(userId, id);
        if (vm == null) return NotFound();
        return View(vm);
    }

    // ---- Influencer: submit for review -----------------------------------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitForReview(int id, Guid concurrencyToken)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var result = await _collaborationService.SubmitForReviewAsync(userId, id, concurrencyToken);
        if (result == null) return NotFound();
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Details), new { id });
        }

        TempData["SuccessMessage"] = "Submitted for review.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---- Brand owner: start review ---------------------------------------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StartReview(int id, Guid concurrencyToken)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var result = await _collaborationService.StartReviewAsync(userId, id, concurrencyToken);
        if (result == null) return NotFound();
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Details), new { id });
        }

        TempData["SuccessMessage"] = "Review started.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---- Brand owner: complete -------------------------------------------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id, Guid concurrencyToken)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var result = await _collaborationService.CompleteAsync(userId, id, concurrencyToken);
        if (result == null) return NotFound();
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Details), new { id });
        }

        TempData["SuccessMessage"] = "Collaboration completed.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---- Brand owner: add deliverable ------------------------------------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddDeliverable(AddDeliverableViewModel model)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Please correct the errors and try again.";
            return RedirectToAction(nameof(Details), new { id = model.CollaborationId });
        }

        var result = await _collaborationService.AddDeliverableAsync(userId, model.CollaborationId, model.ConcurrencyToken, model);
        if (result == null) return NotFound();
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Details), new { id = model.CollaborationId });
        }

        TempData["SuccessMessage"] = "Deliverable added.";
        return RedirectToAction(nameof(Details), new { id = model.CollaborationId });
    }

    // ---- Influencer: submit a deliverable --------------------------------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitDeliverable(SubmitDeliverableViewModel model)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Please correct the errors and try again.";
            return RedirectToAction(nameof(Details), new { id = model.CollaborationId });
        }

        var result = await _collaborationService.SubmitDeliverableAsync(userId, model.DeliverableId, model.ConcurrencyToken, model);
        if (result == null) return NotFound();
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Details), new { id = model.CollaborationId });
        }

        TempData["SuccessMessage"] = "Deliverable submitted.";
        return RedirectToAction(nameof(Details), new { id = result.CollaborationId });
    }

    // ---- Brand owner: approve a deliverable ------------------------------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveDeliverable(int id, Guid concurrencyToken, int collaborationId)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var result = await _collaborationService.ApproveDeliverableAsync(userId, id, concurrencyToken);
        if (result == null) return NotFound();
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Details), new { id = collaborationId });
        }

        TempData["SuccessMessage"] = "Deliverable approved.";
        return RedirectToAction(nameof(Details), new { id = result.CollaborationId });
    }

    // ---- Brand owner: request revision -----------------------------------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestRevision(RequestRevisionViewModel model)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Feedback is required when requesting a revision.";
            return RedirectToAction(nameof(Details), new { id = model.CollaborationId });
        }

        var result = await _collaborationService.RequestRevisionAsync(userId, model.DeliverableId, model.ConcurrencyToken, model);
        if (result == null) return NotFound();
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Details), new { id = model.CollaborationId });
        }

        TempData["SuccessMessage"] = "Revision requested.";
        return RedirectToAction(nameof(Details), new { id = result.CollaborationId });
    }
}
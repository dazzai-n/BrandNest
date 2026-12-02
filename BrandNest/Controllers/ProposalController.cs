using System;
using System.Linq;
using System.Threading.Tasks;
using BrandNest.Data;
using BrandNest.Models;
using BrandNest.Services;
using BrandNest.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BrandNest.Controllers;

/// <summary>
/// R13 collaboration proposal &amp; negotiation workflow.
/// Thin controller: validates input and delegates all rules to IProposalService.
/// </summary>
[Authorize(Roles = "BrandOwner,Influencer")]
public class ProposalController : Controller
{
    private readonly IProposalService _proposalService;
    private readonly AppDbContext _context;

    public ProposalController(IProposalService proposalService, AppDbContext context)
    {
        _proposalService = proposalService;
        _context = context;
    }

    private string? CurrentUserId => User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

    // ---- Create (BrandOwner only) ----------------------------------------

    [Authorize(Roles = "BrandOwner")]
    [HttpGet]
    public async Task<IActionResult> Create(int influencerProfileId)
    {
        var influencer = await _context.InfluencerProfiles
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.Id == influencerProfileId);
        if (influencer == null || influencer.User == null)
        {
            return NotFound();
        }

        var model = new ProposalCreateViewModel
        {
            InfluencerProfileId = influencerProfileId,
            Deadline = DateTime.UtcNow.AddDays(30)
        };
        await PopulateBrandsAsync(model);
        ViewData["InfluencerName"] = influencer.User.Name;
        return View(model);
    }

    [Authorize(Roles = "BrandOwner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProposalCreateViewModel model)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        // Re-validate the influencer exists for a friendly re-render.
        var influencer = await _context.InfluencerProfiles
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.Id == model.InfluencerProfileId);
        if (influencer == null || influencer.User == null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            await PopulateBrandsAsync(model);
            ViewData["InfluencerName"] = influencer.User.Name;
            return View(model);
        }

        var result = await _proposalService.CreateAsync(userId, model);
        if (!result.Success)
        {
            ModelState.AddModelError("", result.ErrorMessage ?? "Could not create the proposal.");
            await PopulateBrandsAsync(model);
            ViewData["InfluencerName"] = influencer.User.Name;
            return View(model);
        }

        TempData["SuccessMessage"] = "Proposal sent successfully.";
        return RedirectToAction(nameof(Details), new { id = result.ProposalId });
    }

    // ---- Mine (both roles) -----------------------------------------------

    [HttpGet]
    public async Task<IActionResult> Mine(ProposalStatus? status)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var items = await _proposalService.GetMineAsync(userId, status);
        ViewData["StatusFilter"] = status;
        return View(items);
    }

    // ---- Details (both roles, 404 for outsiders) -------------------------

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var vm = await _proposalService.GetDetailsAsync(userId, id);
        if (vm == null) return NotFound();
        return View(vm);
    }

    // ---- Counter ----------------------------------------------------------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Counter(ProposalCounterViewModel model)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var result = await _proposalService.SendCounterAsync(userId, model.ProposalId, model.ConcurrencyToken, model);
        if (result == null) return NotFound();
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Details), new { id = model.ProposalId });
        }

        TempData["SuccessMessage"] = "Counter-offer sent.";
        return RedirectToAction(nameof(Details), new { id = model.ProposalId });
    }

    // ---- Accept -----------------------------------------------------------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Accept(int id, Guid concurrencyToken)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var result = await _proposalService.AcceptAsync(userId, id, concurrencyToken);
        if (result == null) return NotFound();
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Details), new { id });
        }

        TempData["SuccessMessage"] = "Proposal accepted.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---- Reject -----------------------------------------------------------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, Guid concurrencyToken)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var result = await _proposalService.RejectAsync(userId, id, concurrencyToken);
        if (result == null) return NotFound();
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Details), new { id });
        }

        TempData["SuccessMessage"] = "Proposal rejected.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---- Withdraw ---------------------------------------------------------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Withdraw(int id, Guid concurrencyToken)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var result = await _proposalService.WithdrawAsync(userId, id, concurrencyToken);
        if (result == null) return NotFound();
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Details), new { id });
        }

        TempData["SuccessMessage"] = "Proposal withdrawn.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---- Message ----------------------------------------------------------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Message(ProposalMessageViewModel model)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var result = await _proposalService.SendMessageAsync(userId, model.ProposalId, model.ConcurrencyToken, model);
        if (result == null) return NotFound();
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Details), new { id = model.ProposalId });
        }

        TempData["SuccessMessage"] = "Message sent.";
        return RedirectToAction(nameof(Details), new { id = model.ProposalId });
    }

    // ---- Helper -----------------------------------------------------------

    private async Task PopulateBrandsAsync(ProposalCreateViewModel model)
    {
        var userId = CurrentUserId;
        var brands = await _context.Brands
            .Where(b => b.OwnerId == userId)
            .OrderBy(b => b.Name)
            .Select(b => new SelectListItem { Value = b.Id.ToString(), Text = b.Name })
            .ToListAsync();
        model.AvailableBrands = brands;
    }
}
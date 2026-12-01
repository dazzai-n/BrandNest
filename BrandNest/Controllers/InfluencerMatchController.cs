using BrandNest.Data;
using BrandNest.Models;
using BrandNest.Services;
using BrandNest.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace BrandNest.Controllers;

/// <summary>
/// Controller for influencer discovery and matching features.
/// Accessible to authenticated BrandOwners, Influencers, and Members.
/// </summary>
[Authorize(Roles = "BrandOwner,Influencer,Member,Admin")]
public class InfluencerMatchController : Controller
{
    private readonly IInfluencerMatchService _matchService;
    private readonly AppDbContext _context;

    public InfluencerMatchController(IInfluencerMatchService matchService, AppDbContext context)
    {
        _matchService = matchService;
        _context = context;
    }

    /// <summary>
    /// Influencer directory with filtering, sorting, and pagination.
    /// Public to all logged-in users.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Index(InfluencerFilterViewModel filter, int page = 1)
    {
        const int pageSize = 12;

        // Populate dropdown options
        filter.AvailableCategories = await _context.InfluencerProfiles
            .Where(p => p.IsAvailable)
            .Select(p => p.ContentCategory)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync<string>();

        filter.AvailableLocations = await _context.InfluencerProfiles
            .Where(p => p.IsAvailable && p.Location != null)
            .Select(p => p.Location!)
            .Distinct()
            .OrderBy(l => l)
            .ToListAsync<string>();

        var result = await _matchService.SearchAsync(filter, page, pageSize);
        ViewData["Filter"] = filter;
        return View(result);
    }

    /// <summary>
    /// Detailed view of an influencer profile.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var profile = await _matchService.GetProfileAsync(id);
        if (profile == null)
        {
            return NotFound();
        }
        return View(profile);
    }

    /// <summary>
    /// Match page for BrandOwners: select one of their brands and optional filters to find matching influencers.
    /// Only BrandOwners can access this.
    /// </summary>
    [Authorize(Roles = "BrandOwner")]
    [HttpGet]
    public async Task<IActionResult> Match()
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var brands = await _context.Brands
            .Where(b => b.OwnerId == userId)
            .Select(b => new SelectListItem
            {
                Value = b.Id.ToString(),
                Text = b.Name + " (Budget: " + (b.CollaborationBudget.HasValue ? b.CollaborationBudget.Value.ToString("C0") : "Not set") + ")"
            })
            .ToListAsync<SelectListItem>();

        ViewData["Brands"] = brands;
        return View(new MatchFilterViewModel());
    }

    /// <summary>
    /// POST: Execute matching for a brand with optional filters.
    /// </summary>
    [Authorize(Roles = "BrandOwner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Match(MatchFilterViewModel filter)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        // Verify the brand belongs to this brand owner
        var brand = await _context.Brands
            .Include(b => b.Category)
            .FirstOrDefaultAsync<Brand>(b => b.Id == filter.BrandId && b.OwnerId == userId);

        if (brand == null)
        {
            ModelState.AddModelError("BrandId", "You can only match using your own brands.");
            var brands = await _context.Brands
                .Where(b => b.OwnerId == userId)
                .Select(b => new SelectListItem
                {
                    Value = b.Id.ToString(),
                    Text = b.Name + " (Budget: " + (b.CollaborationBudget.HasValue ? b.CollaborationBudget.Value.ToString("C0") : "Not set") + ")"
                })
                .ToListAsync<SelectListItem>();
            ViewData["Brands"] = brands;
            return View(filter);
        }

        var matches = await _matchService.GetMatchesForBrandAsync(
            filter.BrandId,
            filter.Budget ?? brand.CollaborationBudget,
            filter.Location,
            filter.MinAudience);

        var brandsList = await _context.Brands
            .Where(b => b.OwnerId == userId)
            .Select(b => new SelectListItem
            {
                Value = b.Id.ToString(),
                Text = b.Name + " (Budget: " + (b.CollaborationBudget.HasValue ? b.CollaborationBudget.Value.ToString("C0") : "Not set") + ")"
            })
            .ToListAsync<SelectListItem>();

        ViewData["Brands"] = brandsList;
        ViewData["SelectedBrand"] = brand;
        ViewData["Filter"] = filter;
        return View("MatchResults", matches);
    }

    /// <summary>
    /// Influencer's own profile edit page (GET).
    /// Only Influencers can access this.
    /// </summary>
    [Authorize(Roles = "Influencer")]
    [HttpGet]
    public async Task<IActionResult> MyProfile()
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var profile = await _context.InfluencerProfiles
            .FirstOrDefaultAsync<InfluencerProfile>(p => p.UserId == userId);

        if (profile == null)
        {
            // Create empty profile if doesn't exist
            profile = new InfluencerProfile { UserId = userId, ContentCategory = "", AudienceSize = "" };
        }

        var model = new InfluencerProfileEditViewModel
        {
            ContentCategory = profile.ContentCategory,
            AudienceSize = profile.AudienceSize,
            Location = profile.Location,
            BudgetRange = profile.BudgetRange,
            BudgetMin = profile.BudgetMin,
            BudgetMax = profile.BudgetMax,
            AudienceInfo = profile.AudienceInfo,
            Bio = profile.Bio,
            IsAvailable = profile.IsAvailable,
            AvailableCategories = await _context.InfluencerProfiles
                .Select(p => p.ContentCategory)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync<string>()
        };

        return View(model);
    }

    /// <summary>
    /// Influencer's own profile edit page (POST).
    /// </summary>
    [Authorize(Roles = "Influencer")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MyProfile(InfluencerProfileEditViewModel model)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        model.AvailableCategories = await _context.InfluencerProfiles
            .Select(p => p.ContentCategory)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync<string>();

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var success = await _matchService.UpdateOwnProfileAsync(userId, model);
        if (!success)
        {
            ModelState.AddModelError("", "Profile not found. Please try again.");
            return View(model);
        }

        TempData["SuccessMessage"] = "Profile updated successfully.";
        return RedirectToAction(nameof(MyProfile));
    }

    /// <summary>
    /// Find brands that match the influencer's category.
    /// Only Influencers can access this.
    /// </summary>
    [Authorize(Roles = "Influencer")]
    [HttpGet]
    public async Task<IActionResult> FindBrands()
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var profile = await _context.InfluencerProfiles
            .FirstOrDefaultAsync<InfluencerProfile>(p => p.UserId == userId);

        var matches = await _matchService.GetMatchingBrandsForInfluencerAsync(userId);

        if (profile != null)
        {
            ViewBag.UserCategory = profile.ContentCategory;
        }

        return View(matches);
    }
}

/// <summary>
/// View model for match filters from a brand owner.
/// </summary>
public class MatchFilterViewModel
{
    [Required]
    [Display(Name = "Your Brand")]
    public int BrandId { get; set; }

    [Display(Name = "Budget Override")]
    [DataType(DataType.Currency)]
    public decimal? Budget { get; set; }

    [Display(Name = "Location")]
    public string? Location { get; set; }

    [Display(Name = "Minimum Audience")]
    public int? MinAudience { get; set; }
}
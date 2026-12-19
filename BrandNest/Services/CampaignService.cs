using System.Text.RegularExpressions;
using BrandNest.Data;
using BrandNest.Models;
using BrandNest.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BrandNest.Services;

/// <summary>
/// R4: campaigns and promotions.
///
/// Status rules (who: the brand owner only):
/// | Action   | From            | To        | Extra rule                          |
/// | Launch   | Draft           | Active    | end date is today or later          |
/// | Complete | Active          | Completed |                                     |
/// | Cancel   | Draft, Active   | Cancelled |                                     |
/// | Edit     | Draft, Active   | (same)    | start &lt;= end                        |
/// | Delete   | Draft           | (removed) | campaigns that ran are kept for R8  |
/// Completed and Cancelled are final. Promotions can be changed while Draft/Active.
///
/// Every change checks and rotates the campaign's ConcurrencyToken (same protection as R13/R14/R19/R20).
/// Dates are calendar dates compared with today's UTC date.
/// </summary>
public class CampaignService : ICampaignService
{
    public const int MaxCampaignsPerBrand = 200;
    public const int MaxPromotionsPerCampaign = 10;

    private readonly AppDbContext _context;

    public CampaignService(AppDbContext context)
    {
        _context = context;
    }

    private static DateTime Today => DateTime.UtcNow.Date;

    private static bool IsOpen(CampaignStatus status) => status is CampaignStatus.Draft or CampaignStatus.Active;

    // ---- Owner: read ---------------------------------------------------------------

    public async Task<CampaignManageViewModel?> GetManageAsync(string ownerUserId, int brandId)
    {
        var brand = await _context.Brands.AsNoTracking().FirstOrDefaultAsync(b => b.Id == brandId && b.OwnerId == ownerUserId);
        if (brand == null) return null;

        var rows = await _context.Campaigns.AsNoTracking()
            .Where(c => c.BrandId == brandId)
            .Select(c => new CampaignRowViewModel
            {
                Id = c.Id,
                Title = c.Title,
                Type = c.Type,
                Status = c.Status,
                StartDate = c.StartDate,
                EndDate = c.EndDate,
                PromotionCount = c.Promotions.Count
            }).ToListAsync();

        return new CampaignManageViewModel
        {
            BrandId = brand.Id,
            BrandName = brand.Name,
            // Open campaigns first (Draft, Active), then by start date (newest first).
            Campaigns = rows.OrderBy(r => IsOpen(r.Status) ? 0 : 1).ThenBy(r => r.Status).ThenByDescending(r => r.StartDate).ToList()
        };
    }

    public async Task<CampaignFormViewModel?> GetCreateFormAsync(string ownerUserId, int brandId)
    {
        var brand = await _context.Brands.AsNoTracking().FirstOrDefaultAsync(b => b.Id == brandId && b.OwnerId == ownerUserId);
        return brand == null ? null : new CampaignFormViewModel { BrandId = brand.Id, BrandName = brand.Name };
    }

    public async Task<CampaignFormViewModel?> GetEditFormAsync(string ownerUserId, int campaignId)
    {
        return await _context.Campaigns.AsNoTracking()
            .Where(c => c.Id == campaignId && c.Brand!.OwnerId == ownerUserId)
            .Select(c => new CampaignFormViewModel
            {
                Id = c.Id,
                BrandId = c.BrandId,
                BrandName = c.Brand!.Name,
                Title = c.Title,
                Type = c.Type,
                Goal = c.Goal,
                Description = c.Description,
                StartDate = c.StartDate,
                EndDate = c.EndDate,
                ConcurrencyToken = c.ConcurrencyToken
            }).FirstOrDefaultAsync();
    }

    // ---- Owner: campaigns ----------------------------------------------------------

    public async Task<ICampaignService.CampaignActionResult> CreateAsync(string ownerUserId, CampaignFormViewModel model)
    {
        if (!await BrandAccess.IsOwnerAsync(_context, model.BrandId, ownerUserId))
            return ICampaignService.CampaignActionResult.Missing();

        var error = ValidateCampaign(model);
        if (error != null) return ICampaignService.CampaignActionResult.Fail(error);

        if (await _context.Campaigns.CountAsync(c => c.BrandId == model.BrandId) >= MaxCampaignsPerBrand)
            return ICampaignService.CampaignActionResult.Fail($"A brand can have at most {MaxCampaignsPerBrand} campaigns.");

        var campaign = new Campaign
        {
            BrandId = model.BrandId,
            Title = model.Title.Trim(),
            Type = model.Type,
            Status = CampaignStatus.Draft,
            Goal = model.Goal.Trim(),
            Description = Clean(model.Description),
            StartDate = model.StartDate.Date,
            EndDate = model.EndDate.Date,
            CreatedAt = DateTime.UtcNow,
            ConcurrencyToken = Guid.NewGuid()
        };
        _context.Campaigns.Add(campaign);
        await _context.SaveChangesAsync();

        return ICampaignService.CampaignActionResult.Success(campaign.Id, campaign.BrandId);
    }

    public async Task<ICampaignService.CampaignActionResult> UpdateAsync(string ownerUserId, CampaignFormViewModel model)
    {
        var campaign = await OwnedCampaignAsync(ownerUserId, model.Id);
        if (campaign == null) return ICampaignService.CampaignActionResult.Missing();
        if (campaign.ConcurrencyToken != model.ConcurrencyToken) return ICampaignService.CampaignActionResult.Fail(ICampaignService.StaleMessage, campaign.Id);
        if (!IsOpen(campaign.Status)) return ICampaignService.CampaignActionResult.Fail($"A {campaign.Status} campaign can no longer be edited.", campaign.Id);

        var error = ValidateCampaign(model);
        if (error != null) return ICampaignService.CampaignActionResult.Fail(error, campaign.Id);

        // Existing promotions must still fit inside the new dates.
        if (await _context.Promotions.AnyAsync(p => p.CampaignId == campaign.Id &&
                (p.ValidFrom < model.StartDate.Date || p.ValidTo > model.EndDate.Date)))
            return ICampaignService.CampaignActionResult.Fail("Some promotions fall outside the new dates. Adjust or delete them first.", campaign.Id);

        campaign.Title = model.Title.Trim();
        campaign.Type = model.Type;
        campaign.Goal = model.Goal.Trim();
        campaign.Description = Clean(model.Description);
        campaign.StartDate = model.StartDate.Date;
        campaign.EndDate = model.EndDate.Date;

        return await SaveWithNewTokenAsync(campaign);
    }

    public Task<ICampaignService.CampaignActionResult> LaunchAsync(string ownerUserId, int campaignId, Guid expectedToken)
        => TransitionAsync(ownerUserId, campaignId, expectedToken, c =>
        {
            if (c.Status != CampaignStatus.Draft) return "Only a Draft campaign can be launched.";
            if (c.EndDate < Today) return "This campaign's end date has passed. Edit the dates before launching.";
            c.Status = CampaignStatus.Active;
            // R16 hook (teammate): followers of the brand could be notified about the launch here.
            return null;
        });

    public Task<ICampaignService.CampaignActionResult> CompleteAsync(string ownerUserId, int campaignId, Guid expectedToken)
        => TransitionAsync(ownerUserId, campaignId, expectedToken, c =>
        {
            if (c.Status != CampaignStatus.Active) return "Only an Active campaign can be completed.";
            c.Status = CampaignStatus.Completed;
            return null;
        });

    public Task<ICampaignService.CampaignActionResult> CancelAsync(string ownerUserId, int campaignId, Guid expectedToken)
        => TransitionAsync(ownerUserId, campaignId, expectedToken, c =>
        {
            if (!IsOpen(c.Status)) return "Only a Draft or Active campaign can be cancelled.";
            c.Status = CampaignStatus.Cancelled;
            return null;
        });

    public async Task<ICampaignService.CampaignActionResult> DeleteAsync(string ownerUserId, int campaignId, Guid expectedToken)
    {
        var campaign = await OwnedCampaignAsync(ownerUserId, campaignId);
        if (campaign == null) return ICampaignService.CampaignActionResult.Missing();
        if (campaign.ConcurrencyToken != expectedToken) return ICampaignService.CampaignActionResult.Fail(ICampaignService.StaleMessage, campaign.Id);
        if (campaign.Status != CampaignStatus.Draft)
            return ICampaignService.CampaignActionResult.Fail("Only Draft campaigns can be deleted. Cancel it instead.", campaign.Id);

        _context.Campaigns.Remove(campaign); // promotions are removed by cascade
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return ICampaignService.CampaignActionResult.Fail(ICampaignService.StaleMessage, campaign.Id);
        }
        return ICampaignService.CampaignActionResult.Success(campaign.Id, campaign.BrandId);
    }

    // ---- Owner: promotions ---------------------------------------------------------

    public async Task<PromotionFormViewModel?> GetAddPromotionFormAsync(string ownerUserId, int campaignId)
    {
        var c = await OwnedCampaignAsync(ownerUserId, campaignId, tracking: false);
        if (c == null) return null;

        return new PromotionFormViewModel
        {
            CampaignId = c.Id,
            CampaignTitle = c.Title,
            CampaignStart = c.StartDate,
            CampaignEnd = c.EndDate,
            ValidFrom = c.StartDate < Today && c.EndDate >= Today ? Today : c.StartDate,
            ValidTo = c.EndDate,
            ConcurrencyToken = c.ConcurrencyToken
        };
    }

    public async Task<PromotionFormViewModel?> GetEditPromotionFormAsync(string ownerUserId, int promotionId)
    {
        return await _context.Promotions.AsNoTracking()
            .Where(p => p.Id == promotionId && p.Campaign!.Brand!.OwnerId == ownerUserId)
            .Select(p => new PromotionFormViewModel
            {
                Id = p.Id,
                CampaignId = p.CampaignId,
                CampaignTitle = p.Campaign!.Title,
                CampaignStart = p.Campaign.StartDate,
                CampaignEnd = p.Campaign.EndDate,
                Title = p.Title,
                Code = p.Code,
                DiscountPercent = p.DiscountPercent,
                Description = p.Description,
                ValidFrom = p.ValidFrom,
                ValidTo = p.ValidTo,
                ConcurrencyToken = p.Campaign.ConcurrencyToken
            }).FirstOrDefaultAsync();
    }

    public async Task<ICampaignService.CampaignActionResult> AddPromotionAsync(string ownerUserId, PromotionFormViewModel model)
    {
        var campaign = await OwnedCampaignAsync(ownerUserId, model.CampaignId);
        if (campaign == null) return ICampaignService.CampaignActionResult.Missing();

        var error = await ValidatePromotionAsync(campaign, model, excludePromotionId: null);
        if (error != null) return ICampaignService.CampaignActionResult.Fail(error, campaign.Id);

        if (await _context.Promotions.CountAsync(p => p.CampaignId == campaign.Id) >= MaxPromotionsPerCampaign)
            return ICampaignService.CampaignActionResult.Fail($"A campaign can have at most {MaxPromotionsPerCampaign} promotions.", campaign.Id);

        _context.Promotions.Add(new Promotion
        {
            CampaignId = campaign.Id,
            Title = model.Title.Trim(),
            Code = NormalizeCode(model.Code),
            DiscountPercent = model.DiscountPercent,
            Description = Clean(model.Description),
            ValidFrom = model.ValidFrom.Date,
            ValidTo = model.ValidTo.Date
        });
        return await SaveWithNewTokenAsync(campaign);
    }

    public async Task<ICampaignService.CampaignActionResult> UpdatePromotionAsync(string ownerUserId, PromotionFormViewModel model)
    {
        var promotion = await _context.Promotions
            .Include(p => p.Campaign)
            .FirstOrDefaultAsync(p => p.Id == model.Id && p.Campaign!.Brand!.OwnerId == ownerUserId);
        if (promotion == null) return ICampaignService.CampaignActionResult.Missing();
        var campaign = promotion.Campaign!;

        var error = await ValidatePromotionAsync(campaign, model, excludePromotionId: promotion.Id);
        if (error != null) return ICampaignService.CampaignActionResult.Fail(error, campaign.Id);

        promotion.Title = model.Title.Trim();
        promotion.Code = NormalizeCode(model.Code);
        promotion.DiscountPercent = model.DiscountPercent;
        promotion.Description = Clean(model.Description);
        promotion.ValidFrom = model.ValidFrom.Date;
        promotion.ValidTo = model.ValidTo.Date;
        return await SaveWithNewTokenAsync(campaign);
    }

    public async Task<ICampaignService.CampaignActionResult> DeletePromotionAsync(string ownerUserId, int promotionId, Guid expectedToken)
    {
        var promotion = await _context.Promotions
            .Include(p => p.Campaign)
            .FirstOrDefaultAsync(p => p.Id == promotionId && p.Campaign!.Brand!.OwnerId == ownerUserId);
        if (promotion == null) return ICampaignService.CampaignActionResult.Missing();
        var campaign = promotion.Campaign!;

        if (campaign.ConcurrencyToken != expectedToken) return ICampaignService.CampaignActionResult.Fail(ICampaignService.StaleMessage, campaign.Id);
        if (!IsOpen(campaign.Status)) return ICampaignService.CampaignActionResult.Fail($"Promotions of a {campaign.Status} campaign can no longer be changed.", campaign.Id);

        _context.Promotions.Remove(promotion);
        return await SaveWithNewTokenAsync(campaign);
    }

    // ---- Public ----------------------------------------------------------------------

    public async Task<CampaignDetailsViewModel?> GetDetailsAsync(int campaignId, string? userId)
    {
        var c = await _context.Campaigns.AsNoTracking()
            .Include(x => x.Brand).ThenInclude(b => b!.Category)
            .Include(x => x.Promotions)
            .FirstOrDefaultAsync(x => x.Id == campaignId);
        if (c == null) return null;

        var isOwner = userId != null && c.Brand!.OwnerId == userId;
        var isPublic = c.Status is CampaignStatus.Active or CampaignStatus.Completed;
        if (!isPublic && !isOwner) return null;

        var open = IsOpen(c.Status);
        return new CampaignDetailsViewModel
        {
            Campaign = ToCard(c),
            CreatedAt = c.CreatedAt,
            ConcurrencyToken = c.ConcurrencyToken,
            Promotions = c.Promotions
                .OrderBy(p => p.ValidFrom).ThenBy(p => p.Title)
                .Select(ToPromotion)
                // Owners see every promotion; members only promotions that have not expired.
                .Where(p => isOwner || p.ValidTo >= Today)
                .ToList(),
            IsOwner = isOwner,
            CanEdit = isOwner && open,
            CanLaunch = isOwner && c.Status == CampaignStatus.Draft,
            CanComplete = isOwner && c.Status == CampaignStatus.Active,
            CanCancel = isOwner && open,
            CanDelete = isOwner && c.Status == CampaignStatus.Draft,
            CanManagePromotions = isOwner && open
        };
    }

    public async Task<CampaignBrowseViewModel> BrowseAsync(CampaignBrowseFilterViewModel filter, int pageSize = 12)
    {
        var today = Today;
        var query = _context.Campaigns.AsNoTracking()
            .Where(c => c.Status == CampaignStatus.Active && c.EndDate >= today);

        if (!string.IsNullOrWhiteSpace(filter.Keyword))
        {
            var keyword = filter.Keyword.Trim().ToLower();
            query = query.Where(c => c.Title.ToLower().Contains(keyword) || c.Brand!.Name.ToLower().Contains(keyword)
                                     || (c.Description != null && c.Description.ToLower().Contains(keyword)));
        }
        if (filter.Type.HasValue) query = query.Where(c => c.Type == filter.Type.Value);
        if (filter.CategoryId is > 0) query = query.Where(c => c.Brand!.CategoryId == filter.CategoryId);

        // Running campaigns first (ending soonest), then upcoming ones.
        query = query.OrderBy(c => c.StartDate > today).ThenBy(c => c.EndDate).ThenBy(c => c.Id);

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        filter.Page = Math.Clamp(filter.Page, 1, totalPages);

        var items = await CardQuery(query).Skip((filter.Page - 1) * pageSize).Take(pageSize).ToListAsync();
        foreach (var item in items) item.IsUpcoming = item.StartDate > today;

        return new CampaignBrowseViewModel
        {
            Filter = filter,
            Categories = await _context.Categories.AsNoTracking().OrderBy(c => c.Name)
                .Select(c => new CategoryOptionViewModel { Id = c.Id, Name = c.Name }).ToListAsync(),
            Results = new PagedResult<CampaignCardViewModel>
            {
                Items = items,
                TotalCount = total,
                PageNumber = filter.Page,
                PageSize = pageSize
            }
        };
    }

    public async Task<BrandCampaignsViewModel> GetBrandCampaignsAsync(int brandId)
    {
        var today = Today;
        var current = await CardQuery(_context.Campaigns.AsNoTracking()
                .Where(c => c.BrandId == brandId && c.Status == CampaignStatus.Active && c.EndDate >= today)
                .OrderBy(c => c.StartDate))
            .ToListAsync();
        foreach (var item in current) item.IsUpcoming = item.StartDate > today;

        var past = await CardQuery(_context.Campaigns.AsNoTracking()
                .Where(c => c.BrandId == brandId && c.Status == CampaignStatus.Completed)
                .OrderByDescending(c => c.EndDate))
            .Take(6)
            .ToListAsync();

        return new BrandCampaignsViewModel { Current = current, Past = past };
    }

    // ---- Helpers ------------------------------------------------------------------

    private Task<Campaign?> OwnedCampaignAsync(string ownerUserId, int campaignId, bool tracking = true)
    {
        var query = tracking ? _context.Campaigns : _context.Campaigns.AsNoTracking();
        return query.FirstOrDefaultAsync(c => c.Id == campaignId && c.Brand!.OwnerId == ownerUserId);
    }

    /// <summary>Shared shape of Launch/Complete/Cancel: load, check token, apply rule, rotate token, save.</summary>
    private async Task<ICampaignService.CampaignActionResult> TransitionAsync(
        string ownerUserId, int campaignId, Guid expectedToken, Func<Campaign, string?> apply)
    {
        var campaign = await OwnedCampaignAsync(ownerUserId, campaignId);
        if (campaign == null) return ICampaignService.CampaignActionResult.Missing();
        if (campaign.ConcurrencyToken != expectedToken) return ICampaignService.CampaignActionResult.Fail(ICampaignService.StaleMessage, campaign.Id);

        var error = apply(campaign);
        if (error != null) return ICampaignService.CampaignActionResult.Fail(error, campaign.Id);

        return await SaveWithNewTokenAsync(campaign);
    }

    /// <summary>Rotates the token and saves once; a concurrent save by someone else becomes the stale message.</summary>
    private async Task<ICampaignService.CampaignActionResult> SaveWithNewTokenAsync(Campaign campaign)
    {
        campaign.ConcurrencyToken = Guid.NewGuid();
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return ICampaignService.CampaignActionResult.Fail(ICampaignService.StaleMessage, campaign.Id);
        }
        return ICampaignService.CampaignActionResult.Success(campaign.Id, campaign.BrandId);
    }

    private static string? ValidateCampaign(CampaignFormViewModel model)
    {
        if (model.Title.Trim().Length < 3) return "Title must be at least 3 characters.";
        if (model.Goal.Trim().Length < 5) return "Goal must be at least 5 characters.";
        if (!Enum.IsDefined(model.Type)) return "Please choose a campaign type.";
        if (model.EndDate.Date < model.StartDate.Date) return "The end date must be on or after the start date.";
        if ((model.EndDate.Date - model.StartDate.Date).TotalDays > 366) return "A campaign can last at most one year.";
        return null;
    }

    /// <summary>Token, open status, dates inside the campaign, and a code unique within the brand.</summary>
    private async Task<string?> ValidatePromotionAsync(Campaign campaign, PromotionFormViewModel model, int? excludePromotionId)
    {
        if (campaign.ConcurrencyToken != model.ConcurrencyToken) return ICampaignService.StaleMessage;
        if (!IsOpen(campaign.Status)) return $"Promotions of a {campaign.Status} campaign can no longer be changed.";
        if (model.Title.Trim().Length < 3) return "Title must be at least 3 characters.";
        if (model.DiscountPercent is < 1 or > 90) return "Discount must be between 1 and 90 percent.";
        if (model.ValidTo.Date < model.ValidFrom.Date) return "'Valid to' must be on or after 'Valid from'.";
        if (model.ValidFrom.Date < campaign.StartDate || model.ValidTo.Date > campaign.EndDate)
            return $"Promotion dates must be within the campaign ({campaign.StartDate:yyyy-MM-dd} to {campaign.EndDate:yyyy-MM-dd}).";

        var code = NormalizeCode(model.Code);
        if (code != null)
        {
            if (!Regex.IsMatch(code, "^[A-Z0-9-]{3,30}$")) return "Code must be 3-30 letters, digits or dashes.";
            var taken = await _context.Promotions.AnyAsync(p => p.Code == code
                                                               && p.Campaign!.BrandId == campaign.BrandId
                                                               && (excludePromotionId == null || p.Id != excludePromotionId));
            if (taken) return $"The code {code} is already used by another promotion of this brand.";
        }
        return null;
    }

    private static IQueryable<CampaignCardViewModel> CardQuery(IQueryable<Campaign> campaigns)
    {
        return campaigns.Select(c => new CampaignCardViewModel
        {
            Id = c.Id,
            Title = c.Title,
            Type = c.Type,
            Status = c.Status,
            Goal = c.Goal,
            Description = c.Description,
            StartDate = c.StartDate,
            EndDate = c.EndDate,
            BrandId = c.BrandId,
            BrandName = c.Brand!.Name,
            CategoryName = c.Brand.Category != null ? c.Brand.Category.Name : "",
            BrandIsVerified = c.Brand.IsVerified,
            PromotionCount = c.Promotions.Count,
            BestDiscountPercent = c.Promotions.Max(p => p.DiscountPercent)
        });
    }

    private static CampaignCardViewModel ToCard(Campaign c) => new()
    {
        Id = c.Id,
        Title = c.Title,
        Type = c.Type,
        Status = c.Status,
        Goal = c.Goal,
        Description = c.Description,
        StartDate = c.StartDate,
        EndDate = c.EndDate,
        BrandId = c.BrandId,
        BrandName = c.Brand?.Name ?? "",
        CategoryName = c.Brand?.Category?.Name ?? "",
        BrandIsVerified = c.Brand?.IsVerified ?? false,
        PromotionCount = c.Promotions.Count,
        BestDiscountPercent = c.Promotions.Max(p => p.DiscountPercent),
        IsUpcoming = c.Status == CampaignStatus.Active && c.StartDate > Today
    };

    private static PromotionViewModel ToPromotion(Promotion p) => new()
    {
        Id = p.Id,
        Title = p.Title,
        Code = p.Code,
        DiscountPercent = p.DiscountPercent,
        Description = p.Description,
        ValidFrom = p.ValidFrom,
        ValidTo = p.ValidTo,
        IsCurrent = p.ValidFrom <= Today && p.ValidTo >= Today
    };

    private static string? NormalizeCode(string? code) => string.IsNullOrWhiteSpace(code) ? null : code.Trim().ToUpperInvariant();

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

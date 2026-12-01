using BrandNest.Data;
using BrandNest.Models;
using BrandNest.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BrandNest.Services;

/// <summary>
/// Service for influencer discovery and matching with rule-based scoring.
/// Match score (0-100) breakdown:
/// - Category match: 40 points (brand Category name vs influencer ContentCategory, case-insensitive)
/// - Budget fit: 30 points (influencer budget range overlaps the brand's collaboration budget)
/// - Audience size: 20 points (scaled against chosen minimum audience)
/// - Location match: 10 points (exact location string match, case-insensitive)
/// Weights are constants for easy explanation and adjustment.
/// </summary>
public class InfluencerMatchService : IInfluencerMatchService
{
    private readonly AppDbContext _context;

    // Match score weights - documented for viva explanation
    private const int CategoryWeight = 40;
    private const int BudgetWeight = 30;
    private const int AudienceWeight = 20;
    private const int LocationWeight = 10;
    private const int MaxScore = CategoryWeight + BudgetWeight + AudienceWeight + LocationWeight; // 100

    public InfluencerMatchService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResult<InfluencerCardViewModel>> SearchAsync(InfluencerFilterViewModel filter, int page = 1, int pageSize = 12)
    {
        var query = _context.InfluencerProfiles
            .Include(p => p.User)
            .Where(p => p.IsAvailable && p.User != null);

        // Keyword search (name, bio, category, location)
        if (!string.IsNullOrWhiteSpace(filter.Keyword))
        {
            var keyword = filter.Keyword.Trim().ToLower();
            query = query.Where(p =>
                (p.User != null && p.User.Name.ToLower().Contains(keyword)) ||
                p.ContentCategory.ToLower().Contains(keyword) ||
                (p.Location != null && p.Location.ToLower().Contains(keyword)) ||
                (p.Bio != null && p.Bio.ToLower().Contains(keyword)));
        }

        // Content category filter
        if (!string.IsNullOrWhiteSpace(filter.ContentCategory))
        {
            query = query.Where(p => p.ContentCategory == filter.ContentCategory);
        }

        // Location filter (partial match)
        if (!string.IsNullOrWhiteSpace(filter.Location))
        {
            query = query.Where(p => p.Location != null && p.Location.Contains(filter.Location));
        }

        // Audience size filter (min/max based on string ranges like "10k-50k")
        if (filter.MinAudienceSize.HasValue)
        {
            query = query.Where(p => ParseAudienceMin(p.AudienceSize) >= filter.MinAudienceSize.Value);
        }
        if (filter.MaxAudienceSize.HasValue)
        {
            query = query.Where(p => ParseAudienceMax(p.AudienceSize) <= filter.MaxAudienceSize.Value);
        }

        // Budget range filter
        if (filter.MinBudget.HasValue)
        {
            query = query.Where(p => p.BudgetMax >= filter.MinBudget.Value);
        }
        if (filter.MaxBudget.HasValue)
        {
            query = query.Where(p => p.BudgetMin <= filter.MaxBudget.Value);
        }

        // Sorting
        query = filter.SortBy?.ToLower() switch
        {
            "audience" => filter.SortDesc ? query.OrderByDescending(p => ParseAudienceMin(p.AudienceSize)) : query.OrderBy(p => ParseAudienceMin(p.AudienceSize)),
            "budget" => filter.SortDesc ? query.OrderByDescending(p => p.BudgetMin) : query.OrderBy(p => p.BudgetMin),
            "name" => filter.SortDesc ? query.OrderByDescending(p => p.User!.Name) : query.OrderBy(p => p.User!.Name),
            _ => query.OrderByDescending(p => p.Id) // Default: newest first
        };

        var totalCount = await query.CountAsync();

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new InfluencerCardViewModel
            {
                Id = p.Id,
                UserId = p.UserId,
                Name = p.User!.Name,
                ContentCategory = p.ContentCategory,
                AudienceSize = p.AudienceSize,
                Location = p.Location,
                BudgetRange = p.BudgetRange,
                Bio = p.Bio,
                ProfileImageUrl = null // Placeholder for future avatar support
            })
            .ToListAsync();

        return new PagedResult<InfluencerCardViewModel>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = page,
            PageSize = pageSize
        };
    }

    public async Task<InfluencerDetailsViewModel?> GetProfileAsync(int id)
    {
        var profile = await _context.InfluencerProfiles
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (profile == null || profile.User == null)
        {
            return null;
        }

        return new InfluencerDetailsViewModel
        {
            Id = profile.Id,
            UserId = profile.UserId,
            Name = profile.User.Name,
            Email = profile.User.Email ?? string.Empty,
            ContentCategory = profile.ContentCategory,
            AudienceSize = profile.AudienceSize,
            Location = profile.Location,
            BudgetRange = profile.BudgetRange,
            BudgetMin = profile.BudgetMin,
            BudgetMax = profile.BudgetMax,
            AudienceInfo = profile.AudienceInfo,
            Bio = profile.Bio,
            IsAvailable = profile.IsAvailable,
            CreatedAt = profile.User.LockoutEnd?.DateTime ?? DateTime.MinValue // Placeholder
        };
    }

    public async Task<List<MatchResultViewModel>> GetMatchesForBrandAsync(int brandId, decimal? budget = null, string? location = null, int? minAudience = null)
    {
        var brand = await _context.Brands
            .Include(b => b.Category)
            .FirstOrDefaultAsync(b => b.Id == brandId);

        if (brand == null || brand.Category == null)
        {
            return new List<MatchResultViewModel>();
        }

        // Use brand's collaboration budget if not overridden
        var effectiveBudget = budget ?? brand.CollaborationBudget;

        var influencers = await _context.InfluencerProfiles
            .Include(p => p.User)
            .Where(p => p.IsAvailable && p.User != null)
            .ToListAsync();

        var results = new List<MatchResultViewModel>();

        foreach (var inf in influencers)
        {
            var breakdown = CalculateMatchScore(brand, inf, effectiveBudget, location, minAudience);
            if (breakdown.TotalScore > 0) // Only show matches with some score
            {
                results.Add(new MatchResultViewModel
                {
                    InfluencerId = inf.Id,
                    InfluencerName = inf.User!.Name,
                    ContentCategory = inf.ContentCategory,
                    AudienceSize = inf.AudienceSize,
                    Location = inf.Location,
                    BudgetRange = inf.BudgetRange,
                    Bio = inf.Bio,
                    MatchScore = breakdown.TotalScore,
                    ScoreBreakdown = breakdown
                });
            }
        }

        // Sort by match score descending
        return results.OrderByDescending(r => r.MatchScore).ToList();
    }

    public async Task<List<BrandMatchViewModel>> GetMatchingBrandsForInfluencerAsync(string userId)
    {
        var profile = await _context.InfluencerProfiles
            .FirstOrDefaultAsync(p => p.UserId == userId);

        if (profile == null)
        {
            return new List<BrandMatchViewModel>();
        }

        var brands = await _context.Brands
            .Include(b => b.Category)
            .Include(b => b.Owner)
            .Where(b => b.IsVerified && b.Category != null)
            .ToListAsync();

        var results = new List<BrandMatchViewModel>();

        foreach (var brand in brands)
        {
            if (brand.Category == null) continue;
            var categoryMatch = string.Equals(brand.Category.Name, profile.ContentCategory, StringComparison.OrdinalIgnoreCase);
            if (!categoryMatch) continue; // Only show brands in matching category

            var budgetOverlap = false;
            if (brand.CollaborationBudget.HasValue && profile.BudgetMin.HasValue && profile.BudgetMax.HasValue)
            {
                budgetOverlap = brand.CollaborationBudget >= profile.BudgetMin && brand.CollaborationBudget <= profile.BudgetMax;
            }

            results.Add(new BrandMatchViewModel
            {
                BrandId = brand.Id,
                BrandName = brand.Name,
                Category = brand.Category.Name,
                Description = brand.Description,
                IsVerified = brand.IsVerified,
                CollaborationBudget = brand.CollaborationBudget,
                CategoryMatch = categoryMatch,
                BudgetOverlap = budgetOverlap,
                OwnerName = brand.Owner?.Name ?? "Unknown"
            });
        }

        return results.OrderByDescending(r => r.BudgetOverlap).ThenBy(r => r.BrandName).ToList();
    }

    public async Task<bool> UpdateOwnProfileAsync(string userId, InfluencerProfileEditViewModel model)
    {
        var profile = await _context.InfluencerProfiles
            .FirstOrDefaultAsync(p => p.UserId == userId);

        if (profile == null)
        {
            return false;
        }

        profile.ContentCategory = model.ContentCategory;
        profile.AudienceSize = model.AudienceSize;
        profile.Location = model.Location;
        profile.BudgetRange = model.BudgetRange;
        profile.BudgetMin = model.BudgetMin;
        profile.BudgetMax = model.BudgetMax;
        profile.AudienceInfo = model.AudienceInfo;
        profile.Bio = model.Bio;
        profile.IsAvailable = model.IsAvailable;

        await _context.SaveChangesAsync();
        return true;
    }

    /// <summary>
    /// Calculates the match score between a brand and an influencer.
    /// Returns a MatchScoreBreakdown with individual component scores and total.
    /// </summary>
    private MatchScoreBreakdown CalculateMatchScore(Brand brand, InfluencerProfile influencer, decimal? budget, string? location, int? minAudience)
    {
        var breakdown = new MatchScoreBreakdown();

        // 1. Category Match (40 points) - brand Category name vs influencer ContentCategory
        if (brand.Category != null &&
            string.Equals(brand.Category.Name, influencer.ContentCategory, StringComparison.OrdinalIgnoreCase))
        {
            breakdown.CategoryMatch = CategoryWeight;
        }

        // 2. Budget Fit (30 points) - influencer budget range overlaps brand's budget
        if (budget.HasValue && influencer.BudgetMin.HasValue && influencer.BudgetMax.HasValue)
        {
            if (budget.Value >= influencer.BudgetMin.Value && budget.Value <= influencer.BudgetMax.Value)
            {
                breakdown.BudgetFit = BudgetWeight;
            }
            else
            {
                // Partial score if close (within 20% of range)
                var range = influencer.BudgetMax.Value - influencer.BudgetMin.Value;
                var tolerance = range * 0.2m;
                if (budget.Value >= influencer.BudgetMin.Value - tolerance && budget.Value <= influencer.BudgetMax.Value + tolerance)
                {
                    breakdown.BudgetFit = (int)(BudgetWeight * 0.5); // Half points for near match
                }
            }
        }

        // 3. Audience Size (20 points) - scaled against minimum audience
        var audienceMin = ParseAudienceMin(influencer.AudienceSize);
        if (minAudience.HasValue && minAudience.Value > 0 && audienceMin > 0)
        {
            if (audienceMin >= minAudience.Value)
            {
                breakdown.AudienceSize = AudienceWeight;
            }
            else
            {
                // Proportional score
                breakdown.AudienceSize = (int)(AudienceWeight * ((double)audienceMin / minAudience.Value));
            }
        }
        else if (!minAudience.HasValue)
        {
            // If no minimum specified, give full points for having any audience
            breakdown.AudienceSize = audienceMin > 0 ? AudienceWeight : 0;
        }

        // 4. Location Match (10 points) - exact string match (case-insensitive)
        if (!string.IsNullOrWhiteSpace(location) &&
            !string.IsNullOrWhiteSpace(influencer.Location) &&
            string.Equals(location.Trim(), influencer.Location.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            breakdown.LocationMatch = LocationWeight;
        }

        breakdown.TotalScore = breakdown.CategoryMatch + breakdown.BudgetFit + breakdown.AudienceSize + breakdown.LocationMatch;
        return breakdown;
    }

    /// <summary>
    /// Parses the minimum audience from a string like "50k-100k" or "10k-50k".
    /// Returns the numeric value (e.g., 50000 for "50k").
    /// </summary>
    private int ParseAudienceMin(string audienceSize)
    {
        if (string.IsNullOrWhiteSpace(audienceSize))
            return 0;

        var parts = audienceSize.Split('-', '+');
        var firstPart = parts[0].Trim().ToLower();

        return firstPart switch
        {
            var s when s.EndsWith("k") => (int)(double.Parse(s.TrimEnd('k')) * 1000),
            var s when s.EndsWith("m") => (int)(double.Parse(s.TrimEnd('m')) * 1000000),
            _ => int.TryParse(firstPart, out var val) ? val : 0
        };
    }

    /// <summary>
    /// Parses the maximum audience from a string like "50k-100k".
    /// Returns the numeric value (e.g., 100000 for "100k").
    /// </summary>
    private int ParseAudienceMax(string audienceSize)
    {
        if (string.IsNullOrWhiteSpace(audienceSize))
            return int.MaxValue;

        var parts = audienceSize.Split('-', '+');
        if (parts.Length < 2)
            return ParseAudienceMin(audienceSize);

        var lastPart = parts[1].Trim().ToLower();

        return lastPart switch
        {
            var s when s.EndsWith("k") => (int)(double.Parse(s.TrimEnd('k')) * 1000),
            var s when s.EndsWith("m") => (int)(double.Parse(s.TrimEnd('m')) * 1000000),
            _ => int.TryParse(lastPart, out var val) ? val : int.MaxValue
        };
    }
}
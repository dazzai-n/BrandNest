using System.Collections.Generic;
using System.Threading.Tasks;
using BrandNest.Models;
using BrandNest.ViewModels;

namespace BrandNest.Services;

/// <summary>
/// Contract for influencer discovery and matching operations.
/// </summary>
public interface IInfluencerMatchService
{
    /// <summary>
    /// Search influencers with filters and pagination.
    /// </summary>
    Task<PagedResult<InfluencerCardViewModel>> SearchAsync(InfluencerFilterViewModel filter, int page = 1, int pageSize = 12);

    /// <summary>
    /// Get detailed influencer profile by profile ID.
    /// </summary>
    Task<InfluencerDetailsViewModel?> GetProfileAsync(int id);

    /// <summary>
    /// Get ranked influencer matches for a specific brand.
    /// </summary>
    Task<List<MatchResultViewModel>> GetMatchesForBrandAsync(int brandId, decimal? budget = null, string? location = null, int? minAudience = null);

    /// <summary>
    /// Get brands that match an influencer's category.
    /// </summary>
    Task<List<BrandMatchViewModel>> GetMatchingBrandsForInfluencerAsync(string userId);

    /// <summary>
    /// Update the current influencer's own profile.
    /// </summary>
    Task<bool> UpdateOwnProfileAsync(string userId, InfluencerProfileEditViewModel model);
}
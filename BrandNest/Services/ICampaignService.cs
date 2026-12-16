using BrandNest.ViewModels;

namespace BrandNest.Services;

/// <summary>R4: brand campaigns and promotions.</summary>
public interface ICampaignService
{
    /// <summary>Result of a campaign/promotion action.</summary>
    public class CampaignActionResult
    {
        public bool Ok { get; init; }
        public bool NotFound { get; init; }
        public string? ErrorMessage { get; init; }
        public int? CampaignId { get; init; }
        public int? BrandId { get; init; }

        public static CampaignActionResult Success(int campaignId, int brandId) => new() { Ok = true, CampaignId = campaignId, BrandId = brandId };
        public static CampaignActionResult Fail(string error, int? campaignId = null) => new() { Ok = false, ErrorMessage = error, CampaignId = campaignId };
        /// <summary>Missing or not owned: the controller answers 404 without saying which.</summary>
        public static CampaignActionResult Missing() => new() { Ok = false, NotFound = true };
    }

    /// <summary>Message used whenever a form was loaded before someone else changed the campaign.</summary>
    const string StaleMessage = "This campaign was changed by someone else. Please refresh and try again.";

    // ---- Owner -----------------------------------------------------------------------

    Task<CampaignManageViewModel?> GetManageAsync(string ownerUserId, int brandId);
    Task<CampaignFormViewModel?> GetCreateFormAsync(string ownerUserId, int brandId);
    Task<CampaignFormViewModel?> GetEditFormAsync(string ownerUserId, int campaignId);

    /// <summary>Creates a Draft campaign.</summary>
    Task<CampaignActionResult> CreateAsync(string ownerUserId, CampaignFormViewModel model);

    /// <summary>Edits a Draft or Active campaign (token required).</summary>
    Task<CampaignActionResult> UpdateAsync(string ownerUserId, CampaignFormViewModel model);

    /// <summary>Draft -> Active. The end date must not be in the past.</summary>
    Task<CampaignActionResult> LaunchAsync(string ownerUserId, int campaignId, Guid expectedToken);

    /// <summary>Active -> Completed.</summary>
    Task<CampaignActionResult> CompleteAsync(string ownerUserId, int campaignId, Guid expectedToken);

    /// <summary>Draft or Active -> Cancelled.</summary>
    Task<CampaignActionResult> CancelAsync(string ownerUserId, int campaignId, Guid expectedToken);

    /// <summary>Deletes a Draft campaign and its promotions (campaigns that ran are kept for R8/R10).</summary>
    Task<CampaignActionResult> DeleteAsync(string ownerUserId, int campaignId, Guid expectedToken);

    Task<PromotionFormViewModel?> GetAddPromotionFormAsync(string ownerUserId, int campaignId);
    Task<PromotionFormViewModel?> GetEditPromotionFormAsync(string ownerUserId, int promotionId);
    Task<CampaignActionResult> AddPromotionAsync(string ownerUserId, PromotionFormViewModel model);
    Task<CampaignActionResult> UpdatePromotionAsync(string ownerUserId, PromotionFormViewModel model);
    Task<CampaignActionResult> DeletePromotionAsync(string ownerUserId, int promotionId, Guid expectedToken);

    // ---- Public ---------------------------------------------------------------------

    /// <summary>
    /// A campaign page. Active and Completed campaigns are public; Draft and Cancelled ones only
    /// for the owner (null = 404 for everyone else).
    /// </summary>
    Task<CampaignDetailsViewModel?> GetDetailsAsync(int campaignId, string? userId);

    /// <summary>Active campaigns that have not ended, across brands (members view active campaigns).</summary>
    Task<CampaignBrowseViewModel> BrowseAsync(CampaignBrowseFilterViewModel filter, int pageSize = 12);

    /// <summary>Current and past campaigns for the brand page tab.</summary>
    Task<BrandCampaignsViewModel> GetBrandCampaignsAsync(int brandId);
}

using BrandNest.ViewModels;

namespace BrandNest.Services;

/// <summary>R2: creating brands and managing their customizable identity pages.</summary>
public interface IBrandPageService
{
    /// <summary>Result of a create/update action.</summary>
    public class BrandPageActionResult
    {
        public bool Ok { get; init; }
        public string? ErrorMessage { get; init; }
        public int? BrandId { get; init; }

        public static BrandPageActionResult Success(int brandId) => new() { Ok = true, BrandId = brandId };
        public static BrandPageActionResult Fail(string error) => new() { Ok = false, ErrorMessage = error };
    }

    /// <summary>All categories, sorted by name (for forms and filters).</summary>
    Task<List<CategoryOptionViewModel>> GetCategoriesAsync();

    /// <summary>The brands owned by this user, for the "My Brands" hub.</summary>
    Task<List<MyBrandItemViewModel>> GetMineAsync(string ownerUserId);

    /// <summary>Create a brand (unverified) with an empty identity page. Brand names are unique (case-insensitive).</summary>
    Task<BrandPageActionResult> CreateBrandAsync(string ownerUserId, BrandCreateViewModel model);

    /// <summary>Edit form data, or null when the brand does not exist or is not owned by the user.</summary>
    Task<BrandPageEditViewModel?> GetForEditAsync(string ownerUserId, int brandId);

    /// <summary>Validate and save brand basics, page fields and uploaded images (owner only).</summary>
    Task<BrandPageActionResult> UpdateAsync(string ownerUserId, BrandPageEditViewModel model);

    /// <summary>The public brand mini-site, or null when the brand does not exist. userId may be null for guests.</summary>
    Task<BrandPageViewModel?> GetPublicPageAsync(int brandId, string? userId);

    /// <summary>Create an empty page for every brand that has none (idempotent; used by the seeder).</summary>
    Task<int> BackfillPagesAsync();
}

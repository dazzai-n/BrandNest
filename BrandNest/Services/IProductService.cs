using BrandNest.ViewModels;

namespace BrandNest.Services;

/// <summary>R3: brand products and collections (owner management + public catalogue).</summary>
public interface IProductService
{
    /// <summary>Result of a product/collection action. BrandId is returned so the controller can redirect.</summary>
    public class ProductActionResult
    {
        public bool Ok { get; init; }
        public bool NotFound { get; init; }
        public string? ErrorMessage { get; init; }
        public int? Id { get; init; }
        public int? BrandId { get; init; }

        public static ProductActionResult Success(int id, int brandId) => new() { Ok = true, Id = id, BrandId = brandId };
        public static ProductActionResult Fail(string error) => new() { Ok = false, ErrorMessage = error };
        /// <summary>Not found or not owned by the user: the controller returns 404 without revealing which.</summary>
        public static ProductActionResult Missing() => new() { Ok = false, NotFound = true };
    }

    // ---- Owner ----------------------------------------------------------------

    /// <summary>Management page for one brand, or null when the brand is missing / not owned.</summary>
    Task<ProductManageViewModel?> GetManageAsync(string ownerUserId, int brandId);

    /// <summary>Empty create form for a brand, or null when missing / not owned.</summary>
    Task<ProductFormViewModel?> GetCreateFormAsync(string ownerUserId, int brandId);

    /// <summary>Edit form for a product, or null when missing / not owned.</summary>
    Task<ProductFormViewModel?> GetEditFormAsync(string ownerUserId, int productId);

    /// <summary>Collections of an owned brand (to refill the form dropdown after a validation error).</summary>
    Task<List<CollectionOptionViewModel>> GetCollectionOptionsAsync(int brandId);

    Task<ProductActionResult> CreateProductAsync(string ownerUserId, ProductFormViewModel model);
    Task<ProductActionResult> UpdateProductAsync(string ownerUserId, ProductFormViewModel model);
    Task<ProductActionResult> DeleteProductAsync(string ownerUserId, int productId);

    Task<CollectionFormViewModel?> GetCollectionFormAsync(string ownerUserId, int collectionId);
    Task<ProductActionResult> CreateCollectionAsync(string ownerUserId, CollectionFormViewModel model);
    Task<ProductActionResult> UpdateCollectionAsync(string ownerUserId, CollectionFormViewModel model);
    /// <summary>Deletes the collection; its products stay and become "Other products".</summary>
    Task<ProductActionResult> DeleteCollectionAsync(string ownerUserId, int collectionId);

    // ---- Public ---------------------------------------------------------------

    /// <summary>Products grouped by collection, plus the collection list, for the brand page tabs.</summary>
    Task<BrandCatalogViewModel> GetBrandCatalogAsync(int brandId);

    /// <summary>A single product page, or null when missing. userId may be null for guests.</summary>
    Task<ProductDetailsViewModel?> GetDetailsAsync(int productId, string? userId);

    /// <summary>Explore products across brands by brand category, keyword and price.</summary>
    Task<ProductBrowseViewModel> BrowseAsync(ProductBrowseFilterViewModel filter, int pageSize = 12);
}

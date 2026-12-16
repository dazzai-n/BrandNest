using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace BrandNest.ViewModels;

/// <summary>R3: a collection option for the product form dropdown.</summary>
public class CollectionOptionViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

/// <summary>R3: create/edit form for a product (owner only).</summary>
public class ProductFormViewModel
{
    /// <summary>0 when creating.</summary>
    public int Id { get; set; }
    public int BrandId { get; set; }
    public string BrandName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Product name is required.")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "Product name must be 2-150 characters.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Price is required.")]
    [Range(typeof(decimal), "0", "1000000", ErrorMessage = "Price must be between 0 and 1,000,000.")]
    public decimal Price { get; set; }

    [Display(Name = "Collection")]
    public int? CollectionId { get; set; }

    [Display(Name = "Currently available")]
    public bool IsAvailable { get; set; } = true;

    public IFormFile? Image { get; set; }
    public bool RemoveImage { get; set; }
    public string? CurrentImagePath { get; set; }

    public List<CollectionOptionViewModel> Collections { get; set; } = new();
}

/// <summary>R3: create/edit form for a collection (owner only).</summary>
public class CollectionFormViewModel
{
    public int Id { get; set; }
    public int BrandId { get; set; }
    public string BrandName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Collection name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Collection name must be 2-100 characters.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }
}

/// <summary>R3: one row of the owner's product table.</summary>
public class ProductRowViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string? CollectionName { get; set; }
    public string? ImagePath { get; set; }
    public bool IsAvailable { get; set; }
}

/// <summary>R3: one row of the owner's collection list.</summary>
public class CollectionRowViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int ProductCount { get; set; }
}

/// <summary>R3: the owner's product and collection management page for one brand.</summary>
public class ProductManageViewModel
{
    public int BrandId { get; set; }
    public string BrandName { get; set; } = string.Empty;
    public List<ProductRowViewModel> Products { get; set; } = new();
    public List<CollectionRowViewModel> Collections { get; set; } = new();
    public CollectionFormViewModel NewCollection { get; set; } = new();
}

/// <summary>R3: a product card (brand page tab and product browse page).</summary>
public class ProductCardViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public string? ImagePath { get; set; }
    public bool IsAvailable { get; set; }
    public int BrandId { get; set; }
    public string BrandName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string? CollectionName { get; set; }
}

/// <summary>R3: products of one collection (or "Other products" when CollectionId is null) on the brand page.</summary>
public class CollectionGroupViewModel
{
    public int? CollectionId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public List<ProductCardViewModel> Products { get; set; } = new();
}

/// <summary>R3: the brand page's Products and Collections tabs.</summary>
public class BrandCatalogViewModel
{
    public List<CollectionGroupViewModel> Groups { get; set; } = new();
    public List<CollectionRowViewModel> Collections { get; set; } = new();
    public int TotalProducts { get; set; }
}

/// <summary>R3: a single product page.</summary>
public class ProductDetailsViewModel
{
    public ProductCardViewModel Product { get; set; } = new();
    public bool BrandIsVerified { get; set; }
    public bool IsOwner { get; set; }
    public int? CollectionId { get; set; }
    public List<ProductCardViewModel> MoreFromCollection { get; set; } = new();
}

/// <summary>R3: filters for exploring products across brands by category (GET form).</summary>
public class ProductBrowseFilterViewModel
{
    [StringLength(100)]
    public string? Keyword { get; set; }

    /// <summary>Brand category.</summary>
    public int? CategoryId { get; set; }

    [Range(typeof(decimal), "0", "1000000")]
    public decimal? MinPrice { get; set; }

    [Range(typeof(decimal), "0", "1000000")]
    public decimal? MaxPrice { get; set; }

    /// <summary>"newest" (default), "price_asc", "price_desc" or "name".</summary>
    public string? SortBy { get; set; }

    public int Page { get; set; } = 1;
}

/// <summary>R3: the product browse page.</summary>
public class ProductBrowseViewModel
{
    public ProductBrowseFilterViewModel Filter { get; set; } = new();
    public List<CategoryOptionViewModel> Categories { get; set; } = new();
    public PagedResult<ProductCardViewModel> Results { get; set; } = new();
}

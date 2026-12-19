using System.ComponentModel.DataAnnotations;

namespace BrandNest.ViewModels;

/// <summary>R1: directory filters, bound from the query string (GET form) so results can be bookmarked.</summary>
public class BrandDirectoryFilterViewModel
{
    [StringLength(100)]
    public string? Keyword { get; set; }

    public int? CategoryId { get; set; }

    /// <summary>Only show brands verified through R19.</summary>
    public bool VerifiedOnly { get; set; }

    /// <summary>"name" (default), "newest" or "verified".</summary>
    public string? SortBy { get; set; }

    public int Page { get; set; } = 1;
}

/// <summary>R1: one brand card in the directory.</summary>
public class BrandCardViewModel
{
    public int BrandId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public bool IsVerified { get; set; }
    public string? Description { get; set; }
    public string? Tagline { get; set; }
    public string? LogoPath { get; set; }
    public string PrimaryColor { get; set; } = BrandColors.DefaultPrimary;
}

/// <summary>R1: a category chip with the number of brands in it.</summary>
public class CategoryCountViewModel
{
    public int CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int BrandCount { get; set; }
}

/// <summary>R1: the whole directory page (filters, category chips and one page of results).</summary>
public class BrandDirectoryViewModel
{
    public BrandDirectoryFilterViewModel Filter { get; set; } = new();
    public List<CategoryCountViewModel> Categories { get; set; } = new();
    public int TotalBrands { get; set; }
    public PagedResult<BrandCardViewModel> Results { get; set; } = new();
}

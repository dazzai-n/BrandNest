using System.ComponentModel.DataAnnotations;
using BrandNest.Models;

namespace BrandNest.ViewModels;

/// <summary>R4: create/edit form for a campaign (owner only).</summary>
public class CampaignFormViewModel
{
    /// <summary>0 when creating.</summary>
    public int Id { get; set; }
    public int BrandId { get; set; }
    public string BrandName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Title is required.")]
    [StringLength(150, MinimumLength = 3, ErrorMessage = "Title must be 3-150 characters.")]
    public string Title { get; set; } = string.Empty;

    [Required]
    public CampaignType Type { get; set; } = CampaignType.Launch;

    [Required(ErrorMessage = "Goal is required.")]
    [StringLength(500, MinimumLength = 5, ErrorMessage = "Goal must be 5-500 characters.")]
    public string Goal { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Start date is required.")]
    [DataType(DataType.Date)]
    [Display(Name = "Start date")]
    public DateTime StartDate { get; set; } = DateTime.UtcNow.Date;

    [Required(ErrorMessage = "End date is required.")]
    [DataType(DataType.Date)]
    [Display(Name = "End date")]
    public DateTime EndDate { get; set; } = DateTime.UtcNow.Date.AddDays(30);

    /// <summary>Token the form was loaded with (edit only).</summary>
    public Guid ConcurrencyToken { get; set; }
}

/// <summary>R4: one row of the owner's campaign list.</summary>
public class CampaignRowViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public CampaignType Type { get; set; }
    public CampaignStatus Status { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int PromotionCount { get; set; }
}

/// <summary>R4: the owner's campaign management page for one brand.</summary>
public class CampaignManageViewModel
{
    public int BrandId { get; set; }
    public string BrandName { get; set; } = string.Empty;
    public List<CampaignRowViewModel> Campaigns { get; set; } = new();
}

/// <summary>R4: a promotion as shown to members and owners.</summary>
public class PromotionViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Code { get; set; }
    public int? DiscountPercent { get; set; }
    public string? Description { get; set; }
    public DateTime ValidFrom { get; set; }
    public DateTime ValidTo { get; set; }

    /// <summary>True when today is within ValidFrom..ValidTo.</summary>
    public bool IsCurrent { get; set; }
}

/// <summary>R4: a campaign card (public list and brand page tab).</summary>
public class CampaignCardViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public CampaignType Type { get; set; }
    public CampaignStatus Status { get; set; }
    public string Goal { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int BrandId { get; set; }
    public string BrandName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public bool BrandIsVerified { get; set; }
    public int PromotionCount { get; set; }
    public int? BestDiscountPercent { get; set; }

    /// <summary>Active and the start date is still in the future.</summary>
    public bool IsUpcoming { get; set; }
}

/// <summary>R4: one campaign with its promotions and the actions available to the current user.</summary>
public class CampaignDetailsViewModel
{
    public CampaignCardViewModel Campaign { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public List<PromotionViewModel> Promotions { get; set; } = new();
    public Guid ConcurrencyToken { get; set; }

    public bool IsOwner { get; set; }
    public bool CanEdit { get; set; }
    public bool CanLaunch { get; set; }
    public bool CanComplete { get; set; }
    public bool CanCancel { get; set; }
    public bool CanDelete { get; set; }
    public bool CanManagePromotions { get; set; }
}

/// <summary>R4: create/edit form for a promotion (owner only).</summary>
public class PromotionFormViewModel
{
    public int Id { get; set; }
    public int CampaignId { get; set; }
    public string CampaignTitle { get; set; } = string.Empty;
    public DateTime CampaignStart { get; set; }
    public DateTime CampaignEnd { get; set; }

    [Required(ErrorMessage = "Title is required.")]
    [StringLength(150, MinimumLength = 3, ErrorMessage = "Title must be 3-150 characters.")]
    public string Title { get; set; } = string.Empty;

    [StringLength(30)]
    [RegularExpression("^[A-Za-z0-9-]{3,30}$", ErrorMessage = "Code must be 3-30 letters, digits or dashes.")]
    [Display(Name = "Promo code")]
    public string? Code { get; set; }

    [Range(1, 90, ErrorMessage = "Discount must be between 1 and 90 percent.")]
    [Display(Name = "Discount (%)")]
    public int? DiscountPercent { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Valid from")]
    public DateTime ValidFrom { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Valid to")]
    public DateTime ValidTo { get; set; }

    /// <summary>The campaign's token when the form was loaded.</summary>
    public Guid ConcurrencyToken { get; set; }
}

/// <summary>R4: filters for the public "Active campaigns" page.</summary>
public class CampaignBrowseFilterViewModel
{
    [StringLength(100)]
    public string? Keyword { get; set; }
    public CampaignType? Type { get; set; }
    public int? CategoryId { get; set; }
    public int Page { get; set; } = 1;
}

/// <summary>R4: the public "Active campaigns" page.</summary>
public class CampaignBrowseViewModel
{
    public CampaignBrowseFilterViewModel Filter { get; set; } = new();
    public List<CategoryOptionViewModel> Categories { get; set; } = new();
    public PagedResult<CampaignCardViewModel> Results { get; set; } = new();
}

/// <summary>R4: the brand page Campaigns tab.</summary>
public class BrandCampaignsViewModel
{
    /// <summary>Active campaigns that have not ended yet (running or upcoming).</summary>
    public List<CampaignCardViewModel> Current { get; set; } = new();

    /// <summary>Completed campaigns, most recent first (max 6).</summary>
    public List<CampaignCardViewModel> Past { get; set; } = new();
}

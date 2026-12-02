namespace BrandNest.ViewModels;

/// <summary>
/// View model for a brand that matches an influencer's category.
/// </summary>
public class BrandMatchViewModel
{
    public int BrandId { get; set; }
    public string BrandName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsVerified { get; set; }
    public decimal? CollaborationBudget { get; set; }
    public bool CategoryMatch { get; set; }
    public bool BudgetOverlap { get; set; }
    public string OwnerName { get; set; } = string.Empty;
}
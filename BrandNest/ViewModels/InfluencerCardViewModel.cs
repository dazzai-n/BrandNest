namespace BrandNest.ViewModels;

/// <summary>
/// View model for influencer card in directory listing.
/// </summary>
public class InfluencerCardViewModel
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string ContentCategory { get; set; } = string.Empty;
    public string AudienceSize { get; set; } = string.Empty;
    public string? Location { get; set; }
    public string? BudgetRange { get; set; }
    public string? Bio { get; set; }
    public string? ProfileImageUrl { get; set; }
}
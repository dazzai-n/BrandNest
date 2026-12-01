using System.ComponentModel.DataAnnotations;

namespace BrandNest.ViewModels;

/// <summary>
/// View model for detailed influencer profile view.
/// </summary>
public class InfluencerDetailsViewModel
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;

    [Display(Name = "Name")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Content Category")]
    public string ContentCategory { get; set; } = string.Empty;

    [Display(Name = "Audience Size")]
    public string AudienceSize { get; set; } = string.Empty;

    [Display(Name = "Location")]
    public string? Location { get; set; }

    [Display(Name = "Budget Range")]
    public string? BudgetRange { get; set; }

    [Display(Name = "Min Budget")]
    public decimal? BudgetMin { get; set; }

    [Display(Name = "Max Budget")]
    public decimal? BudgetMax { get; set; }

    [Display(Name = "Audience Info")]
    public string? AudienceInfo { get; set; }

    [Display(Name = "Bio")]
    public string? Bio { get; set; }

    [Display(Name = "Available for Collaborations")]
    public bool IsAvailable { get; set; }

    public DateTime CreatedAt { get; set; }
}
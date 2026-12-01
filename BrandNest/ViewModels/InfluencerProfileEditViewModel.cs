using System.ComponentModel.DataAnnotations;

namespace BrandNest.ViewModels;

/// <summary>
/// View model for editing an influencer's own profile.
/// </summary>
public class InfluencerProfileEditViewModel
{
    [Required]
    [Display(Name = "Content Category")]
    public string ContentCategory { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Audience Size")]
    public string AudienceSize { get; set; } = string.Empty;

    [Display(Name = "Location")]
    [StringLength(200)]
    public string? Location { get; set; }

    [Display(Name = "Budget Range (display)")]
    [StringLength(100)]
    public string? BudgetRange { get; set; }

    [Display(Name = "Minimum Budget")]
    [DataType(DataType.Currency)]
    public decimal? BudgetMin { get; set; }

    [Display(Name = "Maximum Budget")]
    [DataType(DataType.Currency)]
    public decimal? BudgetMax { get; set; }

    [Display(Name = "Audience Info")]
    [StringLength(1000)]
    public string? AudienceInfo { get; set; }

    [Display(Name = "Bio")]
    [StringLength(2000)]
    public string? Bio { get; set; }

    [Display(Name = "Available for Collaborations")]
    public bool IsAvailable { get; set; } = true;

    // For dropdown options
    public List<string> AvailableCategories { get; set; } = new();
}
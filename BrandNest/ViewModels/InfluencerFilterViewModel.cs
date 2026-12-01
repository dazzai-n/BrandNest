using System.ComponentModel.DataAnnotations;

namespace BrandNest.ViewModels;

/// <summary>
/// View model for filtering influencers in the directory.
/// </summary>
public class InfluencerFilterViewModel
{
    [Display(Name = "Keyword")]
    public string? Keyword { get; set; }

    [Display(Name = "Content Category")]
    public string? ContentCategory { get; set; }

    [Display(Name = "Location")]
    public string? Location { get; set; }

    [Display(Name = "Min Audience Size")]
    public int? MinAudienceSize { get; set; }

    [Display(Name = "Max Audience Size")]
    public int? MaxAudienceSize { get; set; }

    [Display(Name = "Min Budget")]
    public decimal? MinBudget { get; set; }

    [Display(Name = "Max Budget")]
    public decimal? MaxBudget { get; set; }

    [Display(Name = "Sort By")]
    public string? SortBy { get; set; }

    [Display(Name = "Sort Descending")]
    public bool SortDesc { get; set; } = false;

    // For dropdown options
    public List<string> AvailableCategories { get; set; } = new();
    public List<string> AvailableLocations { get; set; } = new();
}
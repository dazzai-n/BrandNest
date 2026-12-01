namespace BrandNest.ViewModels;

/// <summary>
/// View model for a match result showing an influencer with their match score.
/// </summary>
public class MatchResultViewModel
{
    public int InfluencerId { get; set; }
    public string InfluencerName { get; set; } = string.Empty;
    public string ContentCategory { get; set; } = string.Empty;
    public string AudienceSize { get; set; } = string.Empty;
    public string? Location { get; set; }
    public string? BudgetRange { get; set; }
    public string? Bio { get; set; }

    /// <summary>
    /// Overall match score (0-100).
    /// </summary>
    public int MatchScore { get; set; }

    /// <summary>
    /// Detailed breakdown of how the score was calculated.
    /// </summary>
    public MatchScoreBreakdown ScoreBreakdown { get; set; } = new();
}
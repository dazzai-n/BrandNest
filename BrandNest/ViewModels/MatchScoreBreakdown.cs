namespace BrandNest.ViewModels;

/// <summary>
/// Breakdown of match score components for transparency.
/// </summary>
public class MatchScoreBreakdown
{
    /// <summary>
    /// Category match score (max 40 points).
    /// </summary>
    public int CategoryMatch { get; set; }

    /// <summary>
    /// Budget fit score (max 30 points).
    /// </summary>
    public int BudgetFit { get; set; }

    /// <summary>
    /// Audience size score (max 20 points).
    /// </summary>
    public int AudienceSize { get; set; }

    /// <summary>
    /// Location match score (max 10 points).
    /// </summary>
    public int LocationMatch { get; set; }

    /// <summary>
    /// Total match score (max 100 points).
    /// </summary>
    public int TotalScore { get; set; }
}
namespace BrandNest.Models;

/// <summary>
/// Stages of a collaboration (R14). A collaboration is created when a proposal
/// is Accepted and moves forward only: Accepted -> ContentSubmitted -> UnderReview -> Completed.
/// </summary>
public enum CollaborationStage
{
    Accepted = 0,
    ContentSubmitted = 1,
    UnderReview = 2,
    Completed = 3
}
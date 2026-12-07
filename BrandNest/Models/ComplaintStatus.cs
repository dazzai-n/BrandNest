namespace BrandNest.Models;

/// <summary>
/// R20 lifecycle status of a single <see cref="Complaint"/>.
/// </summary>
public enum ComplaintStatus
{
    Open = 0,
    UnderInvestigation = 1,
    Resolved = 2,
    Dismissed = 3
}
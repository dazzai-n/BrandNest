namespace BrandNest.Models;

/// <summary>
/// R20 append-only history entry type for a <see cref="Complaint"/>.
/// </summary>
public enum ComplaintEventType
{
    Submitted = 0,
    InvestigationStarted = 1,
    Resolved = 2,
    Dismissed = 3
}
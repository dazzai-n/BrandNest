namespace BrandNest.Models;

/// <summary>
/// Status of a single deliverable within a collaboration.
/// </summary>
public enum DeliverableStatus
{
    Pending = 0,
    Submitted = 1,
    Approved = 2,
    RevisionRequested = 3
}
namespace BrandNest.Models;

/// <summary>
/// R19 append-only history entry type for a <see cref="VerificationRequest"/>.
/// </summary>
public enum VerificationEventType
{
    Submitted = 0,
    Resubmitted = 1,
    MoreInfoRequested = 2,
    Approved = 3,
    Rejected = 4
}
namespace BrandNest.Models;

/// <summary>
/// R19 verification lifecycle status of a single <see cref="VerificationRequest"/>.
/// </summary>
public enum VerificationStatus
{
    Pending = 0,
    NeedsMoreInfo = 1,
    Approved = 2,
    Rejected = 3
}
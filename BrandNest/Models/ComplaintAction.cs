namespace BrandNest.Models;

/// <summary>
/// R20 action taken when a complaint is resolved.
/// </summary>
public enum ComplaintAction
{
    None = 0,
    BrandOwnerWarned = 1,
    BrandVerificationRevoked = 2
}
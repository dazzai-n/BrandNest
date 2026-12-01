namespace BrandNest.Models;

/// <summary>
/// User roles used by ASP.NET Core Identity for role-based authorization.
/// Guest is not a role; it means an unauthenticated visitor.
/// </summary>
public enum UserRole
{
    Admin,
    BrandOwner,
    Member,
    Influencer
}

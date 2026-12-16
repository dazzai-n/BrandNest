using BrandNest.Data;
using Microsoft.EntityFrameworkCore;

namespace BrandNest.Services;

/// <summary>
/// Shared ownership checks for the brand management features (R2-R5).
/// Every owner-only action calls this before reading or changing brand data.
/// </summary>
public static class BrandAccess
{
    /// <summary>True when the brand exists and is owned by the given user.</summary>
    public static Task<bool> IsOwnerAsync(AppDbContext context, int brandId, string userId)
        => context.Brands.AnyAsync(b => b.Id == brandId && b.OwnerId == userId);

    /// <summary>True for an absolute http/https URL (same rule as R19 document links).</summary>
    public static bool IsHttpUrl(string? url)
        => Uri.TryCreate(url, UriKind.Absolute, out var uri)
           && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}

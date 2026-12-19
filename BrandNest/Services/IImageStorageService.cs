using Microsoft.AspNetCore.Http;

namespace BrandNest.Services;

/// <summary>
/// Stores brand images (logos, banners, product photos) under wwwroot/uploads/brands/{brandId}/.
/// Shared by R2 (brand pages) and R3 (products).
/// </summary>
public interface IImageStorageService
{
    /// <summary>Maximum accepted file size in bytes (2 MB).</summary>
    const long MaxBytes = 2 * 1024 * 1024;

    /// <summary>
    /// Checks extension (.jpg/.jpeg/.png/.webp), content type, size and the file's first bytes.
    /// Returns null when valid, otherwise a user-facing error message.
    /// </summary>
    Task<string?> ValidateAsync(IFormFile file);

    /// <summary>Saves a validated image and returns its web path (e.g. /uploads/brands/3/abc.png).</summary>
    Task<string> SaveAsync(IFormFile file, int brandId);

    /// <summary>Deletes a previously saved image. Ignores null, missing files and paths outside the uploads folder.</summary>
    void Delete(string? webPath);
}

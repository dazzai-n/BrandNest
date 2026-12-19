using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace BrandNest.Services;

/// <summary>
/// Saves uploaded images to wwwroot/uploads/brands/{brandId}/ with a random (GUID) file name,
/// so the user's original file name is never used on disk. The uploads folder is git-ignored.
/// </summary>
public class ImageStorageService : IImageStorageService
{
    private static readonly Dictionary<string, string[]> AllowedTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = new[] { "image/jpeg" },
        [".jpeg"] = new[] { "image/jpeg" },
        [".png"] = new[] { "image/png" },
        [".webp"] = new[] { "image/webp" },
    };

    private const string UploadsRoot = "/uploads/brands/";

    private readonly IWebHostEnvironment _env;

    public ImageStorageService(IWebHostEnvironment env)
    {
        _env = env;
    }

    public async Task<string?> ValidateAsync(IFormFile file)
    {
        if (file.Length == 0) return "The selected file is empty.";
        if (file.Length > IImageStorageService.MaxBytes) return "Images must be 2 MB or smaller.";

        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrEmpty(ext) || !AllowedTypes.TryGetValue(ext, out var contentTypes))
            return "Only .jpg, .jpeg, .png and .webp images are allowed.";

        if (!contentTypes.Contains(file.ContentType, StringComparer.OrdinalIgnoreCase))
            return "The file type does not match its extension.";

        // Check the "magic bytes" so a renamed non-image file is rejected.
        var header = new byte[12];
        await using (var stream = file.OpenReadStream())
        {
            var read = await stream.ReadAsync(header.AsMemory(0, header.Length));
            if (read < header.Length) return "The file is not a valid image.";
        }

        if (!HasImageSignature(ext, header)) return "The file is not a valid image.";
        return null;
    }

    public async Task<string> SaveAsync(IFormFile file, int brandId)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext == ".jpeg") ext = ".jpg";

        var folder = Path.Combine(_env.WebRootPath, "uploads", "brands", brandId.ToString());
        Directory.CreateDirectory(folder);

        var fileName = $"{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(folder, fileName);
        await using (var output = new FileStream(fullPath, FileMode.CreateNew))
        {
            await file.CopyToAsync(output);
        }

        return $"{UploadsRoot}{brandId}/{fileName}";
    }

    public void Delete(string? webPath)
    {
        // Only delete files we created ourselves (inside /uploads/brands/), never arbitrary paths.
        if (string.IsNullOrWhiteSpace(webPath) || !webPath.StartsWith(UploadsRoot, StringComparison.Ordinal)) return;
        if (webPath.Contains("..")) return;

        var relative = webPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.GetFullPath(Path.Combine(_env.WebRootPath, relative));
        var root = Path.GetFullPath(Path.Combine(_env.WebRootPath, "uploads", "brands"));
        if (!fullPath.StartsWith(root, StringComparison.OrdinalIgnoreCase)) return;

        if (File.Exists(fullPath)) File.Delete(fullPath);
    }

    /// <summary>JPEG starts FF D8 FF; PNG starts 89 50 4E 47; WEBP is "RIFF....WEBP".</summary>
    private static bool HasImageSignature(string ext, byte[] h)
    {
        switch (ext.ToLowerInvariant())
        {
            case ".jpg":
            case ".jpeg":
                return h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF;
            case ".png":
                return h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47;
            case ".webp":
                return h[0] == 'R' && h[1] == 'I' && h[2] == 'F' && h[3] == 'F'
                    && h[8] == 'W' && h[9] == 'E' && h[10] == 'B' && h[11] == 'P';
            default:
                return false;
        }
    }
}

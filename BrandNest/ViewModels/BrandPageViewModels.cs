using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;

namespace BrandNest.ViewModels;

/// <summary>R2: a category option for brand forms and directory filters.</summary>
public class CategoryOptionViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

/// <summary>R2: form for creating a new brand (owner only). A blank identity page is created with it.</summary>
public class BrandCreateViewModel
{
    [Required(ErrorMessage = "Brand name is required.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "Brand name must be 2-200 characters.")]
    [Display(Name = "Brand name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    [Display(Name = "Short description")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Please choose a category.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please choose a category.")]
    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    public List<CategoryOptionViewModel> Categories { get; set; } = new();
}

/// <summary>R2: the owner's "My Brands" hub row.</summary>
public class MyBrandItemViewModel
{
    public int BrandId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public bool IsVerified { get; set; }
    public string? LogoPath { get; set; }
    public string? Tagline { get; set; }
}

/// <summary>
/// R2: edit form for a brand's basics and its identity page (logo, banner, colours, contact, social links).
/// URLs are checked in the service (absolute http/https only).
/// </summary>
public class BrandPageEditViewModel
{
    public int BrandId { get; set; }

    [Required(ErrorMessage = "Brand name is required.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "Brand name must be 2-200 characters.")]
    [Display(Name = "Brand name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    [Display(Name = "Short description")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Please choose a category.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please choose a category.")]
    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    public List<CategoryOptionViewModel> Categories { get; set; } = new();

    [StringLength(200)]
    public string? Tagline { get; set; }

    [StringLength(4000)]
    [Display(Name = "About the brand")]
    public string? About { get; set; }

    [RegularExpression(BrandColors.HexPattern, ErrorMessage = "Colour must be a hex value like #1A2B3C.")]
    [Display(Name = "Primary colour")]
    public string? PrimaryColor { get; set; } = BrandColors.DefaultPrimary;

    [RegularExpression(BrandColors.HexPattern, ErrorMessage = "Colour must be a hex value like #1A2B3C.")]
    [Display(Name = "Secondary colour")]
    public string? SecondaryColor { get; set; } = BrandColors.DefaultSecondary;

    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [StringLength(200)]
    [Display(Name = "Contact email")]
    public string? ContactEmail { get; set; }

    [Phone(ErrorMessage = "Enter a valid phone number.")]
    [StringLength(50)]
    [Display(Name = "Contact phone")]
    public string? ContactPhone { get; set; }

    [StringLength(300)] [Display(Name = "Website")] public string? WebsiteUrl { get; set; }
    [StringLength(300)] [Display(Name = "Facebook")] public string? FacebookUrl { get; set; }
    [StringLength(300)] [Display(Name = "Instagram")] public string? InstagramUrl { get; set; }
    [StringLength(300)] [Display(Name = "X (Twitter)")] public string? XUrl { get; set; }
    [StringLength(300)] [Display(Name = "YouTube")] public string? YouTubeUrl { get; set; }
    [StringLength(300)] [Display(Name = "TikTok")] public string? TikTokUrl { get; set; }

    // Image uploads (optional). Current paths are shown as previews.
    public IFormFile? Logo { get; set; }
    public IFormFile? Banner { get; set; }
    public bool RemoveLogo { get; set; }
    public bool RemoveBanner { get; set; }
    public string? CurrentLogoPath { get; set; }
    public string? CurrentBannerPath { get; set; }
}

/// <summary>One social/contact link shown on the public brand page.</summary>
public class BrandLinkViewModel
{
    public string Label { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
}

/// <summary>
/// R2: the public, tabbed brand mini-site. Later features (R3 products, R4 campaigns, R5 events)
/// add their own tab data to this view model.
/// </summary>
public class BrandPageViewModel
{
    public int BrandId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public bool IsVerified { get; set; }
    public bool IsOwner { get; set; }
    public bool IsAuthenticated { get; set; }

    public string? LogoPath { get; set; }
    public string? BannerPath { get; set; }
    public string? Tagline { get; set; }
    public string? About { get; set; }
    public string PrimaryColor { get; set; } = BrandColors.DefaultPrimary;
    public string SecondaryColor { get; set; } = BrandColors.DefaultSecondary;
    public string? ContactEmail { get; set; }
    public string? ContactPhone { get; set; }
    public string? WebsiteUrl { get; set; }
    public List<BrandLinkViewModel> SocialLinks { get; set; } = new();
    public DateTime UpdatedAt { get; set; }

    /// <summary>R3: Products and Collections tabs.</summary>
    public BrandCatalogViewModel Catalog { get; set; } = new();

    /// <summary>R4: Campaigns tab.</summary>
    public BrandCampaignsViewModel Campaigns { get; set; } = new();

    /// <summary>R5: Events tab (timeline).</summary>
    public BrandEventsViewModel Events { get; set; } = new();

    /// <summary>Readable text colour (white or near-black) on top of the primary colour.</summary>
    public string HeaderTextColor => BrandColors.ContrastText(PrimaryColor);

    /// <summary>Up to two initials shown when there is no logo.</summary>
    public string Initials => BrandColors.Initials(Name);
}

/// <summary>Helpers for the validated brand colours used in style attributes.</summary>
public static class BrandColors
{
    public const string HexPattern = "^#[0-9A-Fa-f]{6}$";
    public const string DefaultPrimary = "#212529";
    public const string DefaultSecondary = "#0D6EFD";

    /// <summary>Returns the colour if it is a valid #RRGGBB value, otherwise the fallback (defence in depth for style attributes).</summary>
    public static string SafeOrDefault(string? hex, string fallback)
        => !string.IsNullOrEmpty(hex) && Regex.IsMatch(hex, HexPattern) ? hex : fallback;

    /// <summary>Simple luminance rule: light backgrounds get dark text, dark backgrounds get white text.</summary>
    public static string ContrastText(string hex)
    {
        if (!Regex.IsMatch(hex, HexPattern)) return "#FFFFFF";
        var r = Convert.ToInt32(hex.Substring(1, 2), 16);
        var g = Convert.ToInt32(hex.Substring(3, 2), 16);
        var b = Convert.ToInt32(hex.Substring(5, 2), 16);
        var luminance = (0.299 * r + 0.587 * g + 0.114 * b) / 255;
        return luminance > 0.6 ? "#212529" : "#FFFFFF";
    }

    public static string Initials(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return "?";
        var initials = parts.Length == 1 ? parts[0][..1] : $"{parts[0][0]}{parts[1][0]}";
        return initials.ToUpperInvariant();
    }
}

/// <summary>Input for the shared _BrandLogo partial: logo image, or initials in a circle when there is none.</summary>
public class BrandLogoViewModel
{
    public string Name { get; set; } = string.Empty;
    public string? LogoPath { get; set; }
    public int Size { get; set; } = 48;
    public string Color { get; set; } = BrandColors.DefaultPrimary;
}

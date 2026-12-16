using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BrandNest.Models;

/// <summary>
/// R2: the customizable identity page (mini-site) of a brand. One page per brand.
/// Image paths are relative web paths under /uploads/brands/{brandId}/.
/// Colours are validated hex strings (#RRGGBB) so they are safe to put in a style attribute.
/// </summary>
public class BrandPage
{
    public int Id { get; set; }

    [Required]
    public int BrandId { get; set; }

    [ForeignKey(nameof(BrandId))]
    public Brand? Brand { get; set; }

    [StringLength(300)]
    public string? LogoPath { get; set; }

    [StringLength(300)]
    public string? BannerPath { get; set; }

    [StringLength(200)]
    public string? Tagline { get; set; }

    [StringLength(4000)]
    public string? About { get; set; }

    [StringLength(7)]
    public string? PrimaryColor { get; set; }

    [StringLength(7)]
    public string? SecondaryColor { get; set; }

    [StringLength(200)]
    public string? ContactEmail { get; set; }

    [StringLength(50)]
    public string? ContactPhone { get; set; }

    [StringLength(300)]
    public string? WebsiteUrl { get; set; }

    [StringLength(300)]
    public string? FacebookUrl { get; set; }

    [StringLength(300)]
    public string? InstagramUrl { get; set; }

    [StringLength(300)]
    public string? XUrl { get; set; }

    [StringLength(300)]
    public string? YouTubeUrl { get; set; }

    [StringLength(300)]
    public string? TikTokUrl { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

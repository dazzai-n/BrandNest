using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BrandNest.Models;

/// <summary>
/// R4: an offer inside a campaign (e.g. "20% off with code WINTER20").
/// Valid dates must lie within the campaign's dates; codes are unique within a brand.
/// </summary>
public class Promotion
{
    public int Id { get; set; }

    [Required]
    public int CampaignId { get; set; }

    [ForeignKey(nameof(CampaignId))]
    public Campaign? Campaign { get; set; }

    [Required]
    [StringLength(150)]
    public string Title { get; set; } = string.Empty;

    /// <summary>Optional promo code, stored upper-case (A-Z, 0-9 and '-').</summary>
    [StringLength(30)]
    public string? Code { get; set; }

    /// <summary>Optional discount, 1-90 percent.</summary>
    public int? DiscountPercent { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }

    public DateTime ValidFrom { get; set; }

    public DateTime ValidTo { get; set; }
}

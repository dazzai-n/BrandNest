using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BrandNest.Models;

/// <summary>
/// Influencer profile linked to an Influencer user account.
/// </summary>
public class InfluencerProfile
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    [ForeignKey(nameof(UserId))]
    public ApplicationUser? User { get; set; }

    [Required]
    [StringLength(100)]
    public string ContentCategory { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string AudienceSize { get; set; } = string.Empty;

    [StringLength(200)]
    public string? Location { get; set; }

    [StringLength(100)]
    public string? BudgetRange { get; set; }

    /// <summary>
    /// Minimum budget the influencer accepts (for numeric comparison).
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal? BudgetMin { get; set; }

    /// <summary>
    /// Maximum budget the influencer accepts (for numeric comparison).
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal? BudgetMax { get; set; }

    [StringLength(1000)]
    public string? AudienceInfo { get; set; }

    [StringLength(2000)]
    public string? Bio { get; set; }

    public bool IsAvailable { get; set; } = true;
}

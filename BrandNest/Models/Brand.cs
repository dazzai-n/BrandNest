using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BrandNest.Models;

/// <summary>
/// A brand registered on the platform, owned by a BrandOwner user.
/// </summary>
public class Brand
{
    public int Id { get; set; }

    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    public bool IsVerified { get; set; } = false;

    [Required]
    public int CategoryId { get; set; }

    [ForeignKey(nameof(CategoryId))]
    public Category? Category { get; set; }

    [Required]
    public string OwnerId { get; set; } = string.Empty;

    [ForeignKey(nameof(OwnerId))]
    public ApplicationUser? Owner { get; set; }

    /// <summary>
    /// Budget allocated for influencer collaborations (for matching).
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal? CollaborationBudget { get; set; }
}

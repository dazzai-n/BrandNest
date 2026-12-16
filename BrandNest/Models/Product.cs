using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BrandNest.Models;

/// <summary>
/// R3: a product shown on a brand's page. Optionally belongs to one of the brand's collections.
/// Display only: BrandNest has no cart or checkout (out of scope in the SRS).
/// </summary>
public class Product
{
    public int Id { get; set; }

    [Required]
    public int BrandId { get; set; }

    [ForeignKey(nameof(BrandId))]
    public Brand? Brand { get; set; }

    /// <summary>Optional collection of the same brand (checked in ProductService).</summary>
    public int? CollectionId { get; set; }

    [ForeignKey(nameof(CollectionId))]
    public Collection? Collection { get; set; }

    [Required]
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Price { get; set; }

    [StringLength(300)]
    public string? ImagePath { get; set; }

    /// <summary>False shows the product as "currently unavailable" (it stays visible).</summary>
    public bool IsAvailable { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BrandNest.Models;

/// <summary>
/// R3: a named group of a brand's products (e.g. "Summer 2026"). Names are unique within a brand.
/// Deleting a collection keeps its products (their CollectionId becomes null).
/// </summary>
public class Collection
{
    public int Id { get; set; }

    [Required]
    public int BrandId { get; set; }

    [ForeignKey(nameof(BrandId))]
    public Brand? Brand { get; set; }

    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<Product> Products { get; set; } = new();
}

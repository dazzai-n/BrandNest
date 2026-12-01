using System.ComponentModel.DataAnnotations;

namespace BrandNest.Models;

/// <summary>
/// Product or service category used to group brands and influencers.
/// </summary>
public class Category
{
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;
}

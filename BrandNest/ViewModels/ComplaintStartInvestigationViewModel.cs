using System.ComponentModel.DataAnnotations;

namespace BrandNest.ViewModels;

/// <summary>Admin starts investigation on a complaint.</summary>
public class ComplaintStartInvestigationViewModel
{
    public int ComplaintId { get; set; }

    [StringLength(1000, ErrorMessage = "Note must be at most 1000 characters.")]
    [Display(Name = "Optional note")]
    public string? Note { get; set; }

    public Guid ConcurrencyToken { get; set; }
}
using System.ComponentModel.DataAnnotations;

namespace BrandNest.ViewModels;

/// <summary>Admin dismisses a complaint (note required).</summary>
public class ComplaintDismissViewModel
{
    public int ComplaintId { get; set; }

    [Required(ErrorMessage = "A note is required when dismissing.")]
    [StringLength(1000, ErrorMessage = "Note must be at most 1000 characters.")]
    [Display(Name = "Dismissal note")]
    public string Note { get; set; } = string.Empty;

    public Guid ConcurrencyToken { get; set; }
}
using System.ComponentModel.DataAnnotations;

namespace BrandNest.ViewModels;

/// <summary>Admin resolves a complaint (note required; action chosen).</summary>
public class ComplaintResolveViewModel
{
    public int ComplaintId { get; set; }

    [Required(ErrorMessage = "A note is required when resolving.")]
    [StringLength(1000, ErrorMessage = "Note must be at most 1000 characters.")]
    [Display(Name = "Resolution note")]
    public string Note { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please select an action.")]
    [Display(Name = "Action taken")]
    public BrandNest.Models.ComplaintAction ActionTaken { get; set; } = BrandNest.Models.ComplaintAction.None;

    public Guid ConcurrencyToken { get; set; }
}
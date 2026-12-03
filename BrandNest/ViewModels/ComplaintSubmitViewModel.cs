using System.ComponentModel.DataAnnotations;

namespace BrandNest.ViewModels;

/// <summary>Form model for submitting a complaint about a brand.</summary>
public class ComplaintSubmitViewModel
{
    [Required(ErrorMessage = "Please select a brand to report.")]
    [Display(Name = "Brand")]
    public int BrandId { get; set; }

    [Required(ErrorMessage = "Please select a reason.")]
    [Display(Name = "Reason")]
    public BrandNest.Models.ComplaintReason Reason { get; set; }

    [Required(ErrorMessage = "Description is required.")]
    [StringLength(2000, ErrorMessage = "Description must be at most 2000 characters.")]
    [MinLength(20, ErrorMessage = "Description must be at least 20 characters.")]
    [Display(Name = "Description")]
    public string Description { get; set; } = string.Empty;

    /// <summary>Populated by the controller: brands the user can report (all except their own).</summary>
    public List<ComplaintSelectBrandViewModel> ReportableBrands { get; set; } = new();
}
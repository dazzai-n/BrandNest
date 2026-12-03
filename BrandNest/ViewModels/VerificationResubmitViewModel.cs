using System.ComponentModel.DataAnnotations;

namespace BrandNest.ViewModels;

/// <summary>Form model for a BrandOwner resubmitting after "more info requested".</summary>
public class VerificationResubmitViewModel
{
    public int RequestId { get; set; }

    [Required(ErrorMessage = "A description of the documents is required.")]
    [StringLength(2000, ErrorMessage = "Description must be at most 2000 characters.")]
    [MinLength(20, ErrorMessage = "Description must be at least 20 characters.")]
    [Display(Name = "Documents Description")]
    public string DocumentsDescription { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Links must be at most 1000 characters.")]
    [Display(Name = "Document Links")]
    public string? DocumentLinks { get; set; }

    public System.Guid ConcurrencyToken { get; set; }
}
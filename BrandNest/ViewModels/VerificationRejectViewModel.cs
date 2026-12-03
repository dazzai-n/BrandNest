using System.ComponentModel.DataAnnotations;

namespace BrandNest.ViewModels;

/// <summary>Admin rejects a request (reason required).</summary>
public class VerificationRejectViewModel
{
    public int RequestId { get; set; }

    [Required(ErrorMessage = "A reason is required when rejecting.")]
    [StringLength(1000, ErrorMessage = "Reason must be at most 1000 characters.")]
    [Display(Name = "Reason")]
    public string Reason { get; set; } = string.Empty;

    public System.Guid ConcurrencyToken { get; set; }
}
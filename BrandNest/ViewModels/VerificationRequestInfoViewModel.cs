using System.ComponentModel.DataAnnotations;

namespace BrandNest.ViewModels;

/// <summary>Admin asks the owner for more information (note required).</summary>
public class VerificationRequestInfoViewModel
{
    public int RequestId { get; set; }

    [Required(ErrorMessage = "A note is required when requesting more information.")]
    [StringLength(1000, ErrorMessage = "Note must be at most 1000 characters.")]
    [Display(Name = "Note")]
    public string Note { get; set; } = string.Empty;

    public System.Guid ConcurrencyToken { get; set; }
}
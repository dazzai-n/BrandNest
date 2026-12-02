using System.ComponentModel.DataAnnotations;

namespace BrandNest.ViewModels;

/// <summary>
/// Form model for posting a plain message on a proposal timeline.
/// </summary>
public class ProposalMessageViewModel
{
    [Required(ErrorMessage = "A message is required.")]
    [StringLength(2000, ErrorMessage = "Message must be at most 2000 characters.")]
    public string Message { get; set; } = string.Empty;

    public int ProposalId { get; set; }

    /// <summary>Token as it was when the page was loaded (stale-offer protection).</summary>
    public Guid ConcurrencyToken { get; set; }
}
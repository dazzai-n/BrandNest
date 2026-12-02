using System;
using System.ComponentModel.DataAnnotations;

namespace BrandNest.ViewModels;

/// <summary>
/// Form model for sending a counter-offer during negotiation.
/// ProposedBudget / ProposedDeadline are optional; at least the message is required.
/// </summary>
public class ProposalCounterViewModel
{
    [Required(ErrorMessage = "A message is required.")]
    [StringLength(2000, ErrorMessage = "Message must be at most 2000 characters.")]
    public string Message { get; set; } = string.Empty;

    [Range(0.01, 1_000_000_000, ErrorMessage = "Proposed budget must be greater than 0.")]
    [Display(Name = "Proposed Budget ($)")]
    public decimal? ProposedBudget { get; set; }

    [DataType(DataType.DateTime)]
    [Display(Name = "Proposed Deadline")]
    public DateTime? ProposedDeadline { get; set; }

    public int ProposalId { get; set; }

    /// <summary>Token as it was when the page was loaded (stale-offer protection).</summary>
    public Guid ConcurrencyToken { get; set; }
}
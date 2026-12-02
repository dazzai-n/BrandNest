using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BrandNest.Models;

/// <summary>
/// A single entry in a proposal's negotiation timeline (creation, message,
/// counter-offer, accept, reject or withdraw). History is append-only.
/// </summary>
public class ProposalNegotiationEntry
{
    public int Id { get; set; }

    [Required]
    public int ProposalId { get; set; }

    [ForeignKey(nameof(ProposalId))]
    public CollaborationProposal? Proposal { get; set; }

    [Required]
    public string SenderUserId { get; set; } = string.Empty;

    [ForeignKey(nameof(SenderUserId))]
    public ApplicationUser? Sender { get; set; }

    public ProposalEntryType EntryType { get; set; }

    [StringLength(2000)]
    public string? Message { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal? ProposedBudget { get; set; }

    public DateTime? ProposedDeadline { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
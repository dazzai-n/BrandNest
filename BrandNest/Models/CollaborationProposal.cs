using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BrandNest.Models;

/// <summary>
/// A brand owner's proposal to an influencer to collaborate.
/// Negotiation happens through <see cref="ProposalNegotiationEntry"/> rows; the
/// proposal itself always reflects the latest terms (Budget/Deadline) and status.
/// </summary>
public class CollaborationProposal
{
    public int Id { get; set; }

    [Required]
    public int BrandId { get; set; }

    [ForeignKey(nameof(BrandId))]
    public Brand? Brand { get; set; }

    [Required]
    public int InfluencerProfileId { get; set; }

    [ForeignKey(nameof(InfluencerProfileId))]
    public InfluencerProfile? InfluencerProfile { get; set; }

    [Required]
    [StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Requirements { get; set; }

    [StringLength(2000)]
    public string? ContentDeliverables { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Budget { get; set; }

    public DateTime Deadline { get; set; }

    public ProposalStatus Status { get; set; } = ProposalStatus.Pending;

    /// <summary>
    /// UserId of whoever made the latest offer (creator or last counter-offer sender).
    /// The party who did NOT make the latest offer is the only one allowed to accept.
    /// </summary>
    [Required]
    public string LastOfferBy { get; set; } = string.Empty;

    [ForeignKey(nameof(LastOfferBy))]
    public ApplicationUser? LastOfferByUser { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Concurrency token. Rotated on every successful transition so two users cannot
    /// transition the same proposal at the same time (MySQL has no native rowversion).
    /// </summary>
    [ConcurrencyCheck]
    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();

    public ICollection<ProposalNegotiationEntry> Entries { get; set; } = new List<ProposalNegotiationEntry>();
}
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BrandNest.Models;

/// <summary>
/// A collaboration created automatically when a proposal is accepted (R14).
/// Exactly one collaboration per proposal (unique ProposalId). Both parties track
/// it through stages and deliverables until it is Completed.
/// </summary>
public class Collaboration
{
    public int Id { get; set; }

    [Required]
    public int ProposalId { get; set; }

    [ForeignKey(nameof(ProposalId))]
    public CollaborationProposal? Proposal { get; set; }

    public CollaborationStage Stage { get; set; } = CollaborationStage.Accepted;

    public DateTime StartDate { get; set; }

    public DateTime Deadline { get; set; }

    public DateTime? CompletedAt { get; set; }

    /// <summary>
    /// Concurrency token rotated on every state change (MySQL has no native rowversion).
    /// </summary>
    [ConcurrencyCheck]
    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Deliverable> Deliverables { get; set; } = new List<Deliverable>();

    public ICollection<CollaborationActivity> Activities { get; set; } = new List<CollaborationActivity>();
}
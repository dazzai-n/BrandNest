using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BrandNest.Models;

/// <summary>
/// R19: one append-only history entry for a <see cref="VerificationRequest"/>.
/// Rows are never updated or deleted.
/// </summary>
public class VerificationEvent
{
    public int Id { get; set; }

    [Required]
    public int RequestId { get; set; }

    [ForeignKey(nameof(RequestId))]
    public VerificationRequest? Request { get; set; }

    [Required]
    [StringLength(191)]
    public string ActorUserId { get; set; } = string.Empty;

    [ForeignKey(nameof(ActorUserId))]
    public ApplicationUser? Actor { get; set; }

    public VerificationEventType EventType { get; set; }

    [StringLength(1000)]
    public string? Note { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
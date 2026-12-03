using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BrandNest.Models;

/// <summary>
/// R19: a brand owner's request to have one of their brands verified.
/// The full lifecycle is kept in <see cref="Events"/> (append-only); the request
/// row itself always reflects the current <see cref="Status"/>.
/// </summary>
public class VerificationRequest
{
    public int Id { get; set; }

    [Required]
    public int BrandId { get; set; }

    [ForeignKey(nameof(BrandId))]
    public Brand? Brand { get; set; }

    /// <summary>Identity user id of the BrandOwner who submitted the request.</summary>
    [Required]
    [StringLength(191)]
    public string SubmittedByUserId { get; set; } = string.Empty;

    [ForeignKey(nameof(SubmittedByUserId))]
    public ApplicationUser? SubmittedByUser { get; set; }

    [Required]
    [StringLength(200)]
    public string BusinessName { get; set; } = string.Empty;

    [StringLength(100)]
    public string? RegistrationNumber { get; set; }

    [Required]
    [StringLength(2000)]
    public string DocumentsDescription { get; set; } = string.Empty;

    /// <summary>Up to 5 absolute http/https links, one per line.</summary>
    [StringLength(1000)]
    public string? DocumentLinks { get; set; }

    public VerificationStatus Status { get; set; } = VerificationStatus.Pending;

    /// <summary>Admin who reviewed the request (null until reviewed).</summary>
    [StringLength(191)]
    public string? ReviewedByUserId { get; set; }

    [ForeignKey(nameof(ReviewedByUserId))]
    public ApplicationUser? ReviewedByUser { get; set; }

    public DateTime? ReviewedAt { get; set; }

    [StringLength(1000)]
    public string? AdminNote { get; set; }

    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Concurrency token. Rotated on every successful transition so two reviewers
    /// cannot act on the same request at once (MySQL has no native rowversion).
    /// </summary>
    [ConcurrencyCheck]
    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();

    public ICollection<VerificationEvent> Events { get; set; } = new List<VerificationEvent>();
}
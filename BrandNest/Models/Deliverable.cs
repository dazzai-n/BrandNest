using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BrandNest.Models;

/// <summary>
/// A single content deliverable the influencer must produce for a collaboration.
/// </summary>
public class Deliverable
{
    public int Id { get; set; }

    [Required]
    public int CollaborationId { get; set; }

    [ForeignKey(nameof(CollaborationId))]
    public Collaboration? Collaboration { get; set; }

    [Required]
    [StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    public DateTime DueDate { get; set; }

    public DeliverableStatus Status { get; set; } = DeliverableStatus.Pending;

    [StringLength(500)]
    public string? SubmissionUrl { get; set; }

    [StringLength(2000)]
    public string? SubmissionNotes { get; set; }

    public DateTime? SubmittedAt { get; set; }

    [StringLength(2000)]
    public string? ReviewFeedback { get; set; }

    public DateTime? ReviewedAt { get; set; }
}
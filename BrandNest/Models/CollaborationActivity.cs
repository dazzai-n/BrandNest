using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BrandNest.Models;

/// <summary>
/// An append-only activity/timeline entry for a collaboration. Never deleted.
/// </summary>
public class CollaborationActivity
{
    public int Id { get; set; }

    [Required]
    public int CollaborationId { get; set; }

    [ForeignKey(nameof(CollaborationId))]
    public Collaboration? Collaboration { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    [ForeignKey(nameof(UserId))]
    public ApplicationUser? User { get; set; }

    [Required]
    [StringLength(500)]
    public string Text { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
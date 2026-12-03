using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BrandNest.Models;

/// <summary>
/// R20 append-only history entry for a <see cref="Complaint"/>.
/// </summary>
public class ComplaintEvent
{
    public int Id { get; set; }

    public int ComplaintId { get; set; }

    [ForeignKey(nameof(ComplaintId))]
    public Complaint? Complaint { get; set; }

    [Required]
    [StringLength(191)]
    public string ActorUserId { get; set; } = string.Empty;

    [ForeignKey(nameof(ActorUserId))]
    public ApplicationUser? Actor { get; set; }

    public ComplaintEventType EventType { get; set; }

    [StringLength(1000)]
    public string? Note { get; set; }

    public DateTime CreatedAt { get; set; }
}
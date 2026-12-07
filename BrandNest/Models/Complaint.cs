using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BrandNest.Models;

/// <summary>
/// R20 complaint submitted by a user about a brand.
/// </summary>
public class Complaint
{
    public int Id { get; set; }

    [Required]
    [StringLength(191)]
    public string ReporterUserId { get; set; } = string.Empty;

    [ForeignKey(nameof(ReporterUserId))]
    public ApplicationUser? Reporter { get; set; }

    public ComplaintTargetType TargetType { get; set; } = ComplaintTargetType.Brand;

    public int TargetId { get; set; }

    [ForeignKey(nameof(TargetId))]
    public Brand? Brand { get; set; }

    public ComplaintReason Reason { get; set; }

    [Required]
    [StringLength(2000)]
    public string Description { get; set; } = string.Empty;

    public ComplaintStatus Status { get; set; } = ComplaintStatus.Open;

    public ComplaintAction ActionTaken { get; set; } = ComplaintAction.None;

    [StringLength(1000)]
    public string? AdminNote { get; set; }

    [StringLength(191)]
    public string? HandledByUserId { get; set; }

    [ForeignKey(nameof(HandledByUserId))]
    public ApplicationUser? HandledByUser { get; set; }

    public DateTime? HandledAt { get; set; }

    public DateTime SubmittedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    [ConcurrencyCheck]
    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();

    public ICollection<ComplaintEvent> Events { get; set; } = new List<ComplaintEvent>();
}
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BrandNest.Models;

/// <summary>
/// R5: a brand event or announcement (launch, sale, announcement...) shown on the brand's
/// timeline and calendar. Named BrandEvent because "event" is a C# keyword; the table is "Events"
/// (the class diagram's Event entity).
/// Times are site (server) local time. PublishAt schedules when the event becomes public.
/// </summary>
[Table("Events")]
public class BrandEvent
{
    public int Id { get; set; }

    [Required]
    public int BrandId { get; set; }

    [ForeignKey(nameof(BrandId))]
    public Brand? Brand { get; set; }

    [Required]
    [StringLength(150)]
    public string Title { get; set; } = string.Empty;

    public EventType Type { get; set; } = EventType.Announcement;

    [StringLength(2000)]
    public string? Description { get; set; }

    public DateTime StartDate { get; set; }

    /// <summary>Optional end; null means a single moment (e.g. an announcement).</summary>
    public DateTime? EndDate { get; set; }

    [StringLength(200)]
    public string? Location { get; set; }

    /// <summary>Null = public immediately; otherwise hidden from everyone but the owner until this time.</summary>
    public DateTime? PublishAt { get; set; }

    /// <summary>Cancelled events stay on the timeline with a "Cancelled" badge.</summary>
    public bool IsCancelled { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

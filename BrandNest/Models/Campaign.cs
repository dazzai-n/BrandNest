using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BrandNest.Models;

/// <summary>
/// R4: a brand's promotional campaign. Field names follow the class diagram
/// (Id, BrandId, Title, Type, Status, Goal) because R8 (performance), R10 (budget/ROI)
/// and R11 (strategy) link to campaigns.
/// </summary>
public class Campaign
{
    public int Id { get; set; }

    [Required]
    public int BrandId { get; set; }

    [ForeignKey(nameof(BrandId))]
    public Brand? Brand { get; set; }

    [Required]
    [StringLength(150)]
    public string Title { get; set; } = string.Empty;

    public CampaignType Type { get; set; } = CampaignType.Launch;

    public CampaignStatus Status { get; set; } = CampaignStatus.Draft;

    /// <summary>What the campaign should achieve, e.g. "500 new newsletter sign-ups".</summary>
    [Required]
    [StringLength(500)]
    public string Goal { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    /// <summary>First day of the campaign (date only, time is 00:00).</summary>
    public DateTime StartDate { get; set; }

    /// <summary>Last day of the campaign (inclusive, date only).</summary>
    public DateTime EndDate { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Rotated on every change so two stale forms cannot both change the campaign.</summary>
    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();

    public List<Promotion> Promotions { get; set; } = new();
}

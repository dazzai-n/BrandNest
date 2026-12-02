using System;
using BrandNest.Models;

namespace BrandNest.ViewModels;

/// <summary>A row in the collaborations list.</summary>
public class CollaborationListItemViewModel
{
    public int Id { get; set; }
    public int ProposalId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string BrandName { get; set; } = string.Empty;
    public string InfluencerName { get; set; } = string.Empty;
    public CollaborationStage Stage { get; set; }
    public string StageText { get; set; } = string.Empty;
    public DateTime Deadline { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int Progress { get; set; }
    public bool Overdue { get; set; }
    public bool IsBrandOwner { get; set; }
    public bool IsInfluencer { get; set; }
}
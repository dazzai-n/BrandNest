using System;
using System.Collections.Generic;
using BrandNest.Models;

namespace BrandNest.ViewModels;

/// <summary>Full tracker page model.</summary>
public class CollaborationDetailsViewModel
{
    public int Id { get; set; }
    public int ProposalId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string BrandName { get; set; } = string.Empty;
    public string InfluencerName { get; set; } = string.Empty;
    public CollaborationStage Stage { get; set; }
    public string StageText { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime Deadline { get; set; }
    public DateTime? CompletedAt { get; set; }
    public bool Overdue { get; set; }
    public int Progress { get; set; }
    public bool IsBrandOwner { get; set; }
    public bool IsInfluencer { get; set; }
    public Guid ConcurrencyToken { get; set; }

    public List<DeliverableViewModel> Deliverables { get; set; } = new();
    public List<ActivityViewModel> Activities { get; set; } = new();

    public bool CanSubmitForReview { get; set; }
    public bool CanStartReview { get; set; }
    public bool CanComplete { get; set; }
    public bool CanAddDeliverable { get; set; }
}
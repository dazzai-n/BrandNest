using System;
using System.Collections.Generic;
using BrandNest.Models;

namespace BrandNest.ViewModels;

/// <summary>
/// Full details for the negotiation page. The Can* flags are computed on the
/// server so the view only renders the actions the current user may perform.
/// </summary>
public class ProposalDetailsViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Requirements { get; set; }
    public string? ContentDeliverables { get; set; }
    public decimal Budget { get; set; }
    public DateTime Deadline { get; set; }
    public ProposalStatus Status { get; set; }
    public string StatusText { get; set; } = string.Empty;

    public int BrandId { get; set; }
    public string BrandName { get; set; } = string.Empty;

    public int InfluencerProfileId { get; set; }
    public string InfluencerName { get; set; } = string.Empty;

    public string? LastOfferByName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    /// <summary>Token as rendered; forms submit it back for stale-offer protection.</summary>
    public Guid ConcurrencyToken { get; set; }

    /// <summary>R14: the collaboration created when this proposal was accepted, if any.</summary>
    public int? CollaborationId { get; set; }

    public bool IsBrandOwner { get; set; }
    public bool IsInfluencer { get; set; }

    public List<ProposalEntryViewModel> Entries { get; set; } = new();

    // Allowed actions for the current user (server-computed).
    public bool CanCounter { get; set; }
    public bool CanAccept { get; set; }
    public bool CanReject { get; set; }
    public bool CanWithdraw { get; set; }
    public bool CanMessage { get; set; }
}
using System;
using BrandNest.Models;

namespace BrandNest.ViewModels;

/// <summary>
/// A single proposal row shown in the "My Proposals" list.
/// </summary>
public class ProposalListItemViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string BrandName { get; set; } = string.Empty;
    public string InfluencerName { get; set; } = string.Empty;
    public ProposalStatus Status { get; set; }
    public string StatusText { get; set; } = string.Empty;
    public decimal Budget { get; set; }
    public DateTime Deadline { get; set; }
    public string? LastOfferByName { get; set; }
    public DateTime UpdatedAt { get; set; }

    /// <summary>True when the current user is the brand owner of this proposal.</summary>
    public bool IsBrandOwner { get; set; }

    /// <summary>True when the current user is the influencer of this proposal.</summary>
    public bool IsInfluencer { get; set; }
}
using System;
using System.Collections.Generic;

namespace BrandNest.ViewModels;

/// <summary>
/// One timeline entry on the proposal details page.
/// </summary>
public class ProposalEntryViewModel
{
    public int Id { get; set; }
    public string EntryTypeText { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;
    public string? Message { get; set; }
    public decimal? ProposedBudget { get; set; }
    public DateTime? ProposedDeadline { get; set; }
    public DateTime CreatedAt { get; set; }

    /// <summary>True when the current user sent this entry.</summary>
    public bool IsCurrentUser { get; set; }
}
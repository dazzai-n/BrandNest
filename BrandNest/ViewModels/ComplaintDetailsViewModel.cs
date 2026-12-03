using System;
using System.Collections.Generic;
using BrandNest.Models;

namespace BrandNest.ViewModels;

/// <summary>Full complaint details page model (reporter or admin).</summary>
public class ComplaintDetailsViewModel
{
    public int Id { get; set; }
    public int BrandId { get; set; }
    public string BrandName { get; set; } = string.Empty;
    public string ReporterName { get; set; } = string.Empty;
    public ComplaintReason Reason { get; set; }
    public string ReasonText { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ComplaintStatus Status { get; set; }
    public string StatusText { get; set; } = string.Empty;
    public ComplaintAction ActionTaken { get; set; }
    public string ActionTakenText { get; set; } = string.Empty;
    public string? AdminNote { get; set; }
    public DateTime SubmittedAt { get; set; }
    public DateTime? HandledAt { get; set; }
    public string? HandledByName { get; set; }
    public Guid ConcurrencyToken { get; set; }

    public bool IsReporter { get; set; }
    public bool IsAdmin { get; set; }

    public List<ComplaintEventViewModel> Events { get; set; } = new();

    // Allowed actions for the current user (server-computed).
    public bool CanStartInvestigation { get; set; }
    public bool CanResolve { get; set; }
    public bool CanDismiss { get; set; }
}
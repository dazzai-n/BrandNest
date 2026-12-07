using System;
using BrandNest.Models;

namespace BrandNest.ViewModels;

/// <summary>A row in the reporter's "My Complaints" list.</summary>
public class ComplaintListItemViewModel
{
    public int Id { get; set; }
    public string BrandName { get; set; } = string.Empty;
    public ComplaintReason Reason { get; set; }
    public string ReasonText { get; set; } = string.Empty;
    public ComplaintStatus Status { get; set; }
    public string StatusText { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; }
    public DateTime? HandledAt { get; set; }
}
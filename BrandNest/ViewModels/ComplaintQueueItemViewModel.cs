using System;
using BrandNest.Models;

namespace BrandNest.ViewModels;

/// <summary>A row in the Admin complaint queue.</summary>
public class ComplaintQueueItemViewModel
{
    public int Id { get; set; }
    public string ReporterName { get; set; } = string.Empty;
    public string BrandName { get; set; } = string.Empty;
    public ComplaintReason Reason { get; set; }
    public string ReasonText { get; set; } = string.Empty;
    public ComplaintStatus Status { get; set; }
    public string StatusText { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; }
}
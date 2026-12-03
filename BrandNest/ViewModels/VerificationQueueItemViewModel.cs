using System;
using BrandNest.Models;

namespace BrandNest.ViewModels;

/// <summary>A row in the Admin verification queue.</summary>
public class VerificationQueueItemViewModel
{
    public int Id { get; set; }
    public string BrandName { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public string BusinessName { get; set; } = string.Empty;
    public VerificationStatus Status { get; set; }
    public string StatusText { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; }
}
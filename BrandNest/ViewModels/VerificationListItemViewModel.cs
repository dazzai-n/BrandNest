using System;
using BrandNest.Models;

namespace BrandNest.ViewModels;

/// <summary>A row in the BrandOwner's "My Verifications" list.</summary>
public class VerificationListItemViewModel
{
    public int Id { get; set; }
    public string BrandName { get; set; } = string.Empty;
    public string BusinessName { get; set; } = string.Empty;
    public VerificationStatus Status { get; set; }
    public string StatusText { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
}
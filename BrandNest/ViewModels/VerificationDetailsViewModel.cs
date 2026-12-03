using System;
using System.Collections.Generic;
using BrandNest.Models;

namespace BrandNest.ViewModels;

/// <summary>Full verification details page model (owner or admin).</summary>
public class VerificationDetailsViewModel
{
    public int Id { get; set; }
    public int BrandId { get; set; }
    public string BrandName { get; set; } = string.Empty;
    public string BusinessName { get; set; } = string.Empty;
    public string? RegistrationNumber { get; set; }
    public string DocumentsDescription { get; set; } = string.Empty;
    public string? DocumentLinks { get; set; }
    public VerificationStatus Status { get; set; }
    public string StatusText { get; set; } = string.Empty;
    public string? AdminNote { get; set; }
    public DateTime SubmittedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public Guid ConcurrencyToken { get; set; }

    public bool IsAdmin { get; set; }
    public bool IsOwner { get; set; }

    public List<VerificationEventViewModel> Events { get; set; } = new();

    // Allowed actions for the current user (server-computed).
    public bool CanResubmit { get; set; }
    public bool CanApprove { get; set; }
    public bool CanReject { get; set; }
    public bool CanRequestInfo { get; set; }
}
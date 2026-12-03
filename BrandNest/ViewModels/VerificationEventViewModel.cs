using System;
using BrandNest.Models;

namespace BrandNest.ViewModels;

/// <summary>One history entry on the verification details page.</summary>
public class VerificationEventViewModel
{
    public int Id { get; set; }
    public string ActorName { get; set; } = string.Empty;
    public VerificationEventType EventType { get; set; }
    public string EventTypeText { get; set; } = string.Empty;
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }
}
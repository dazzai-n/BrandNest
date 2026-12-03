using System;
using BrandNest.Models;

namespace BrandNest.ViewModels;

/// <summary>A deliverable row on the tracker page.</summary>
public class DeliverableViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime DueDate { get; set; }
    public DeliverableStatus Status { get; set; }
    public string StatusText { get; set; } = string.Empty;
    public string? SubmissionUrl { get; set; }
    public string? SubmissionNotes { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public string? ReviewFeedback { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public bool Overdue { get; set; }
    public bool CanSubmit { get; set; }
    public bool CanReview { get; set; }
}
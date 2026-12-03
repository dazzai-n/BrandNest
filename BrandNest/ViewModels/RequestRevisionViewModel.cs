using System;
using System.ComponentModel.DataAnnotations;

namespace BrandNest.ViewModels;

/// <summary>Brand owner requests a revision (feedback required).</summary>
public class RequestRevisionViewModel
{
    public int DeliverableId { get; set; }
    public int CollaborationId { get; set; }

    [Required(ErrorMessage = "Feedback is required when requesting a revision.")]
    [StringLength(2000, ErrorMessage = "Feedback must be at most 2000 characters.")]
    [Display(Name = "Feedback")]
    public string ReviewFeedback { get; set; } = string.Empty;

    public Guid ConcurrencyToken { get; set; }
}
using System;
using System.ComponentModel.DataAnnotations;

namespace BrandNest.ViewModels;

/// <summary>Influencer submits a deliverable (URL + notes).</summary>
public class SubmitDeliverableViewModel
{
    public int DeliverableId { get; set; }
    public int CollaborationId { get; set; }

    [Required(ErrorMessage = "A submission URL is required.")]
    [Url(ErrorMessage = "Enter a valid http or https URL.")]
    [StringLength(500)]
    [Display(Name = "Submission URL")]
    public string SubmissionUrl { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Notes must be at most 2000 characters.")]
    [Display(Name = "Notes")]
    public string? SubmissionNotes { get; set; }

    public Guid ConcurrencyToken { get; set; }
}
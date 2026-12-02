using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BrandNest.ViewModels;

/// <summary>
/// Form model for creating a collaboration proposal (BrandOwner only).
/// Business rules (ownership, influencer availability, future deadline,
/// single open proposal) are enforced in ProposalService, not here.
/// </summary>
public class ProposalCreateViewModel
{
    [Required(ErrorMessage = "Please select a brand.")]
    [Display(Name = "Your Brand")]
    public int BrandId { get; set; }

    [Required]
    public int InfluencerProfileId { get; set; }

    [Required(ErrorMessage = "A title is required.")]
    [StringLength(200, ErrorMessage = "Title must be at most 200 characters.")]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Requirements must be at most 2000 characters.")]
    public string? Requirements { get; set; }

    [StringLength(2000, ErrorMessage = "Content deliverables must be at most 2000 characters.")]
    [Display(Name = "Content Deliverables")]
    public string? ContentDeliverables { get; set; }

    [Required(ErrorMessage = "A budget is required.")]
    [Range(0.01, 1_000_000_000, ErrorMessage = "Budget must be greater than 0.")]
    [Display(Name = "Budget ($)")]
    public decimal Budget { get; set; }

    [Required(ErrorMessage = "A deadline is required.")]
    [DataType(DataType.DateTime)]
    public DateTime Deadline { get; set; }

    /// <summary>Populated by the controller with the owner's own brands.</summary>
    public List<SelectListItem> AvailableBrands { get; set; } = new();
}
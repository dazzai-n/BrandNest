using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace BrandNest.ViewModels;

/// <summary>Form model for a BrandOwner submitting a verification request.</summary>
public class VerificationSubmitViewModel
{
    [Required(ErrorMessage = "Please select a brand.")]
    [Display(Name = "Brand")]
    public int BrandId { get; set; }

    [Required(ErrorMessage = "Business name is required.")]
    [StringLength(200, ErrorMessage = "Business name must be at most 200 characters.")]
    [Display(Name = "Business Name")]
    public string BusinessName { get; set; } = string.Empty;

    [StringLength(100, ErrorMessage = "Registration number must be at most 100 characters.")]
    [Display(Name = "Registration Number")]
    public string? RegistrationNumber { get; set; }

    [Required(ErrorMessage = "A description of the documents is required.")]
    [StringLength(2000, ErrorMessage = "Description must be at most 2000 characters.")]
    [MinLength(20, ErrorMessage = "Description must be at least 20 characters.")]
    [Display(Name = "Documents Description")]
    public string DocumentsDescription { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Links must be at most 1000 characters.")]
    [Display(Name = "Document Links")]
    public string? DocumentLinks { get; set; }

    /// <summary>Populated by the controller: the owner's unverified brands without an open request.</summary>
    public List<VerificationSelectBrandViewModel> AvailableBrands { get; set; } = new();
}
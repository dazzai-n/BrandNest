using System;
using System.ComponentModel.DataAnnotations;

namespace BrandNest.ViewModels;

/// <summary>Brand owner adds a deliverable while the collaboration is not completed.</summary>
public class AddDeliverableViewModel
{
    public int CollaborationId { get; set; }

    [Required(ErrorMessage = "A title is required.")]
    [StringLength(200, ErrorMessage = "Title must be at most 200 characters.")]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Description must be at most 2000 characters.")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "A due date is required.")]
    [DataType(DataType.DateTime)]
    public DateTime DueDate { get; set; }

    public Guid ConcurrencyToken { get; set; }
}
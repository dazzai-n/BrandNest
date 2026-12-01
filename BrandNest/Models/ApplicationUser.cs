using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace BrandNest.Models;

/// <summary>
/// Application user extending IdentityUser with a display name and role.
/// </summary>
public class ApplicationUser : IdentityUser
{
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public UserRole Role { get; set; } = UserRole.Member;
}

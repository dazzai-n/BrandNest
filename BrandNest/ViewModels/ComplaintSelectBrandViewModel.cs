namespace BrandNest.ViewModels;

/// <summary>One brand option in the report dropdown (all brands except the user's own).</summary>
public class ComplaintSelectBrandViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsVerified { get; set; }
}
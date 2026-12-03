namespace BrandNest.ViewModels;

/// <summary>One brand option in the submit dropdown (owner's unverified, no open request).</summary>
public class VerificationSelectBrandViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
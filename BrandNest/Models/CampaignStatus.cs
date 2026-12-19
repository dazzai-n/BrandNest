namespace BrandNest.Models;

/// <summary>
/// R4: campaign lifecycle. Draft -> Active (launch) -> Completed; Draft or Active -> Cancelled.
/// Completed and Cancelled are final. Completed campaigns are what R8 (performance) evaluates.
/// </summary>
public enum CampaignStatus
{
    Draft = 0,
    Active = 1,
    Completed = 2,
    Cancelled = 3
}

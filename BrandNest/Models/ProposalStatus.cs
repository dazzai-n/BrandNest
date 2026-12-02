namespace BrandNest.Models;

/// <summary>
/// Lifecycle states of a collaboration proposal.
/// Pending and Negotiating are "open"; Accepted, Rejected and Withdrawn are final.
/// </summary>
public enum ProposalStatus
{
    Pending = 0,
    Negotiating = 1,
    Accepted = 2,
    Rejected = 3,
    Withdrawn = 4
}
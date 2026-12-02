namespace BrandNest.Models;

/// <summary>
/// The kind of entry recorded in a proposal's negotiation timeline.
/// </summary>
public enum ProposalEntryType
{
    Created = 0,
    Message = 1,
    CounterOffer = 2,
    Accept = 3,
    Reject = 4,
    Withdraw = 5
}
using System.Collections.Generic;
using System.Threading.Tasks;
using BrandNest.Models;
using BrandNest.ViewModels;

namespace BrandNest.Services;

/// <summary>
/// Contract for the R13 collaboration proposal &amp; negotiation workflow.
/// All business rules live here (not in the controller).
/// </summary>
public interface IProposalService
{
    /// <summary>Create a proposal. Returns a result (never null).</summary>
    Task<ProposalActionResult> CreateAsync(string userId, ProposalCreateViewModel model);

    /// <summary>List proposals the current user is part of, optionally filtered by status.</summary>
    Task<List<ProposalListItemViewModel>> GetMineAsync(string userId, ProposalStatus? status);

    /// <summary>
    /// Details for the negotiation page. Returns null when the proposal does not
    /// exist OR the user is not the brand owner / influencer (controller maps to 404).
    /// </summary>
    Task<ProposalDetailsViewModel?> GetDetailsAsync(string userId, int id);

    /// <summary>Counter-offer. Null = not found / not a party (404).</summary>
    Task<ProposalActionResult?> SendCounterAsync(string userId, int id, Guid expectedToken, ProposalCounterViewModel model);

    /// <summary>Accept. Null = not found / not a party (404).</summary>
    Task<ProposalActionResult?> AcceptAsync(string userId, int id, Guid expectedToken);

    /// <summary>Reject (influencer only). Null = not found / not a party (404).</summary>
    Task<ProposalActionResult?> RejectAsync(string userId, int id, Guid expectedToken);

    /// <summary>Withdraw (brand owner only). Null = not found / not a party (404).</summary>
    Task<ProposalActionResult?> WithdrawAsync(string userId, int id, Guid expectedToken);

    /// <summary>Post a message. Null = not found / not a party (404).</summary>
    Task<ProposalActionResult?> SendMessageAsync(string userId, int id, Guid expectedToken, ProposalMessageViewModel model);

    /// <summary>
    /// Hook invoked once a proposal becomes Accepted. R13 only sets the status and
    /// notifies; R14 will extend this to create the Collaboration and Deliverables.
    /// </summary>
    Task OnProposalAcceptedAsync(CollaborationProposal proposal);
}

/// <summary>
/// Outcome of a proposal command. Success=false carries a user-facing error message.
/// </summary>
public class ProposalActionResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public int ProposalId { get; set; }

    public static ProposalActionResult Ok(int proposalId) => new() { Success = true, ProposalId = proposalId };
    public static ProposalActionResult Fail(string errorMessage) => new() { Success = false, ErrorMessage = errorMessage };
}
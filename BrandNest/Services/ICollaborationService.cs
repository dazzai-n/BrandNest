using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BrandNest.Models;
using BrandNest.ViewModels;

namespace BrandNest.Services;

/// <summary>
/// Contract for the R14 collaboration tracking workflow. All rules live here
/// (not in the controller).
/// </summary>
public interface ICollaborationService
{
    /// <summary>
    /// Build the Collaboration (+ deliverables + "Collaboration started" activity) for a
    /// just-accepted proposal and add it to the current DbContext WITHOUT saving, so it is
    /// persisted in the same SaveChanges as the proposal's Accept. Idempotent.
    /// </summary>
    Task AddForAcceptanceAsync(CollaborationProposal proposal);

    /// <summary>Seeder backfill: create a Collaboration for every Accepted proposal that has none. Idempotent.</summary>
    Task BackfillAsync();

    /// <summary>List collaborations the current user is part of, optionally filtered by stage.</summary>
    Task<List<CollaborationListItemViewModel>> GetMineAsync(string userId, CollaborationStage? stage);

    /// <summary>Details for the tracker page. Null = not found or not a party (controller maps to 404).</summary>
    Task<CollaborationDetailsViewModel?> GetDetailsAsync(string userId, int id);

    /// <summary>Influencer submits content for a deliverable. Null = not found / not a party (404).</summary>
    Task<CollaborationActionResult?> SubmitDeliverableAsync(string userId, int deliverableId, Guid expectedToken, SubmitDeliverableViewModel model);

    /// <summary>Influencer submits the collaboration for review. Null = 404.</summary>
    Task<CollaborationActionResult?> SubmitForReviewAsync(string userId, int id, Guid expectedToken);

    /// <summary>Brand owner starts the review. Null = 404.</summary>
    Task<CollaborationActionResult?> StartReviewAsync(string userId, int id, Guid expectedToken);

    /// <summary>Brand owner approves a submitted deliverable. Null = 404.</summary>
    Task<CollaborationActionResult?> ApproveDeliverableAsync(string userId, int deliverableId, Guid expectedToken);

    /// <summary>Brand owner requests a revision (feedback required). Null = 404.</summary>
    Task<CollaborationActionResult?> RequestRevisionAsync(string userId, int deliverableId, Guid expectedToken, RequestRevisionViewModel model);

    /// <summary>Brand owner completes the collaboration (all deliverables approved). Null = 404.</summary>
    Task<CollaborationActionResult?> CompleteAsync(string userId, int id, Guid expectedToken);

    /// <summary>Brand owner adds a deliverable while not completed. Null = 404.</summary>
    Task<CollaborationActionResult?> AddDeliverableAsync(string userId, int id, Guid expectedToken, AddDeliverableViewModel model);

    /// <summary>Returns the collaboration id for a proposal, or null if none exists.</summary>
    Task<int?> GetCollaborationIdForProposalAsync(int proposalId);
}

/// <summary>Outcome of a collaboration command.</summary>
public class CollaborationActionResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public int CollaborationId { get; set; }

    public static CollaborationActionResult Ok(int collaborationId) => new() { Success = true, CollaborationId = collaborationId };
    public static CollaborationActionResult Fail(string errorMessage) => new() { Success = false, ErrorMessage = errorMessage };
}
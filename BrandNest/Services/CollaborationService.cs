using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BrandNest.Data;
using BrandNest.Models;
using BrandNest.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BrandNest.Services;

/// <summary>
/// R14 collaboration tracking.
///
/// Stage flow (forward only):
///   Accepted --(influencer: all deliverables submitted)--> ContentSubmitted
///   ContentSubmitted --(brand owner: start review)--> UnderReview
///   UnderReview --(brand owner: all approved + complete)--> Completed
///   UnderReview --(brand owner: request revision)--> Accepted (so the influencer can resubmit)
///
/// Completed is final. Every state change rotates the ConcurrencyToken and compares the
/// page-load token; a mismatch returns "Please refresh and try again."
/// </summary>
public class CollaborationService : ICollaborationService
{
    private readonly AppDbContext _context;
    private readonly INotificationService _notifications;

    private const string StaleTokenMessage = "Please refresh and try again.";

    public CollaborationService(AppDbContext context, INotificationService notifications)
    {
        _context = context;
        _notifications = notifications;
    }

    // ---- Create on acceptance (same SaveChanges as the proposal Accept) ----

    public async Task AddForAcceptanceAsync(CollaborationProposal proposal)
    {
        // Idempotent: never create a second collaboration for the same proposal.
        var exists = await _context.Collaborations.AnyAsync(c => c.ProposalId == proposal.Id);
        if (exists) return;

        var now = DateTime.UtcNow;
        var collaboration = new Collaboration
        {
            ProposalId = proposal.Id,
            Stage = CollaborationStage.Accepted,
            StartDate = now,
            Deadline = proposal.Deadline,
            CreatedAt = now,
            UpdatedAt = now,
            ConcurrencyToken = Guid.NewGuid()
        };
        _context.Collaborations.Add(collaboration);

        // Build deliverables from the proposal's ContentDeliverables.
        var titles = SplitDeliverables(proposal.ContentDeliverables).ToList();
        if (titles.Count == 0) titles.Add("Content for campaign");
        foreach (var title in titles)
        {
            _context.Deliverables.Add(new Deliverable
            {
                Collaboration = collaboration,
                Title = title,
                DueDate = proposal.Deadline,
                Status = DeliverableStatus.Pending
            });
        }

        _context.CollaborationActivities.Add(new CollaborationActivity
        {
            Collaboration = collaboration,
            UserId = proposal.LastOfferBy,
            Text = "Collaboration started",
            CreatedAt = now
        });
        // NOTE: no SaveChanges here — the caller saves proposal + collaboration together.
    }

    public async Task BackfillAsync()
    {
        // Accepted proposals that still have no collaboration.
        var missing = await _context.CollaborationProposals
            .Where(p => p.Status == ProposalStatus.Accepted)
            .Where(p => !_context.Collaborations.Any(c => c.ProposalId == p.Id))
            .ToListAsync();

        foreach (var proposal in missing)
        {
            await AddForAcceptanceAsync(proposal);
        }

        if (missing.Count > 0)
        {
            await _context.SaveChangesAsync();
        }
    }

    // ---- List / Details ---------------------------------------------------

    public async Task<List<CollaborationListItemViewModel>> GetMineAsync(string userId, CollaborationStage? stage)
    {
        var query = _context.Collaborations
            .Include(c => c.Proposal).ThenInclude(p => p!.Brand)
            .Include(c => c.Proposal).ThenInclude(p => p!.InfluencerProfile).ThenInclude(ip => ip!.User)
            .Include(c => c.Deliverables)
            .Where(c => (c.Proposal!.Brand!.OwnerId == userId) ||
                        (c.Proposal!.InfluencerProfile!.UserId == userId));

        if (stage.HasValue)
        {
            query = query.Where(c => c.Stage == stage.Value);
        }

        var rows = await query.OrderByDescending(c => c.UpdatedAt).ToListAsync();

        return rows.Select(c => new CollaborationListItemViewModel
        {
            Id = c.Id,
            ProposalId = c.ProposalId,
            Title = c.Proposal?.Title ?? "Collaboration",
            BrandName = c.Proposal?.Brand?.Name ?? "Unknown",
            InfluencerName = c.Proposal?.InfluencerProfile?.User?.Name ?? "Unknown",
            Stage = c.Stage,
            StageText = c.Stage.ToString(),
            Deadline = c.Deadline,
            UpdatedAt = c.UpdatedAt,
            Progress = Progress(c.Deliverables),
            Overdue = IsOverdue(c),
            IsBrandOwner = c.Proposal?.Brand?.OwnerId == userId,
            IsInfluencer = c.Proposal?.InfluencerProfile?.UserId == userId
        }).ToList();
    }

    public async Task<CollaborationDetailsViewModel?> GetDetailsAsync(string userId, int id)
    {
        var c = await LoadAsync(id);
        if (c == null) return null;

        var isBrandOwner = c.Proposal?.Brand?.OwnerId == userId;
        var isInfluencer = c.Proposal?.InfluencerProfile?.UserId == userId;
        if (!isBrandOwner && !isInfluencer) return null; // 404 for outsiders

        var allApproved = c.Deliverables.All(d => d.Status == DeliverableStatus.Approved);
        var allSubmittedOrApproved = c.Deliverables.All(d => d.Status is DeliverableStatus.Submitted or DeliverableStatus.Approved);

        return new CollaborationDetailsViewModel
        {
            Id = c.Id,
            ProposalId = c.ProposalId,
            Title = c.Proposal?.Title ?? "Collaboration",
            BrandName = c.Proposal?.Brand?.Name ?? "Unknown",
            InfluencerName = c.Proposal?.InfluencerProfile?.User?.Name ?? "Unknown",
            Stage = c.Stage,
            StageText = c.Stage.ToString(),
            StartDate = c.StartDate,
            Deadline = c.Deadline,
            CompletedAt = c.CompletedAt,
            Overdue = IsOverdue(c),
            Progress = Progress(c.Deliverables),
            IsBrandOwner = isBrandOwner,
            IsInfluencer = isInfluencer,
            ConcurrencyToken = c.ConcurrencyToken,
            CanSubmitForReview = isInfluencer && c.Stage == CollaborationStage.Accepted && allSubmittedOrApproved,
            CanStartReview = isBrandOwner && c.Stage == CollaborationStage.ContentSubmitted,
            CanComplete = isBrandOwner && c.Stage == CollaborationStage.UnderReview && allApproved,
            CanAddDeliverable = isBrandOwner && c.Stage != CollaborationStage.Completed,
            Deliverables = c.Deliverables
                .OrderBy(d => d.Id)
                .Select(d => new DeliverableViewModel
                {
                    Id = d.Id,
                    Title = d.Title,
                    Description = d.Description,
                    DueDate = d.DueDate,
                    Status = d.Status,
                    StatusText = d.Status.ToString(),
                    SubmissionUrl = d.SubmissionUrl,
                    SubmissionNotes = d.SubmissionNotes,
                    SubmittedAt = d.SubmittedAt,
                    ReviewFeedback = d.ReviewFeedback,
                    ReviewedAt = d.ReviewedAt,
                    Overdue = IsDeliverableOverdue(d, c),
                    CanSubmit = isInfluencer && c.Stage != CollaborationStage.Completed &&
                                d.Status is DeliverableStatus.Pending or DeliverableStatus.RevisionRequested,
                    CanReview = isBrandOwner && c.Stage == CollaborationStage.UnderReview && d.Status == DeliverableStatus.Submitted
                }).ToList(),
            Activities = c.Activities
                .OrderBy(a => a.CreatedAt)
                .Select(a => new ActivityViewModel
                {
                    Id = a.Id,
                    UserName = a.User?.Name ?? "Unknown",
                    Text = a.Text,
                    CreatedAt = a.CreatedAt
                }).ToList()
        };
    }

    // ---- Influencer: submit a deliverable --------------------------------

    public async Task<CollaborationActionResult?> SubmitDeliverableAsync(string userId, int deliverableId, Guid expectedToken, SubmitDeliverableViewModel model)
    {
        var d = await LoadDeliverableAsync(deliverableId);
        if (d == null || d.Collaboration == null) return null;
        var c = d.Collaboration;
        if (!IsParty(c, userId)) return null;

        if (!TokenMatches(c, expectedToken)) return CollaborationActionResult.Fail(StaleTokenMessage);
        if (c.Stage == CollaborationStage.Completed) return CollaborationActionResult.Fail("This collaboration is completed.");
        if (c.Proposal?.InfluencerProfile?.UserId != userId) return CollaborationActionResult.Fail("Only the influencer can submit content.");
        if (d.Status is not (DeliverableStatus.Pending or DeliverableStatus.RevisionRequested))
            return CollaborationActionResult.Fail("This deliverable is not awaiting submission.");
        if (!IsValidHttpUrl(model.SubmissionUrl))
            return CollaborationActionResult.Fail("Submission URL must be a valid http or https link.");

        d.Status = DeliverableStatus.Submitted;
        d.SubmissionUrl = model.SubmissionUrl.Trim();
        d.SubmissionNotes = model.SubmissionNotes;
        d.SubmittedAt = DateTime.UtcNow;
        Rotate(c);
        AddActivity(c, userId, $"Submitted deliverable: {d.Title}");
        var saved = await SaveWithConcurrencyAsync();
        if (!saved) return CollaborationActionResult.Fail(StaleTokenMessage);

        await NotifyOtherAsync(c, userId, "submitted a deliverable.");
        return CollaborationActionResult.Ok(c.Id);
    }

    // ---- Influencer: submit for review -----------------------------------

    public async Task<CollaborationActionResult?> SubmitForReviewAsync(string userId, int id, Guid expectedToken)
    {
        var c = await LoadAsync(id);
        if (c == null) return null;
        if (!IsParty(c, userId)) return null;

        if (!TokenMatches(c, expectedToken)) return CollaborationActionResult.Fail(StaleTokenMessage);
        if (c.Proposal?.InfluencerProfile?.UserId != userId) return CollaborationActionResult.Fail("Only the influencer can submit for review.");
        if (c.Stage != CollaborationStage.Accepted) return CollaborationActionResult.Fail("The collaboration is not awaiting submission.");
        if (c.Deliverables.Any(d => d.Status is DeliverableStatus.Pending or DeliverableStatus.RevisionRequested))
            return CollaborationActionResult.Fail("All deliverables must be submitted before review.");

        c.Stage = CollaborationStage.ContentSubmitted;
        Rotate(c);
        AddActivity(c, userId, "Submitted for review");
        var saved = await SaveWithConcurrencyAsync();
        if (!saved) return CollaborationActionResult.Fail(StaleTokenMessage);

        await NotifyOtherAsync(c, userId, "submitted the collaboration for review.");
        return CollaborationActionResult.Ok(c.Id);
    }

    // ---- Brand owner: start review ---------------------------------------

    public async Task<CollaborationActionResult?> StartReviewAsync(string userId, int id, Guid expectedToken)
    {
        var c = await LoadAsync(id);
        if (c == null) return null;
        if (!IsParty(c, userId)) return null;

        if (!TokenMatches(c, expectedToken)) return CollaborationActionResult.Fail(StaleTokenMessage);
        if (c.Proposal?.Brand?.OwnerId != userId) return CollaborationActionResult.Fail("Only the brand owner can start the review.");
        if (c.Stage != CollaborationStage.ContentSubmitted) return CollaborationActionResult.Fail("The collaboration is not ready for review.");

        c.Stage = CollaborationStage.UnderReview;
        Rotate(c);
        AddActivity(c, userId, "Started review");
        var saved = await SaveWithConcurrencyAsync();
        if (!saved) return CollaborationActionResult.Fail(StaleTokenMessage);

        await NotifyOtherAsync(c, userId, "started the review.");
        return CollaborationActionResult.Ok(c.Id);
    }

    // ---- Brand owner: approve a deliverable ------------------------------

    public async Task<CollaborationActionResult?> ApproveDeliverableAsync(string userId, int deliverableId, Guid expectedToken)
    {
        var d = await LoadDeliverableAsync(deliverableId);
        if (d == null || d.Collaboration == null) return null;
        var c = d.Collaboration;
        if (!IsParty(c, userId)) return null;

        if (!TokenMatches(c, expectedToken)) return CollaborationActionResult.Fail(StaleTokenMessage);
        if (c.Proposal?.Brand?.OwnerId != userId) return CollaborationActionResult.Fail("Only the brand owner can review deliverables.");
        if (c.Stage != CollaborationStage.UnderReview) return CollaborationActionResult.Fail("The collaboration is not under review.");
        if (d.Status != DeliverableStatus.Submitted) return CollaborationActionResult.Fail("Only submitted deliverables can be approved.");

        d.Status = DeliverableStatus.Approved;
        d.ReviewedAt = DateTime.UtcNow;
        // If any deliverable was previously sent back, the stage returns to Accepted.
        if (c.Deliverables.Any(x => x.Status == DeliverableStatus.RevisionRequested))
            c.Stage = CollaborationStage.Accepted;
        Rotate(c);
        AddActivity(c, userId, $"Approved deliverable: {d.Title}");
        var saved = await SaveWithConcurrencyAsync();
        if (!saved) return CollaborationActionResult.Fail(StaleTokenMessage);

        await NotifyOtherAsync(c, userId, "approved a deliverable.");
        return CollaborationActionResult.Ok(c.Id);
    }

    // ---- Brand owner: request revision -----------------------------------

    public async Task<CollaborationActionResult?> RequestRevisionAsync(string userId, int deliverableId, Guid expectedToken, RequestRevisionViewModel model)
    {
        var d = await LoadDeliverableAsync(deliverableId);
        if (d == null || d.Collaboration == null) return null;
        var c = d.Collaboration;
        if (!IsParty(c, userId)) return null;

        if (!TokenMatches(c, expectedToken)) return CollaborationActionResult.Fail(StaleTokenMessage);
        if (c.Proposal?.Brand?.OwnerId != userId) return CollaborationActionResult.Fail("Only the brand owner can review deliverables.");
        if (c.Stage != CollaborationStage.UnderReview) return CollaborationActionResult.Fail("The collaboration is not under review.");
        if (d.Status != DeliverableStatus.Submitted) return CollaborationActionResult.Fail("Only submitted deliverables can be reviewed.");
        if (string.IsNullOrWhiteSpace(model.ReviewFeedback)) return CollaborationActionResult.Fail("Feedback is required when requesting a revision.");

        d.Status = DeliverableStatus.RevisionRequested;
        d.ReviewFeedback = model.ReviewFeedback.Trim();
        d.ReviewedAt = DateTime.UtcNow;
        // Return the stage to Accepted so the influencer can resubmit.
        c.Stage = CollaborationStage.Accepted;
        Rotate(c);
        AddActivity(c, userId, $"Requested revision: {d.Title}");
        var saved = await SaveWithConcurrencyAsync();
        if (!saved) return CollaborationActionResult.Fail(StaleTokenMessage);

        await NotifyOtherAsync(c, userId, "requested a revision.");
        return CollaborationActionResult.Ok(c.Id);
    }

    // ---- Brand owner: complete -------------------------------------------

    public async Task<CollaborationActionResult?> CompleteAsync(string userId, int id, Guid expectedToken)
    {
        var c = await LoadAsync(id);
        if (c == null) return null;
        if (!IsParty(c, userId)) return null;

        if (!TokenMatches(c, expectedToken)) return CollaborationActionResult.Fail(StaleTokenMessage);
        if (c.Proposal?.Brand?.OwnerId != userId) return CollaborationActionResult.Fail("Only the brand owner can complete the collaboration.");
        if (c.Stage != CollaborationStage.UnderReview) return CollaborationActionResult.Fail("The collaboration is not under review.");
        if (c.Deliverables.Any(d => d.Status != DeliverableStatus.Approved))
            return CollaborationActionResult.Fail("All deliverables must be approved before completing.");

        c.Stage = CollaborationStage.Completed;
        c.CompletedAt = DateTime.UtcNow;
        Rotate(c);
        AddActivity(c, userId, "Completed collaboration");
        var saved = await SaveWithConcurrencyAsync();
        if (!saved) return CollaborationActionResult.Fail(StaleTokenMessage);

        await NotifyOtherAsync(c, userId, "completed the collaboration.");
        return CollaborationActionResult.Ok(c.Id);
    }

    // ---- Brand owner: add a deliverable ----------------------------------

    public async Task<CollaborationActionResult?> AddDeliverableAsync(string userId, int id, Guid expectedToken, AddDeliverableViewModel model)
    {
        var c = await LoadAsync(id);
        if (c == null) return null;
        if (!IsParty(c, userId)) return null;

        if (!TokenMatches(c, expectedToken)) return CollaborationActionResult.Fail(StaleTokenMessage);
        if (c.Proposal?.Brand?.OwnerId != userId) return CollaborationActionResult.Fail("Only the brand owner can add deliverables.");
        if (c.Stage == CollaborationStage.Completed) return CollaborationActionResult.Fail("This collaboration is completed.");
        if (model.DueDate < DateTime.Today) return CollaborationActionResult.Fail("Due date cannot be before today.");

        _context.Deliverables.Add(new Deliverable
        {
            Collaboration = c,
            Title = model.Title.Trim(),
            Description = model.Description,
            DueDate = model.DueDate,
            Status = DeliverableStatus.Pending
        });
        Rotate(c);
        AddActivity(c, userId, $"Added deliverable: {model.Title.Trim()}");
        var saved = await SaveWithConcurrencyAsync();
        if (!saved) return CollaborationActionResult.Fail(StaleTokenMessage);

        await NotifyOtherAsync(c, userId, "added a deliverable.");
        return CollaborationActionResult.Ok(c.Id);
    }

    public async Task<int?> GetCollaborationIdForProposalAsync(int proposalId)
    {
        return await _context.Collaborations
            .Where(c => c.ProposalId == proposalId)
            .Select(c => (int?)c.Id)
            .FirstOrDefaultAsync();
    }

    // ---- Helpers ----------------------------------------------------------

    private async Task<Collaboration?> LoadAsync(int id)
    {
        return await _context.Collaborations
            .Include(c => c.Proposal).ThenInclude(p => p!.Brand)
            .Include(c => c.Proposal).ThenInclude(p => p!.InfluencerProfile).ThenInclude(ip => ip!.User)
            .Include(c => c.Deliverables)
            .Include(c => c.Activities).ThenInclude(a => a.User)
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    private async Task<Deliverable?> LoadDeliverableAsync(int deliverableId)
    {
        return await _context.Deliverables
            .Include(d => d.Collaboration).ThenInclude(c => c!.Proposal).ThenInclude(p => p!.Brand)
            .Include(d => d.Collaboration).ThenInclude(c => c!.Proposal).ThenInclude(p => p!.InfluencerProfile).ThenInclude(ip => ip!.User)
            .Include(d => d.Collaboration).ThenInclude(c => c!.Deliverables)
            .Include(d => d.Collaboration).ThenInclude(c => c!.Activities).ThenInclude(a => a.User)
            .FirstOrDefaultAsync(d => d.Id == deliverableId);
    }

    private static bool IsParty(Collaboration c, string userId)
        => (c.Proposal?.Brand?.OwnerId == userId) || (c.Proposal?.InfluencerProfile?.UserId == userId);

    private static bool TokenMatches(Collaboration c, Guid expectedToken) => c.ConcurrencyToken == expectedToken;

    private static void Rotate(Collaboration c)
    {
        c.UpdatedAt = DateTime.UtcNow;
        c.ConcurrencyToken = Guid.NewGuid();
    }

    private void AddActivity(Collaboration c, string userId, string text)
    {
        _context.CollaborationActivities.Add(new CollaborationActivity
        {
            Collaboration = c,
            UserId = userId,
            Text = text,
            CreatedAt = DateTime.UtcNow
        });
    }

    private async Task<bool> SaveWithConcurrencyAsync()
    {
        try
        {
            await _context.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    private async Task NotifyOtherAsync(Collaboration c, string actorUserId, string action)
    {
        var otherUserId = c.Proposal?.Brand?.OwnerId == actorUserId
            ? c.Proposal?.InfluencerProfile?.UserId
            : c.Proposal?.Brand?.OwnerId;
        if (!string.IsNullOrEmpty(otherUserId))
        {
            await _notifications.CreateAsync(otherUserId, $"{c.Proposal?.Title}: the other party {action}");
        }
    }

    private static int Progress(IEnumerable<Deliverable> deliverables)
    {
        var list = deliverables as IList<Deliverable> ?? deliverables.ToList();
        if (list.Count == 0) return 0;
        var approved = list.Count(d => d.Status == DeliverableStatus.Approved);
        return (int)Math.Round(approved * 100.0 / list.Count);
    }

    private static bool IsOverdue(Collaboration c)
        => c.Stage != CollaborationStage.Completed && c.Deadline < DateTime.UtcNow;

    private static bool IsDeliverableOverdue(Deliverable d, Collaboration c)
        => c.Stage != CollaborationStage.Completed && d.Status != DeliverableStatus.Approved && d.DueDate < DateTime.UtcNow;

    private static bool IsValidHttpUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return false;
        return Uri.TryCreate(url, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }

    /// <summary>Split on new lines, semicolons and commas; trim; drop empty; max 20; truncate to 200.</summary>
    private static IEnumerable<string> SplitDeliverables(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) yield break;

        var parts = text.Split(new[] { '\r', '\n', ';', ',' }, StringSplitOptions.RemoveEmptyEntries);
        var count = 0;
        foreach (var part in parts)
        {
            var t = part.Trim();
            if (t.Length == 0) continue;
            if (t.Length > 200) t = t.Substring(0, 200);
            yield return t;
            count++;
            if (count >= 20) yield break;
        }
    }
}
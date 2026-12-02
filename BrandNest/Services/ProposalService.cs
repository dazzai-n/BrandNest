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
/// R13 collaboration proposal &amp; negotiation workflow.
///
/// State machine (open = Pending or Negotiating):
///   Pending --counter (turn-based)--> Negotiating
///   Pending/Negotiating --accept (by the party who did NOT make the last offer)--> Accepted
///   Pending/Negotiating --reject (influencer only)--> Rejected
///   Pending/Negotiating --withdraw (brand owner only)--> Withdrawn
/// Accepted / Rejected / Withdrawn are final.
/// Counter is turn-based: only the party who did NOT make the latest offer may counter.
/// Messages are allowed for both parties while the proposal is open.
///
/// Concurrency / stale-offer protection: every transition rotates the proposal's
/// ConcurrencyToken, and each action compares the token submitted with the page
/// against the stored token; a mismatch (or a stale token on save) is reported as a
/// friendly "refresh and try again" error.
/// </summary>
public class ProposalService : IProposalService
{
    private readonly AppDbContext _context;
    private readonly INotificationService _notifications;
    private readonly ICollaborationService _collaborationService;

    public ProposalService(AppDbContext context, INotificationService notifications, ICollaborationService collaborationService)
    {
        _context = context;
        _notifications = notifications;
        _collaborationService = collaborationService;
    }

    private static bool IsOpen(ProposalStatus s) => s is ProposalStatus.Pending or ProposalStatus.Negotiating;

    // Stale-offer protection: the token the user's page was rendered with must still
    // match the stored token; otherwise the proposal changed after they loaded it.
    private const string StaleTokenMessage = "This proposal was just updated by the other party. Please refresh and try again.";
    private static bool TokenMatches(CollaborationProposal p, Guid expectedToken) => p.ConcurrencyToken == expectedToken;

    // ---- Create -----------------------------------------------------------

    public async Task<ProposalActionResult> CreateAsync(string userId, ProposalCreateViewModel model)
    {
        // Only the owner of the brand may propose for it.
        var brand = await _context.Brands.FirstOrDefaultAsync(b => b.Id == model.BrandId);
        if (brand == null || brand.OwnerId != userId)
        {
            return ProposalActionResult.Fail("You can only send proposals for your own brands.");
        }

        var influencer = await _context.InfluencerProfiles
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.Id == model.InfluencerProfileId);
        if (influencer == null || influencer.User == null)
        {
            return ProposalActionResult.Fail("The selected influencer could not be found.");
        }

        if (!influencer.IsAvailable)
        {
            return ProposalActionResult.Fail("This influencer is not available for collaborations right now.");
        }

        if (model.Budget <= 0)
        {
            return ProposalActionResult.Fail("Budget must be greater than 0.");
        }

        if (model.Deadline <= DateTime.UtcNow)
        {
            return ProposalActionResult.Fail("The deadline must be in the future.");
        }

        // Only one open proposal per brand + influencer pair.
        var hasOpen = await _context.CollaborationProposals.AnyAsync(p =>
            p.BrandId == model.BrandId &&
            p.InfluencerProfileId == model.InfluencerProfileId &&
            (p.Status == ProposalStatus.Pending || p.Status == ProposalStatus.Negotiating));
        if (hasOpen)
        {
            return ProposalActionResult.Fail("You already have an open proposal for this brand and influencer.");
        }

        var now = DateTime.UtcNow;
        var proposal = new CollaborationProposal
        {
            BrandId = model.BrandId,
            InfluencerProfileId = model.InfluencerProfileId,
            Title = model.Title.Trim(),
            Requirements = model.Requirements,
            ContentDeliverables = model.ContentDeliverables,
            Budget = model.Budget,
            Deadline = model.Deadline,
            Status = ProposalStatus.Pending,
            LastOfferBy = userId,
            CreatedAt = now,
            UpdatedAt = now,
            ConcurrencyToken = Guid.NewGuid()
        };

        _context.CollaborationProposals.Add(proposal);
        _context.ProposalNegotiationEntries.Add(new ProposalNegotiationEntry
        {
            Proposal = proposal,
            SenderUserId = userId,
            EntryType = ProposalEntryType.Created,
            Message = string.IsNullOrWhiteSpace(model.Requirements) ? model.Title.Trim() : model.Requirements,
            ProposedBudget = model.Budget,
            ProposedDeadline = model.Deadline,
            CreatedAt = now
        });

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return ProposalActionResult.Fail("The proposal was changed by someone else. Please try again.");
        }

        await _notifications.CreateAsync(influencer.UserId, $"You received a new collaboration proposal: {proposal.Title}.");
        return ProposalActionResult.Ok(proposal.Id);
    }

    // ---- List -------------------------------------------------------------

    public async Task<List<ProposalListItemViewModel>> GetMineAsync(string userId, ProposalStatus? status)
    {
        var query = _context.CollaborationProposals
            .Include(p => p.Brand)
            .Include(p => p.InfluencerProfile).ThenInclude(ip => ip!.User)
            .Include(p => p.LastOfferByUser)
            .Where(p => (p.Brand != null && p.Brand.OwnerId == userId) ||
                        (p.InfluencerProfile != null && p.InfluencerProfile.UserId == userId));

        if (status.HasValue)
        {
            query = query.Where(p => p.Status == status.Value);
        }

        var rows = await query
            .OrderByDescending(p => p.UpdatedAt)
            .ToListAsync();

        return rows.Select(p => new ProposalListItemViewModel
        {
            Id = p.Id,
            Title = p.Title,
            BrandName = p.Brand?.Name ?? "Unknown",
            InfluencerName = p.InfluencerProfile?.User?.Name ?? "Unknown",
            Status = p.Status,
            StatusText = p.Status.ToString(),
            Budget = p.Budget,
            Deadline = p.Deadline,
            LastOfferByName = p.LastOfferByUser?.Name,
            UpdatedAt = p.UpdatedAt,
            IsBrandOwner = p.Brand?.OwnerId == userId,
            IsInfluencer = p.InfluencerProfile?.UserId == userId
        }).ToList();
    }

    // ---- Details ----------------------------------------------------------

    public async Task<ProposalDetailsViewModel?> GetDetailsAsync(string userId, int id)
    {
        var proposal = await LoadAsync(id);
        if (proposal == null) return null;

        var isBrandOwner = proposal.Brand?.OwnerId == userId;
        var isInfluencer = proposal.InfluencerProfile?.UserId == userId;
        if (!isBrandOwner && !isInfluencer) return null; // 404 for outsiders

        var open = IsOpen(proposal.Status);
        var vm = new ProposalDetailsViewModel
        {
            Id = proposal.Id,
            Title = proposal.Title,
            Requirements = proposal.Requirements,
            ContentDeliverables = proposal.ContentDeliverables,
            Budget = proposal.Budget,
            Deadline = proposal.Deadline,
            Status = proposal.Status,
            StatusText = proposal.Status.ToString(),
            BrandId = proposal.BrandId,
            BrandName = proposal.Brand?.Name ?? "Unknown",
            InfluencerProfileId = proposal.InfluencerProfileId,
            InfluencerName = proposal.InfluencerProfile?.User?.Name ?? "Unknown",
            LastOfferByName = proposal.LastOfferByUser?.Name,
            CreatedAt = proposal.CreatedAt,
            UpdatedAt = proposal.UpdatedAt,
            ConcurrencyToken = proposal.ConcurrencyToken,
            CollaborationId = await _collaborationService.GetCollaborationIdForProposalAsync(proposal.Id),
            IsBrandOwner = isBrandOwner,
            IsInfluencer = isInfluencer,
            // Accept only by the party who did NOT make the latest offer.
            // Counter is turn-based too: you may only counter after the other party has responded.
            CanCounter = open && proposal.LastOfferBy != userId,
            CanMessage = open,
            CanAccept = open && proposal.LastOfferBy != userId,
            CanReject = open && isInfluencer,
            CanWithdraw = open && isBrandOwner,
            Entries = proposal.Entries
                .OrderBy(e => e.CreatedAt)
                .Select(e => new ProposalEntryViewModel
                {
                    Id = e.Id,
                    EntryTypeText = e.EntryType.ToString(),
                    SenderName = e.Sender?.Name ?? "Unknown",
                    Message = e.Message,
                    ProposedBudget = e.ProposedBudget,
                    ProposedDeadline = e.ProposedDeadline,
                    CreatedAt = e.CreatedAt,
                    IsCurrentUser = e.SenderUserId == userId
                }).ToList()
        };
        return vm;
    }

    // ---- Counter ----------------------------------------------------------

    public async Task<ProposalActionResult?> SendCounterAsync(string userId, int id, Guid expectedToken, ProposalCounterViewModel model)
    {
        var proposal = await LoadAsync(id);
        if (proposal == null) return null;
        if (!IsParty(proposal, userId)) return null;

        // Stale-offer protection: refuse if the proposal changed since the page was loaded.
        if (!TokenMatches(proposal, expectedToken))
            return ProposalActionResult.Fail(StaleTokenMessage);

        if (!IsOpen(proposal.Status))
            return ProposalActionResult.Fail("This proposal is closed and can no longer be negotiated.");

        // Turn-based: you may only counter after the other party has responded.
        if (proposal.LastOfferBy == userId)
            return ProposalActionResult.Fail("Wait for the other party to respond before sending another offer.");

        if (model.ProposedBudget.HasValue && model.ProposedBudget.Value <= 0)
            return ProposalActionResult.Fail("Proposed budget must be greater than 0.");
        if (model.ProposedDeadline.HasValue && model.ProposedDeadline.Value <= DateTime.UtcNow)
            return ProposalActionResult.Fail("Proposed deadline must be in the future.");

        // A counter-offer updates the current terms and moves to Negotiating.
        if (model.ProposedBudget.HasValue) proposal.Budget = model.ProposedBudget.Value;
        if (model.ProposedDeadline.HasValue) proposal.Deadline = model.ProposedDeadline.Value;
        proposal.Status = ProposalStatus.Negotiating;
        proposal.LastOfferBy = userId;
        proposal.UpdatedAt = DateTime.UtcNow;
        proposal.ConcurrencyToken = Guid.NewGuid();

        _context.ProposalNegotiationEntries.Add(new ProposalNegotiationEntry
        {
            Proposal = proposal,
            SenderUserId = userId,
            EntryType = ProposalEntryType.CounterOffer,
            Message = model.Message,
            ProposedBudget = model.ProposedBudget,
            ProposedDeadline = model.ProposedDeadline,
            CreatedAt = DateTime.UtcNow
        });

        var saved = await SaveWithConcurrencyAsync();
        if (!saved) return ProposalActionResult.Fail("This proposal was just updated by the other party. Please refresh and try again.");

        await NotifyOtherAsync(proposal, userId, "sent a counter-offer.");
        return ProposalActionResult.Ok(proposal.Id);
    }

    // ---- Accept -----------------------------------------------------------

    public async Task<ProposalActionResult?> AcceptAsync(string userId, int id, Guid expectedToken)
    {
        var proposal = await LoadAsync(id);
        if (proposal == null) return null;
        if (!IsParty(proposal, userId)) return null;

        // Stale-offer protection: refuse if the proposal changed since the page was loaded.
        if (!TokenMatches(proposal, expectedToken))
            return ProposalActionResult.Fail(StaleTokenMessage);

        if (!IsOpen(proposal.Status))
            return ProposalActionResult.Fail("This proposal is closed.");
        if (proposal.LastOfferBy == userId)
            return ProposalActionResult.Fail("You cannot accept your own offer. Wait for the other party to respond.");

        proposal.Status = ProposalStatus.Accepted;
        proposal.UpdatedAt = DateTime.UtcNow;
        proposal.ConcurrencyToken = Guid.NewGuid();
        _context.ProposalNegotiationEntries.Add(new ProposalNegotiationEntry
        {
            Proposal = proposal,
            SenderUserId = userId,
            EntryType = ProposalEntryType.Accept,
            Message = "Proposal accepted.",
            CreatedAt = DateTime.UtcNow
        });

        // R14: build the Collaboration (+ deliverables + activity) and add it to the SAME
        // DbContext so it is persisted atomically with the proposal's Accept below.
        await OnProposalAcceptedAsync(proposal);

        var saved = await SaveWithConcurrencyAsync();
        if (!saved) return ProposalActionResult.Fail("This proposal was just updated by the other party. Please refresh and try again.");

        await NotifyOtherAsync(proposal, userId, "accepted the proposal.");
        // Collaboration started: notify both parties (separate saves, after the atomic part).
        var brandOwnerId = proposal.Brand?.OwnerId;
        var influencerId = proposal.InfluencerProfile?.UserId;
        if (!string.IsNullOrEmpty(brandOwnerId))
            await _notifications.CreateAsync(brandOwnerId, $"Collaboration started: {proposal.Title}.");
        if (!string.IsNullOrEmpty(influencerId))
            await _notifications.CreateAsync(influencerId, $"Collaboration started: {proposal.Title}.");
        return ProposalActionResult.Ok(proposal.Id);
    }

    // ---- Reject -----------------------------------------------------------

    public async Task<ProposalActionResult?> RejectAsync(string userId, int id, Guid expectedToken)
    {
        var proposal = await LoadAsync(id);
        if (proposal == null) return null;
        if (!IsParty(proposal, userId)) return null;

        // Stale-offer protection: refuse if the proposal changed since the page was loaded.
        if (!TokenMatches(proposal, expectedToken))
            return ProposalActionResult.Fail(StaleTokenMessage);

        if (!IsOpen(proposal.Status))
            return ProposalActionResult.Fail("This proposal is closed.");
        if (proposal.InfluencerProfile?.UserId != userId)
            return ProposalActionResult.Fail("Only the influencer can reject a proposal.");

        proposal.Status = ProposalStatus.Rejected;
        proposal.UpdatedAt = DateTime.UtcNow;
        proposal.ConcurrencyToken = Guid.NewGuid();
        _context.ProposalNegotiationEntries.Add(new ProposalNegotiationEntry
        {
            Proposal = proposal,
            SenderUserId = userId,
            EntryType = ProposalEntryType.Reject,
            Message = "Proposal rejected.",
            CreatedAt = DateTime.UtcNow
        });

        var saved = await SaveWithConcurrencyAsync();
        if (!saved) return ProposalActionResult.Fail("This proposal was just updated by the other party. Please refresh and try again.");

        await NotifyOtherAsync(proposal, userId, "rejected the proposal.");
        return ProposalActionResult.Ok(proposal.Id);
    }

    // ---- Withdraw ---------------------------------------------------------

    public async Task<ProposalActionResult?> WithdrawAsync(string userId, int id, Guid expectedToken)
    {
        var proposal = await LoadAsync(id);
        if (proposal == null) return null;
        if (!IsParty(proposal, userId)) return null;

        // Stale-offer protection: refuse if the proposal changed since the page was loaded.
        if (!TokenMatches(proposal, expectedToken))
            return ProposalActionResult.Fail(StaleTokenMessage);

        if (!IsOpen(proposal.Status))
            return ProposalActionResult.Fail("This proposal is closed.");
        if (proposal.Brand?.OwnerId != userId)
            return ProposalActionResult.Fail("Only the brand owner can withdraw a proposal.");

        proposal.Status = ProposalStatus.Withdrawn;
        proposal.UpdatedAt = DateTime.UtcNow;
        proposal.ConcurrencyToken = Guid.NewGuid();
        _context.ProposalNegotiationEntries.Add(new ProposalNegotiationEntry
        {
            Proposal = proposal,
            SenderUserId = userId,
            EntryType = ProposalEntryType.Withdraw,
            Message = "Proposal withdrawn.",
            CreatedAt = DateTime.UtcNow
        });

        var saved = await SaveWithConcurrencyAsync();
        if (!saved) return ProposalActionResult.Fail("This proposal was just updated by the other party. Please refresh and try again.");

        await NotifyOtherAsync(proposal, userId, "withdrew the proposal.");
        return ProposalActionResult.Ok(proposal.Id);
    }

    // ---- Message ----------------------------------------------------------

    public async Task<ProposalActionResult?> SendMessageAsync(string userId, int id, Guid expectedToken, ProposalMessageViewModel model)
    {
        var proposal = await LoadAsync(id);
        if (proposal == null) return null;
        if (!IsParty(proposal, userId)) return null;

        // Stale-offer protection: refuse if the proposal changed since the page was loaded.
        if (!TokenMatches(proposal, expectedToken))
            return ProposalActionResult.Fail(StaleTokenMessage);

        if (!IsOpen(proposal.Status))
            return ProposalActionResult.Fail("This proposal is closed; messages are no longer accepted.");

        proposal.UpdatedAt = DateTime.UtcNow;
        proposal.ConcurrencyToken = Guid.NewGuid();
        _context.ProposalNegotiationEntries.Add(new ProposalNegotiationEntry
        {
            Proposal = proposal,
            SenderUserId = userId,
            EntryType = ProposalEntryType.Message,
            Message = model.Message,
            CreatedAt = DateTime.UtcNow
        });

        var saved = await SaveWithConcurrencyAsync();
        if (!saved) return ProposalActionResult.Fail("This proposal was just updated by the other party. Please refresh and try again.");

        await NotifyOtherAsync(proposal, userId, "sent a message.");
        return ProposalActionResult.Ok(proposal.Id);
    }

    // ---- R14 hook ---------------------------------------------------------

    public async Task OnProposalAcceptedAsync(CollaborationProposal proposal)
    {
        // R14: create the Collaboration (+ deliverables + "Collaboration started" activity).
        // Adds to the current DbContext without saving, so it is committed atomically with
        // the proposal's Accept. Idempotent (never creates a second collaboration).
        await _collaborationService.AddForAcceptanceAsync(proposal);
    }

    // ---- Helpers ----------------------------------------------------------

    private async Task<CollaborationProposal?> LoadAsync(int id)
    {
        return await _context.CollaborationProposals
            .Include(p => p.Brand)
            .Include(p => p.InfluencerProfile).ThenInclude(ip => ip!.User)
            .Include(p => p.LastOfferByUser)
            .Include(p => p.Entries).ThenInclude(e => e.Sender)
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    private static bool IsParty(CollaborationProposal p, string userId)
        => (p.Brand?.OwnerId == userId) || (p.InfluencerProfile?.UserId == userId);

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

    private async Task NotifyOtherAsync(CollaborationProposal proposal, string actorUserId, string action)
    {
        var otherUserId = proposal.Brand?.OwnerId == actorUserId
            ? proposal.InfluencerProfile?.UserId
            : proposal.Brand?.OwnerId;
        if (!string.IsNullOrEmpty(otherUserId))
        {
            await _notifications.CreateAsync(otherUserId, $"{proposal.Title}: the other party {action}");
        }
    }
}
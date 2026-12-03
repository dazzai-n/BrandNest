using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using BrandNest.Data;
using BrandNest.Models;
using BrandNest.ViewModels;

namespace BrandNest.Services;

/// <summary>R20 Complaint & Moderation service implementation.</summary>
public class ComplaintService : IComplaintService
{
    private const string StaleTokenMessage = "Please refresh and try again.";
    private readonly AppDbContext _context;
    private readonly INotificationService _notifications;
    private readonly UserManager<ApplicationUser> _userManager;

    public ComplaintService(AppDbContext context, INotificationService notifications, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _notifications = notifications;
        _userManager = userManager;
    }

    // ---- Public API ---------------------------------------------------------

    /// <inheritdoc />
    public async Task<IComplaintService.ComplaintActionResult> SubmitAsync(string reporterUserId, int brandId, ComplaintReason reason, string description)
    {
        var validation = ValidateInput(reason, description);
        if (!validation.Valid) return IComplaintService.ComplaintActionResult.Fail(validation.Error!);

        // Brand must exist
        var brand = await _context.Brands.FirstOrDefaultAsync(b => b.Id == brandId);
        if (brand == null) return IComplaintService.ComplaintActionResult.Fail("Brand not found.");

        // BrandOwner cannot report their own brand
        if (brand.OwnerId == reporterUserId) return IComplaintService.ComplaintActionResult.Fail("You cannot report your own brand.");

        // One open complaint per reporter per brand
        var hasOpen = await _context.Complaints.AnyAsync(c =>
            c.ReporterUserId == reporterUserId &&
            c.TargetId == brandId &&
            (c.Status == ComplaintStatus.Open || c.Status == ComplaintStatus.UnderInvestigation));
        if (hasOpen) return IComplaintService.ComplaintActionResult.Fail("You already have an open complaint for this brand.");

        var now = DateTime.UtcNow;
        var complaint = new Complaint
        {
            ReporterUserId = reporterUserId,
            TargetType = ComplaintTargetType.Brand,
            TargetId = brandId,
            Reason = reason,
            Description = description,
            Status = ComplaintStatus.Open,
            SubmittedAt = now,
            UpdatedAt = now,
            ConcurrencyToken = Guid.NewGuid()
        };

        _context.Complaints.Add(complaint);
        AddEvent(complaint, reporterUserId, ComplaintEventType.Submitted, null);

        await _context.SaveChangesAsync();

        // Notify all Admins
        await NotifyAdminsAsync($"New complaint submitted: {brand.Name} ({reason}).");

        return IComplaintService.ComplaintActionResult.Success(complaint.Id, complaint.ConcurrencyToken);
    }

    /// <inheritdoc />
    public async Task<IComplaintService.ComplaintActionResult> StartInvestigationAsync(string adminUserId, int complaintId, Guid expectedToken, string? note)
    {
        var complaint = await LoadAsync(complaintId);
        if (complaint == null) return IComplaintService.ComplaintActionResult.Fail("Complaint not found.");

        if (!TokenMatches(complaint, expectedToken)) return IComplaintService.ComplaintActionResult.Fail(StaleTokenMessage);
        if (complaint.Status != ComplaintStatus.Open) return IComplaintService.ComplaintActionResult.Fail("Only open complaints can be investigated.");

        complaint.Status = ComplaintStatus.UnderInvestigation;
        complaint.UpdatedAt = DateTime.UtcNow;
        complaint.ConcurrencyToken = Guid.NewGuid();

        AddEvent(complaint, adminUserId, ComplaintEventType.InvestigationStarted, note);
        await _context.SaveChangesAsync();

        // Notify reporter
        await _notifications.CreateAsync(complaint.ReporterUserId, $"Your complaint about {complaint.Brand?.Name} is now under investigation.");

        return IComplaintService.ComplaintActionResult.Success(complaint.Id, complaint.ConcurrencyToken);
    }

    /// <inheritdoc />
    public async Task<IComplaintService.ComplaintActionResult> ResolveAsync(string adminUserId, int complaintId, Guid expectedToken, string note, ComplaintAction actionTaken)
    {
        var complaint = await LoadAsync(complaintId);
        if (complaint == null) return IComplaintService.ComplaintActionResult.Fail("Complaint not found.");

        if (!TokenMatches(complaint, expectedToken)) return IComplaintService.ComplaintActionResult.Fail(StaleTokenMessage);
        if (complaint.Status == ComplaintStatus.Resolved || complaint.Status == ComplaintStatus.Dismissed)
            return IComplaintService.ComplaintActionResult.Fail("This complaint has already been finalized.");

        if (string.IsNullOrWhiteSpace(note)) return IComplaintService.ComplaintActionResult.Fail("A note is required when resolving.");

        // BrandVerificationRevoked is only valid for verified brands
        if (actionTaken == ComplaintAction.BrandVerificationRevoked && complaint.Brand != null && !complaint.Brand.IsVerified)
        {
            return IComplaintService.ComplaintActionResult.Fail("This brand is not verified; verification cannot be revoked.");
        }

        // All validation passed - now mutate
        complaint.Status = ComplaintStatus.Resolved;
        complaint.ActionTaken = actionTaken;
        complaint.AdminNote = note;
        complaint.HandledByUserId = adminUserId;
        complaint.HandledAt = DateTime.UtcNow;
        complaint.UpdatedAt = DateTime.UtcNow;
        complaint.ConcurrencyToken = Guid.NewGuid();

        AddEvent(complaint, adminUserId, ComplaintEventType.Resolved, note);

        // If revoked, also set Brand.IsVerified = false in the SAME transaction
        if (actionTaken == ComplaintAction.BrandVerificationRevoked && complaint.Brand != null)
        {
            complaint.Brand.IsVerified = false;
        }

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return IComplaintService.ComplaintActionResult.Fail(StaleTokenMessage);
        }

        // Notifications only after successful save
        await _notifications.CreateAsync(complaint.ReporterUserId,
            $"Your complaint about {complaint.Brand?.Name} has been resolved. {ActionText(actionTaken)}");

        if (actionTaken == ComplaintAction.BrandOwnerWarned || actionTaken == ComplaintAction.BrandVerificationRevoked)
        {
            if (complaint.Brand != null)
            {
                await _notifications.CreateAsync(complaint.Brand.OwnerId,
                    $"A complaint about your brand '{complaint.Brand.Name}' has been resolved. {ActionText(actionTaken)}");
            }
        }

        return IComplaintService.ComplaintActionResult.Success(complaint.Id, complaint.ConcurrencyToken);
    }

    /// <inheritdoc />
    public async Task<IComplaintService.ComplaintActionResult> DismissAsync(string adminUserId, int complaintId, Guid expectedToken, string note)
    {
        var complaint = await LoadAsync(complaintId);
        if (complaint == null) return IComplaintService.ComplaintActionResult.Fail("Complaint not found.");

        if (!TokenMatches(complaint, expectedToken)) return IComplaintService.ComplaintActionResult.Fail(StaleTokenMessage);
        if (complaint.Status == ComplaintStatus.Resolved || complaint.Status == ComplaintStatus.Dismissed)
            return IComplaintService.ComplaintActionResult.Fail("This complaint has already been finalized.");

        if (string.IsNullOrWhiteSpace(note)) return IComplaintService.ComplaintActionResult.Fail("A note is required when dismissing.");

        complaint.Status = ComplaintStatus.Dismissed;
        complaint.AdminNote = note;
        complaint.HandledByUserId = adminUserId;
        complaint.HandledAt = DateTime.UtcNow;
        complaint.UpdatedAt = DateTime.UtcNow;
        complaint.ConcurrencyToken = Guid.NewGuid();

        AddEvent(complaint, adminUserId, ComplaintEventType.Dismissed, note);
        await _context.SaveChangesAsync();

        // Notify reporter
        await _notifications.CreateAsync(complaint.ReporterUserId, $"Your complaint about {complaint.Brand?.Name} has been dismissed.");

        return IComplaintService.ComplaintActionResult.Success(complaint.Id, complaint.ConcurrencyToken);
    }

    /// <inheritdoc />
    public async Task<List<ComplaintListItemViewModel>> GetMineAsync(string reporterUserId, ComplaintStatus? status)
    {
        var query = _context.Complaints
            .Include(c => c.Brand)
            .Where(c => c.ReporterUserId == reporterUserId);

        if (status.HasValue) query = query.Where(c => c.Status == status.Value);

        var rows = await query.OrderByDescending(c => c.SubmittedAt).ToListAsync();

        return rows.Select(c => new ComplaintListItemViewModel
        {
            Id = c.Id,
            BrandName = c.Brand?.Name ?? "Unknown",
            Reason = c.Reason,
            ReasonText = c.Reason.ToString(),
            Status = c.Status,
            StatusText = c.Status.ToString(),
            SubmittedAt = c.SubmittedAt,
            HandledAt = c.HandledAt
        }).ToList();
    }

    /// <inheritdoc />
    public async Task<(List<ComplaintQueueItemViewModel> Items, int TotalCount)> GetQueueAsync(ComplaintStatus? status, int page, int pageSize)
    {
        var query = _context.Complaints
            .Include(c => c.Brand)
            .Include(c => c.Reporter)
            .AsQueryable();

        if (status.HasValue) query = query.Where(c => c.Status == status.Value);

        // Open and UnderInvestigation first, then by submission date desc
        query = query.OrderBy(c => c.Status == ComplaintStatus.Open ? 0 : c.Status == ComplaintStatus.UnderInvestigation ? 1 : 2)
                     .ThenByDescending(c => c.SubmittedAt);

        var total = await query.CountAsync();
        var rows = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        var items = rows.Select(c => new ComplaintQueueItemViewModel
        {
            Id = c.Id,
            ReporterName = c.Reporter?.Name ?? "Unknown",
            BrandName = c.Brand?.Name ?? "Unknown",
            Reason = c.Reason,
            ReasonText = c.Reason.ToString(),
            Status = c.Status,
            StatusText = c.Status.ToString(),
            SubmittedAt = c.SubmittedAt
        }).ToList();

        return (items, total);
    }

    /// <inheritdoc />
    public async Task<int> GetOpenCountAsync()
    {
        return await _context.Complaints.CountAsync(c => c.Status == ComplaintStatus.Open || c.Status == ComplaintStatus.UnderInvestigation);
    }

    /// <inheritdoc />
    public async Task<ComplaintDetailsViewModel?> GetDetailsAsync(string userId, bool isAdmin, int complaintId)
    {
        var complaint = await _context.Complaints
            .Include(c => c.Brand)
            .Include(c => c.Reporter)
            .Include(c => c.HandledByUser)
            .Include(c => c.Events)
                .ThenInclude(e => e.Actor)
            .FirstOrDefaultAsync(c => c.Id == complaintId);

        if (complaint == null) return null;

        // Visibility: Admin sees all; reporter sees own; brand owner and others get null (404)
        if (!isAdmin && complaint.ReporterUserId != userId) return null;

        var events = complaint.Events
            .OrderBy(e => e.CreatedAt)
            .Select(e => new ComplaintEventViewModel
            {
                Id = e.Id,
                ActorName = e.Actor?.Name ?? "Unknown",
                EventType = e.EventType,
                EventTypeText = e.EventType.ToString(),
                Note = e.Note,
                CreatedAt = e.CreatedAt
            }).ToList();

        return new ComplaintDetailsViewModel
        {
            Id = complaint.Id,
            BrandId = complaint.TargetId,
            BrandName = complaint.Brand?.Name ?? "Unknown",
            ReporterName = complaint.Reporter?.Name ?? "Unknown",
            Reason = complaint.Reason,
            ReasonText = complaint.Reason.ToString(),
            Description = complaint.Description,
            Status = complaint.Status,
            StatusText = complaint.Status.ToString(),
            ActionTaken = complaint.ActionTaken,
            ActionTakenText = complaint.ActionTaken.ToString(),
            AdminNote = complaint.AdminNote,
            SubmittedAt = complaint.SubmittedAt,
            HandledAt = complaint.HandledAt,
            HandledByName = complaint.HandledByUser?.Name,
            ConcurrencyToken = complaint.ConcurrencyToken,
            IsReporter = complaint.ReporterUserId == userId,
            IsAdmin = isAdmin,
            Events = events,
            CanStartInvestigation = isAdmin && complaint.Status == ComplaintStatus.Open,
            CanResolve = isAdmin && (complaint.Status == ComplaintStatus.Open || complaint.Status == ComplaintStatus.UnderInvestigation),
            CanDismiss = isAdmin && (complaint.Status == ComplaintStatus.Open || complaint.Status == ComplaintStatus.UnderInvestigation)
        };
    }

    /// <inheritdoc />
    public async Task<List<ComplaintSelectBrandViewModel>> GetReportableBrandsAsync(string userId)
    {
        var brands = await _context.Brands
            .Where(b => b.OwnerId != userId)
            .OrderBy(b => b.Name)
            .ToListAsync();

        return brands.Select(b => new ComplaintSelectBrandViewModel
        {
            Id = b.Id,
            Name = b.Name,
            IsVerified = b.IsVerified
        }).ToList();
    }

    /// <inheritdoc />
    public (bool Valid, string? Error) ValidateInput(ComplaintReason reason, string description)
    {
        if (!Enum.IsDefined(typeof(ComplaintReason), reason)) return (false, "Invalid reason.");
        if (string.IsNullOrWhiteSpace(description) || description.Trim().Length < 20) return (false, "Description must be at least 20 characters.");
        return (true, null);
    }

    // ---- Helpers ------------------------------------------------------------

    private static bool TokenMatches(Complaint complaint, Guid expectedToken) => complaint.ConcurrencyToken == expectedToken;

    private static string ActionText(ComplaintAction action) => action switch
    {
        ComplaintAction.BrandOwnerWarned => "The brand owner was warned.",
        ComplaintAction.BrandVerificationRevoked => "Verification was revoked.",
        _ => "No further action was needed."
    };

    private async Task<Complaint?> LoadAsync(int id)
    {
        return await _context.Complaints
            .Include(c => c.Brand)
            .Include(c => c.Reporter)
            .Include(c => c.Events)
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    private static void AddEvent(Complaint complaint, string actorUserId, ComplaintEventType eventType, string? note)
    {
        complaint.Events.Add(new ComplaintEvent
        {
            Complaint = complaint,
            ActorUserId = actorUserId,
            EventType = eventType,
            Note = note,
            CreatedAt = DateTime.UtcNow
        });
    }

    private async Task NotifyAdminsAsync(string message)
    {
        var adminIds = await _userManager.GetUsersInRoleAsync("Admin");
        foreach (var admin in adminIds)
        {
            await _notifications.CreateAsync(admin.Id, message);
        }
    }
}
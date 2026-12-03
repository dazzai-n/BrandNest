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
/// R19 verification implementation. See <see cref="IVerificationService"/> for the rules.
/// </summary>
public class VerificationService : IVerificationService
{
    private readonly AppDbContext _context;
    private readonly INotificationService _notifications;

    private const string StaleTokenMessage = "Please refresh and try again.";

    public VerificationService(AppDbContext context, INotificationService notifications)
    {
        _context = context;
        _notifications = notifications;
    }

    // ---- BrandOwner: submit ----------------------------------------------

    public async Task<VerificationActionResult?> SubmitAsync(
        string userId, int brandId, string businessName, string? registrationNumber,
        string documentsDescription, string? documentLinks)
    {
        var brand = await _context.Brands.FirstOrDefaultAsync(b => b.Id == brandId);
        if (brand == null) return VerificationActionResult.Fail("Brand not found.");
        if (brand.OwnerId != userId) return VerificationActionResult.Fail("You do not own this brand.");
        if (brand.IsVerified) return VerificationActionResult.Fail("This brand is already verified.");

        var hasOpen = await _context.VerificationRequests.AnyAsync(r =>
            r.BrandId == brandId &&
            (r.Status == VerificationStatus.Pending || r.Status == VerificationStatus.NeedsMoreInfo));
        if (hasOpen) return VerificationActionResult.Fail("An open verification request already exists for this brand.");

        var validation = ValidateInput(businessName, documentsDescription, documentLinks, out var error);
        if (!validation) return VerificationActionResult.Fail(error!);

        var now = DateTime.UtcNow;
        var request = new VerificationRequest
        {
            BrandId = brandId,
            SubmittedByUserId = userId,
            BusinessName = businessName.Trim(),
            RegistrationNumber = string.IsNullOrWhiteSpace(registrationNumber) ? null : registrationNumber.Trim(),
            DocumentsDescription = documentsDescription.Trim(),
            DocumentLinks = NormalizeLinks(documentLinks),
            Status = VerificationStatus.Pending,
            SubmittedAt = now,
            UpdatedAt = now,
            ConcurrencyToken = Guid.NewGuid()
        };
        _context.VerificationRequests.Add(request);
        AddEvent(request, userId, VerificationEventType.Submitted, null);

        await _context.SaveChangesAsync();
        await NotifyAdminsAsync($"New verification request: {brand.Name}.");
        return VerificationActionResult.Ok(request.Id);
    }

    // ---- BrandOwner: resubmit --------------------------------------------

    public async Task<VerificationActionResult?> ResubmitAsync(
        string userId, int requestId, Guid expectedToken, string documentsDescription, string? documentLinks)
    {
        var request = await LoadAsync(requestId);
        if (request == null) return null;
        if (request.SubmittedByUserId != userId) return null; // 404 for non-owners

        if (!TokenMatches(request, expectedToken)) return VerificationActionResult.Fail(StaleTokenMessage);
        if (request.Status != VerificationStatus.NeedsMoreInfo)
            return VerificationActionResult.Fail("Only requests that need more information can be resubmitted.");

        var validation = ValidateInput(request.BusinessName, documentsDescription, documentLinks, out var error);
        if (!validation) return VerificationActionResult.Fail(error!);

        request.DocumentsDescription = documentsDescription.Trim();
        request.DocumentLinks = NormalizeLinks(documentLinks);
        request.Status = VerificationStatus.Pending;
        Rotate(request);
        AddEvent(request, userId, VerificationEventType.Resubmitted, null);

        var saved = await SaveWithConcurrencyAsync();
        if (!saved) return VerificationActionResult.Fail(StaleTokenMessage);

        await NotifyAdminsAsync($"Verification request resubmitted: {request.Brand?.Name}.");
        return VerificationActionResult.Ok(request.Id);
    }

    // ---- Queries ----------------------------------------------------------

    public async Task<List<VerificationListItemViewModel>> GetMineAsync(string userId, VerificationStatus? status)
    {
        var query = _context.VerificationRequests
            .Include(r => r.Brand)
            .Where(r => r.SubmittedByUserId == userId);
        if (status.HasValue) query = query.Where(r => r.Status == status.Value);

        var rows = await query.OrderByDescending(r => r.SubmittedAt).ToListAsync();
        return rows.Select(r => new VerificationListItemViewModel
        {
            Id = r.Id,
            BrandName = r.Brand?.Name ?? "Unknown",
            BusinessName = r.BusinessName,
            Status = r.Status,
            StatusText = r.Status.ToString(),
            SubmittedAt = r.SubmittedAt,
            ReviewedAt = r.ReviewedAt
        }).ToList();
    }

    public async Task<List<VerificationQueueItemViewModel>> GetQueueAsync(VerificationStatus? status, int page, int pageSize)
    {
        var query = _context.VerificationRequests
            .Include(r => r.Brand).ThenInclude(b => b!.Owner)
            .AsQueryable();
        if (status.HasValue) query = query.Where(r => r.Status == status.Value);

        // Pending first, then newest first.
        query = query.OrderByDescending(r => r.Status == VerificationStatus.Pending)
                     .ThenByDescending(r => r.SubmittedAt);

        var rows = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return rows.Select(r => new VerificationQueueItemViewModel
        {
            Id = r.Id,
            BrandName = r.Brand?.Name ?? "Unknown",
            OwnerName = r.Brand?.Owner?.Name ?? "Unknown",
            BusinessName = r.BusinessName,
            Status = r.Status,
            StatusText = r.Status.ToString(),
            SubmittedAt = r.SubmittedAt
        }).ToList();
    }

    public async Task<int> GetPendingCountAsync()
    {
        return await _context.VerificationRequests.CountAsync(r => r.Status == VerificationStatus.Pending);
    }

    public async Task<VerificationDetailsViewModel?> GetDetailsAsync(string userId, int id)
    {
        var request = await LoadAsync(id);
        if (request == null) return null;

        var isOwner = request.SubmittedByUserId == userId;
        var isAdmin = await IsAdminAsync(userId);
        if (!isOwner && !isAdmin) return null; // 404 for outsiders

        var pending = request.Status == VerificationStatus.Pending;
        return new VerificationDetailsViewModel
        {
            Id = request.Id,
            BrandId = request.BrandId,
            BrandName = request.Brand?.Name ?? "Unknown",
            BusinessName = request.BusinessName,
            RegistrationNumber = request.RegistrationNumber,
            DocumentsDescription = request.DocumentsDescription,
            DocumentLinks = request.DocumentLinks,
            Status = request.Status,
            StatusText = request.Status.ToString(),
            AdminNote = request.AdminNote,
            SubmittedAt = request.SubmittedAt,
            ReviewedAt = request.ReviewedAt,
            ConcurrencyToken = request.ConcurrencyToken,
            IsAdmin = isAdmin,
            IsOwner = isOwner,
            CanResubmit = isOwner && request.Status == VerificationStatus.NeedsMoreInfo,
            CanApprove = isAdmin && pending,
            CanReject = isAdmin && pending,
            CanRequestInfo = isAdmin && pending,
            Events = request.Events
                .OrderBy(e => e.CreatedAt)
                .Select(e => new VerificationEventViewModel
                {
                    Id = e.Id,
                    ActorName = e.Actor?.Name ?? "Unknown",
                    EventType = e.EventType,
                    EventTypeText = e.EventType.ToString(),
                    Note = e.Note,
                    CreatedAt = e.CreatedAt
                }).ToList()
        };
    }

    // ---- Admin decisions --------------------------------------------------

    public async Task<VerificationActionResult?> ApproveAsync(string adminUserId, int id, Guid expectedToken)
    {
        var request = await LoadAsync(id);
        if (request == null) return null;

        if (!TokenMatches(request, expectedToken)) return VerificationActionResult.Fail(StaleTokenMessage);
        if (request.Status != VerificationStatus.Pending)
            return VerificationActionResult.Fail("Only pending requests can be approved.");

        request.Status = VerificationStatus.Approved;
        request.ReviewedByUserId = adminUserId;
        request.ReviewedAt = DateTime.UtcNow;
        request.AdminNote = null;
        Rotate(request);
        AddEvent(request, adminUserId, VerificationEventType.Approved, null);

        // Approving verifies the brand in the SAME SaveChanges (atomic).
        if (request.Brand != null) request.Brand.IsVerified = true;

        var saved = await SaveWithConcurrencyAsync();
        if (!saved) return VerificationActionResult.Fail(StaleTokenMessage);

        await NotifyOwnerAsync(request, "Your verification request was approved.");
        return VerificationActionResult.Ok(request.Id);
    }

    public async Task<VerificationActionResult?> RejectAsync(string adminUserId, int id, Guid expectedToken, string reason)
    {
        var request = await LoadAsync(id);
        if (request == null) return null;

        if (!TokenMatches(request, expectedToken)) return VerificationActionResult.Fail(StaleTokenMessage);
        if (request.Status != VerificationStatus.Pending)
            return VerificationActionResult.Fail("Only pending requests can be rejected.");
        if (string.IsNullOrWhiteSpace(reason)) return VerificationActionResult.Fail("A reason is required when rejecting.");

        request.Status = VerificationStatus.Rejected;
        request.ReviewedByUserId = adminUserId;
        request.ReviewedAt = DateTime.UtcNow;
        request.AdminNote = reason.Trim();
        Rotate(request);
        AddEvent(request, adminUserId, VerificationEventType.Rejected, reason.Trim());

        var saved = await SaveWithConcurrencyAsync();
        if (!saved) return VerificationActionResult.Fail(StaleTokenMessage);

        await NotifyOwnerAsync(request, "Your verification request was rejected.");
        return VerificationActionResult.Ok(request.Id);
    }

    public async Task<VerificationActionResult?> RequestInfoAsync(string adminUserId, int id, Guid expectedToken, string note)
    {
        var request = await LoadAsync(id);
        if (request == null) return null;

        if (!TokenMatches(request, expectedToken)) return VerificationActionResult.Fail(StaleTokenMessage);
        if (request.Status != VerificationStatus.Pending)
            return VerificationActionResult.Fail("Only pending requests can be updated.");
        if (string.IsNullOrWhiteSpace(note)) return VerificationActionResult.Fail("A note is required when requesting more information.");

        request.Status = VerificationStatus.NeedsMoreInfo;
        request.ReviewedByUserId = adminUserId;
        request.ReviewedAt = DateTime.UtcNow;
        request.AdminNote = note.Trim();
        Rotate(request);
        AddEvent(request, adminUserId, VerificationEventType.MoreInfoRequested, note.Trim());

        var saved = await SaveWithConcurrencyAsync();
        if (!saved) return VerificationActionResult.Fail(StaleTokenMessage);

        await NotifyOwnerAsync(request, "More information was requested for your verification.");
        return VerificationActionResult.Ok(request.Id);
    }

    // ---- Helpers ----------------------------------------------------------

    public async Task<List<VerificationSelectBrandViewModel>> GetAvailableBrandsAsync(string userId)
    {
        var openBrandIds = await _context.VerificationRequests
            .Where(r => r.Status == VerificationStatus.Pending || r.Status == VerificationStatus.NeedsMoreInfo)
            .Select(r => r.BrandId)
            .ToListAsync();

        var brands = await _context.Brands
            .Where(b => b.OwnerId == userId && !b.IsVerified && !openBrandIds.Contains(b.Id))
            .OrderBy(b => b.Name)
            .ToListAsync();

        return brands.Select(b => new VerificationSelectBrandViewModel { Id = b.Id, Name = b.Name }).ToList();
    }

    public async Task<bool> CanSubmitForBrandAsync(string userId, int brandId)
    {
        var brand = await _context.Brands.FirstOrDefaultAsync(b => b.Id == brandId);
        if (brand == null || brand.OwnerId != userId || brand.IsVerified) return false;
        return !await _context.VerificationRequests.AnyAsync(r =>
            r.BrandId == brandId &&
            (r.Status == VerificationStatus.Pending || r.Status == VerificationStatus.NeedsMoreInfo));
    }

    private async Task<VerificationRequest?> LoadAsync(int id)
    {
        return await _context.VerificationRequests
            .Include(r => r.Brand)
            .Include(r => r.SubmittedByUser)
            .Include(r => r.ReviewedByUser)
            .Include(r => r.Events).ThenInclude(e => e.Actor)
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    private async Task<bool> IsAdminAsync(string userId)
    {
        return await _context.Users.AnyAsync(u => u.Id == userId && u.Role == UserRole.Admin);
    }

    private static bool TokenMatches(VerificationRequest r, Guid expectedToken) => r.ConcurrencyToken == expectedToken;

    private static void Rotate(VerificationRequest r)
    {
        r.UpdatedAt = DateTime.UtcNow;
        r.ConcurrencyToken = Guid.NewGuid();
    }

    private void AddEvent(VerificationRequest request, string actorUserId, VerificationEventType type, string? note)
    {
        _context.VerificationEvents.Add(new VerificationEvent
        {
            Request = request,
            ActorUserId = actorUserId,
            EventType = type,
            Note = note,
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

    private async Task NotifyAdminsAsync(string message)
    {
        var adminIds = await _context.Users
            .Where(u => u.Role == UserRole.Admin)
            .Select(u => u.Id)
            .ToListAsync();
        foreach (var id in adminIds)
        {
            await _notifications.CreateAsync(id, message);
        }
    }

    private async Task NotifyOwnerAsync(VerificationRequest request, string message)
    {
        if (!string.IsNullOrEmpty(request.SubmittedByUserId))
        {
            await _notifications.CreateAsync(request.SubmittedByUserId, message);
        }
    }

    /// <summary>BusinessName required; description required and &gt;= 20 chars; links optional, max 5, each absolute http/https.</summary>
    private static bool ValidateInput(string businessName, string documentsDescription, string? documentLinks, out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(businessName)) { error = "Business name is required."; return false; }
        if (string.IsNullOrWhiteSpace(documentsDescription) || documentsDescription.Trim().Length < 20)
        { error = "Description must be at least 20 characters."; return false; }

        var links = SplitLinks(documentLinks);
        if (links.Count > 5) { error = "At most 5 links are allowed."; return false; }
        foreach (var link in links)
        {
            if (!IsHttpUrl(link)) { error = $"Invalid link (must be http or https): {link}"; return false; }
        }
        return true;
    }

    private static List<string> SplitLinks(string? text)
    {
        var result = new List<string>();
        if (string.IsNullOrWhiteSpace(text)) return result;
        foreach (var line in text.Split('\n'))
        {
            var t = line.Trim();
            if (t.Length > 0) result.Add(t);
        }
        return result;
    }

    private static string? NormalizeLinks(string? text)
    {
        var links = SplitLinks(text);
        return links.Count == 0 ? null : string.Join("\n", links);
    }

    private static bool IsHttpUrl(string url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }
}
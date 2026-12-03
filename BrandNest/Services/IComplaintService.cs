using BrandNest.ViewModels;

namespace BrandNest.Services;

/// <summary>Service for managing brand complaints and moderation.</summary>
public interface IComplaintService
{
    /// <summary>Result of a complaint action.</summary>
    public class ComplaintActionResult
    {
        public bool Ok { get; init; }
        public string? ErrorMessage { get; init; }
        public int? ComplaintId { get; init; }
        public Guid? ConcurrencyToken { get; init; }

        public static ComplaintActionResult Success(int complaintId, Guid concurrencyToken) => new() { Ok = true, ComplaintId = complaintId, ConcurrencyToken = concurrencyToken };
        public static ComplaintActionResult Fail(string error) => new() { Ok = false, ErrorMessage = error };
    }

    /// <summary>Submit a new complaint (non-admin roles only).</summary>
    Task<ComplaintActionResult> SubmitAsync(string reporterUserId, int brandId, BrandNest.Models.ComplaintReason reason, string description);

    /// <summary>Admin starts investigation (only from Open).</summary>
    Task<ComplaintActionResult> StartInvestigationAsync(string adminUserId, int complaintId, Guid expectedToken, string? note);

    /// <summary>Admin resolves a complaint (from Open or UnderInvestigation; note required).</summary>
    Task<ComplaintActionResult> ResolveAsync(string adminUserId, int complaintId, Guid expectedToken, string note, BrandNest.Models.ComplaintAction actionTaken);

    /// <summary>Admin dismisses a complaint (from Open or UnderInvestigation; note required).</summary>
    Task<ComplaintActionResult> DismissAsync(string adminUserId, int complaintId, Guid expectedToken, string note);

    /// <summary>Reporter's own complaints (with optional status filter).</summary>
    Task<List<ComplaintListItemViewModel>> GetMineAsync(string reporterUserId, BrandNest.Models.ComplaintStatus? status);

    /// <summary>Admin queue with paging and status filter (open/investigating first).</summary>
    Task<(List<ComplaintQueueItemViewModel> Items, int TotalCount)> GetQueueAsync(BrandNest.Models.ComplaintStatus? status, int page, int pageSize);

    /// <summary>Count of open + under investigation complaints for admin badge.</summary>
    Task<int> GetOpenCountAsync();

    /// <summary>Full details for a complaint (null = 404). Includes history and Can* flags for current user.</summary>
    Task<ComplaintDetailsViewModel?> GetDetailsAsync(string userId, bool isAdmin, int complaintId);

    /// <summary>Brands the user can report (all except their own).</summary>
    Task<List<ComplaintSelectBrandViewModel>> GetReportableBrandsAsync(string userId);

    /// <summary>Validate submit input (reason required, description >= 20).</summary>
    (bool Valid, string? Error) ValidateInput(BrandNest.Models.ComplaintReason reason, string description);
}
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BrandNest.Models;
using BrandNest.ViewModels;

namespace BrandNest.Services;

/// <summary>
/// R19 brand verification. All business rules live here (not in the controller):
/// ownership, open-request checks, validation, the admin decision transitions,
/// concurrency tokens, notifications and the append-only history.
/// </summary>
public interface IVerificationService
{
    /// <summary>BrandOwner submits a request for a brand they own. Returns null only if the brand is missing.</summary>
    Task<VerificationActionResult?> SubmitAsync(
        string userId, int brandId, string businessName, string? registrationNumber,
        string documentsDescription, string? documentLinks);

    /// <summary>BrandOwner resubmits a NeedsMoreInfo request. Returns null if the request is missing or not theirs.</summary>
    Task<VerificationActionResult?> ResubmitAsync(
        string userId, int requestId, Guid expectedToken, string documentsDescription, string? documentLinks);

    Task<List<VerificationListItemViewModel>> GetMineAsync(string userId, VerificationStatus? status);

    Task<List<VerificationQueueItemViewModel>> GetQueueAsync(VerificationStatus? status, int page, int pageSize);

    Task<int> GetPendingCountAsync();

    /// <summary>Returns null when the request is missing or not visible to the user (404).</summary>
    Task<VerificationDetailsViewModel?> GetDetailsAsync(string userId, int id);

    Task<VerificationActionResult?> ApproveAsync(string adminUserId, int id, Guid expectedToken);
    Task<VerificationActionResult?> RejectAsync(string adminUserId, int id, Guid expectedToken, string reason);
    Task<VerificationActionResult?> RequestInfoAsync(string adminUserId, int id, Guid expectedToken, string note);

    /// <summary>The owner's unverified brands that have no open request (for the submit dropdown).</summary>
    Task<List<VerificationSelectBrandViewModel>> GetAvailableBrandsAsync(string userId);

    /// <summary>True when the brand can be targeted by a new request (unverified, no open request).</summary>
    Task<bool> CanSubmitForBrandAsync(string userId, int brandId);
}

/// <summary>Outcome of a verification action.</summary>
public class VerificationActionResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public int RequestId { get; set; }

    public static VerificationActionResult Ok(int requestId) => new() { Success = true, RequestId = requestId };
    public static VerificationActionResult Fail(string message) => new() { Success = false, ErrorMessage = message };
}
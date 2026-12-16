using BrandNest.ViewModels;

namespace BrandNest.Services;

/// <summary>R5: brand events and announcements (scheduling, timeline, calendar).</summary>
public interface IEventService
{
    /// <summary>Result of an event action.</summary>
    public class EventActionResult
    {
        public bool Ok { get; init; }
        public bool NotFound { get; init; }
        public string? ErrorMessage { get; init; }
        public int? EventId { get; init; }
        public int? BrandId { get; init; }

        public static EventActionResult Success(int eventId, int brandId) => new() { Ok = true, EventId = eventId, BrandId = brandId };
        public static EventActionResult Fail(string error, int? eventId = null) => new() { Ok = false, ErrorMessage = error, EventId = eventId };
        /// <summary>Missing or not owned: the controller answers 404 without saying which.</summary>
        public static EventActionResult Missing() => new() { Ok = false, NotFound = true };
    }

    // ---- Owner -------------------------------------------------------------------

    Task<EventManageViewModel?> GetManageAsync(string ownerUserId, int brandId);
    Task<EventFormViewModel?> GetCreateFormAsync(string ownerUserId, int brandId);
    Task<EventFormViewModel?> GetEditFormAsync(string ownerUserId, int eventId);
    Task<EventActionResult> CreateAsync(string ownerUserId, EventFormViewModel model);

    /// <summary>Edits an event that is not cancelled.</summary>
    Task<EventActionResult> UpdateAsync(string ownerUserId, EventFormViewModel model);

    /// <summary>Marks the event cancelled (it stays visible with a badge). Final.</summary>
    Task<EventActionResult> CancelAsync(string ownerUserId, int eventId);

    Task<EventActionResult> DeleteAsync(string ownerUserId, int eventId);

    // ---- Public -------------------------------------------------------------------

    /// <summary>One event, or null. Scheduled (unpublished) events are only returned to the owner.</summary>
    Task<EventDetailsViewModel?> GetDetailsAsync(int eventId, string? userId);

    /// <summary>The brand page timeline: published upcoming events by month, then recent past events.</summary>
    Task<BrandEventsViewModel> GetBrandTimelineAsync(int brandId);

    /// <summary>Month grid of published events for one brand (brandId) or all brands (null). Null when brandId does not exist.</summary>
    Task<EventCalendarViewModel?> BuildMonthAsync(int year, int month, int? brandId);

    /// <summary>Published upcoming events across brands.</summary>
    Task<EventBrowseViewModel> BrowseAsync(EventBrowseFilterViewModel filter, int pageSize = 15);
}

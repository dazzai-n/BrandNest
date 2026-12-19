using System.ComponentModel.DataAnnotations;
using BrandNest.Models;

namespace BrandNest.ViewModels;

/// <summary>R5: create/edit form for an event or announcement (owner only).</summary>
public class EventFormViewModel
{
    /// <summary>0 when creating.</summary>
    public int Id { get; set; }
    public int BrandId { get; set; }
    public string BrandName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Title is required.")]
    [StringLength(150, MinimumLength = 3, ErrorMessage = "Title must be 3-150 characters.")]
    public string Title { get; set; } = string.Empty;

    [Required]
    public EventType Type { get; set; } = EventType.Announcement;

    [StringLength(2000)]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Start date and time are required.")]
    [Display(Name = "Starts")]
    public DateTime StartDate { get; set; } = DateTime.Today.AddDays(7).AddHours(10);

    [Display(Name = "Ends (optional)")]
    public DateTime? EndDate { get; set; }

    [StringLength(200)]
    [Display(Name = "Location (optional)")]
    public string? Location { get; set; }

    [Display(Name = "Publish at (optional)")]
    public DateTime? PublishAt { get; set; }
}

/// <summary>R5: one event as shown on timelines, lists and the calendar.</summary>
public class EventItemViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public EventType Type { get; set; }
    public string? Description { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? Location { get; set; }
    public DateTime? PublishAt { get; set; }
    public bool IsCancelled { get; set; }
    public int BrandId { get; set; }
    public string BrandName { get; set; } = string.Empty;

    /// <summary>Not public yet (PublishAt in the future). Only the owner sees these.</summary>
    public bool IsScheduled { get; set; }

    /// <summary>The event has ended (or started, if it has no end).</summary>
    public bool IsPast { get; set; }

    /// <summary>Last moment of the event, used for upcoming/past decisions.</summary>
    public DateTime EffectiveEnd => EndDate ?? StartDate;
}

/// <summary>R5: events of one month on a timeline.</summary>
public class EventMonthGroupViewModel
{
    /// <summary>First day of the month.</summary>
    public DateTime Month { get; set; }
    public List<EventItemViewModel> Events { get; set; } = new();
}

/// <summary>R5: the brand page Events tab (timeline).</summary>
public class BrandEventsViewModel
{
    public List<EventMonthGroupViewModel> Upcoming { get; set; } = new();
    /// <summary>Most recent past events (max 10).</summary>
    public List<EventItemViewModel> Past { get; set; } = new();
    public int UpcomingCount => Upcoming.Sum(g => g.Events.Count);
}

/// <summary>R5: the owner's event management page (includes scheduled, unpublished events).</summary>
public class EventManageViewModel
{
    public int BrandId { get; set; }
    public string BrandName { get; set; } = string.Empty;
    public List<EventItemViewModel> Upcoming { get; set; } = new();
    public List<EventItemViewModel> Past { get; set; } = new();
}

/// <summary>R5: a single event page.</summary>
public class EventDetailsViewModel
{
    public EventItemViewModel Event { get; set; } = new();
    public bool BrandIsVerified { get; set; }
    public bool IsOwner { get; set; }
}

/// <summary>R5: one day cell in the month calendar.</summary>
public class CalendarDayViewModel
{
    public DateTime Date { get; set; }
    public bool InMonth { get; set; }
    public bool IsToday { get; set; }
    public List<EventItemViewModel> Events { get; set; } = new();
}

/// <summary>R5: a month calendar of published events (one brand, or all brands).</summary>
public class EventCalendarViewModel
{
    public int Year { get; set; }
    public int Month { get; set; }
    public int? BrandId { get; set; }
    public string? BrandName { get; set; }
    /// <summary>Weeks (Monday to Sunday) covering the month.</summary>
    public List<List<CalendarDayViewModel>> Weeks { get; set; } = new();
    public int EventCount { get; set; }

    public DateTime FirstOfMonth => new(Year, Month, 1);
    public DateTime PreviousMonth => FirstOfMonth.AddMonths(-1);
    public DateTime NextMonth => FirstOfMonth.AddMonths(1);
}

/// <summary>R5: filters for the public "Upcoming events" page.</summary>
public class EventBrowseFilterViewModel
{
    public EventType? Type { get; set; }
    public int? CategoryId { get; set; }
    public int Page { get; set; } = 1;
}

/// <summary>R5: upcoming events across brands.</summary>
public class EventBrowseViewModel
{
    public EventBrowseFilterViewModel Filter { get; set; } = new();
    public List<CategoryOptionViewModel> Categories { get; set; } = new();
    public PagedResult<EventItemViewModel> Results { get; set; } = new();
}

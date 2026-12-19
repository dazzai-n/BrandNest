using BrandNest.Data;
using BrandNest.Models;
using BrandNest.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BrandNest.Services;

/// <summary>
/// R5: brand events and announcements.
/// Rules:
/// - Only the brand owner can create, edit, cancel or delete events (others get 404).
/// - EndDate (if given) must be on or after StartDate; an event lasts at most 90 days.
/// - Scheduling: an event with PublishAt in the future is hidden from everyone except the owner
///   until that time (timeline, calendar, lists and the details page all use IsPublished).
/// - Cancelled events stay visible with a badge and can no longer be edited.
/// Times are site (server) local time: they are entered and compared with DateTime.Now.
/// </summary>
public class EventService : IEventService
{
    public const int MaxEventsPerBrand = 300;
    public const int MaxEventDays = 90;

    private readonly AppDbContext _context;

    public EventService(AppDbContext context)
    {
        _context = context;
    }

    private static DateTime Now => DateTime.Now;

    /// <summary>Published = no publish time, or the publish time has passed. Translates to SQL.</summary>
    private static IQueryable<BrandEvent> Published(IQueryable<BrandEvent> events, DateTime now)
        => events.Where(e => e.PublishAt == null || e.PublishAt <= now);

    // ---- Owner --------------------------------------------------------------------

    public async Task<EventManageViewModel?> GetManageAsync(string ownerUserId, int brandId)
    {
        var brand = await _context.Brands.AsNoTracking().FirstOrDefaultAsync(b => b.Id == brandId && b.OwnerId == ownerUserId);
        if (brand == null) return null;

        var now = Now;
        var all = await ItemQuery(_context.Events.Where(e => e.BrandId == brandId)).ToListAsync();
        foreach (var item in all) Annotate(item, now);

        return new EventManageViewModel
        {
            BrandId = brand.Id,
            BrandName = brand.Name,
            Upcoming = all.Where(e => !e.IsPast).OrderBy(e => e.StartDate).ToList(),
            Past = all.Where(e => e.IsPast).OrderByDescending(e => e.StartDate).ToList()
        };
    }

    public async Task<EventFormViewModel?> GetCreateFormAsync(string ownerUserId, int brandId)
    {
        var brand = await _context.Brands.AsNoTracking().FirstOrDefaultAsync(b => b.Id == brandId && b.OwnerId == ownerUserId);
        return brand == null ? null : new EventFormViewModel { BrandId = brand.Id, BrandName = brand.Name };
    }

    public async Task<EventFormViewModel?> GetEditFormAsync(string ownerUserId, int eventId)
    {
        return await _context.Events.AsNoTracking()
            .Where(e => e.Id == eventId && e.Brand!.OwnerId == ownerUserId)
            .Select(e => new EventFormViewModel
            {
                Id = e.Id,
                BrandId = e.BrandId,
                BrandName = e.Brand!.Name,
                Title = e.Title,
                Type = e.Type,
                Description = e.Description,
                StartDate = e.StartDate,
                EndDate = e.EndDate,
                Location = e.Location,
                PublishAt = e.PublishAt
            }).FirstOrDefaultAsync();
    }

    public async Task<IEventService.EventActionResult> CreateAsync(string ownerUserId, EventFormViewModel model)
    {
        if (!await BrandAccess.IsOwnerAsync(_context, model.BrandId, ownerUserId))
            return IEventService.EventActionResult.Missing();

        var error = Validate(model);
        if (error != null) return IEventService.EventActionResult.Fail(error);

        if (await _context.Events.CountAsync(e => e.BrandId == model.BrandId) >= MaxEventsPerBrand)
            return IEventService.EventActionResult.Fail($"A brand can have at most {MaxEventsPerBrand} events.");

        var ev = new BrandEvent { BrandId = model.BrandId, CreatedAt = DateTime.UtcNow };
        Apply(ev, model);
        _context.Events.Add(ev);
        await _context.SaveChangesAsync();

        // R16 hook (teammate): followers could be notified here once the event is published.
        return IEventService.EventActionResult.Success(ev.Id, ev.BrandId);
    }

    public async Task<IEventService.EventActionResult> UpdateAsync(string ownerUserId, EventFormViewModel model)
    {
        var ev = await OwnedEventAsync(ownerUserId, model.Id);
        if (ev == null) return IEventService.EventActionResult.Missing();
        if (ev.IsCancelled) return IEventService.EventActionResult.Fail("A cancelled event can no longer be edited.", ev.Id);

        var error = Validate(model);
        if (error != null) return IEventService.EventActionResult.Fail(error, ev.Id);

        Apply(ev, model);
        await _context.SaveChangesAsync();
        return IEventService.EventActionResult.Success(ev.Id, ev.BrandId);
    }

    public async Task<IEventService.EventActionResult> CancelAsync(string ownerUserId, int eventId)
    {
        var ev = await OwnedEventAsync(ownerUserId, eventId);
        if (ev == null) return IEventService.EventActionResult.Missing();
        if (ev.IsCancelled) return IEventService.EventActionResult.Fail("This event is already cancelled.", ev.Id);

        ev.IsCancelled = true;
        await _context.SaveChangesAsync();
        return IEventService.EventActionResult.Success(ev.Id, ev.BrandId);
    }

    public async Task<IEventService.EventActionResult> DeleteAsync(string ownerUserId, int eventId)
    {
        var ev = await OwnedEventAsync(ownerUserId, eventId);
        if (ev == null) return IEventService.EventActionResult.Missing();

        _context.Events.Remove(ev);
        await _context.SaveChangesAsync();
        return IEventService.EventActionResult.Success(ev.Id, ev.BrandId);
    }

    // ---- Public -----------------------------------------------------------------------

    public async Task<EventDetailsViewModel?> GetDetailsAsync(int eventId, string? userId)
    {
        var meta = await _context.Events.AsNoTracking()
            .Where(e => e.Id == eventId)
            .Select(e => new { e.Brand!.OwnerId, e.Brand.IsVerified, e.PublishAt })
            .FirstOrDefaultAsync();
        if (meta == null) return null;

        var now = Now;
        var isOwner = userId != null && meta.OwnerId == userId;
        var isPublished = meta.PublishAt == null || meta.PublishAt <= now;
        if (!isPublished && !isOwner) return null; // scheduled: hidden until PublishAt

        var item = await ItemQuery(_context.Events.Where(e => e.Id == eventId)).FirstAsync();
        Annotate(item, now);
        return new EventDetailsViewModel { Event = item, BrandIsVerified = meta.IsVerified, IsOwner = isOwner };
    }

    public async Task<BrandEventsViewModel> GetBrandTimelineAsync(int brandId)
    {
        var now = Now;
        var events = await ItemQuery(Published(_context.Events.Where(e => e.BrandId == brandId), now)).ToListAsync();
        foreach (var item in events) Annotate(item, now);

        return new BrandEventsViewModel
        {
            Upcoming = events.Where(e => !e.IsPast)
                .OrderBy(e => e.StartDate)
                .GroupBy(e => new DateTime(e.StartDate.Year, e.StartDate.Month, 1))
                .Select(g => new EventMonthGroupViewModel { Month = g.Key, Events = g.ToList() })
                .ToList(),
            Past = events.Where(e => e.IsPast).OrderByDescending(e => e.StartDate).Take(10).ToList()
        };
    }

    public async Task<EventCalendarViewModel?> BuildMonthAsync(int year, int month, int? brandId)
    {
        // Out-of-range input falls back to the current month.
        if (year < 2000 || year > 2100 || month < 1 || month > 12)
        {
            year = DateTime.Today.Year;
            month = DateTime.Today.Month;
        }

        string? brandName = null;
        if (brandId.HasValue)
        {
            brandName = await _context.Brands.Where(b => b.Id == brandId).Select(b => b.Name).FirstOrDefaultAsync();
            if (brandName == null) return null;
        }

        // The grid starts on the Monday on/before the 1st and ends on the Sunday on/after the last day.
        var first = new DateTime(year, month, 1);
        var gridStart = first.AddDays(-(((int)first.DayOfWeek + 6) % 7));
        var last = first.AddMonths(1).AddDays(-1);
        var gridEnd = last.AddDays((7 - (int)last.DayOfWeek) % 7);
        var gridEndExclusive = gridEnd.AddDays(1);

        // Every published event that overlaps the visible grid (multi-day events appear on each day).
        var now = Now;
        var query = Published(_context.Events.AsQueryable(), now)
            .Where(e => e.StartDate < gridEndExclusive && (e.EndDate ?? e.StartDate) >= gridStart);
        if (brandId.HasValue) query = query.Where(e => e.BrandId == brandId);

        var events = await ItemQuery(query).OrderBy(e => e.StartDate).ToListAsync();
        foreach (var item in events) Annotate(item, now);

        var weeks = new List<List<CalendarDayViewModel>>();
        for (var day = gridStart; day <= gridEnd; day = day.AddDays(1))
        {
            if (weeks.Count == 0 || weeks[^1].Count == 7) weeks.Add(new List<CalendarDayViewModel>());
            var dayEnd = day.AddDays(1);
            weeks[^1].Add(new CalendarDayViewModel
            {
                Date = day,
                InMonth = day.Month == month,
                IsToday = day == DateTime.Today,
                Events = events.Where(e => e.StartDate < dayEnd && e.EffectiveEnd >= day).ToList()
            });
        }

        return new EventCalendarViewModel
        {
            Year = year,
            Month = month,
            BrandId = brandId,
            BrandName = brandName,
            Weeks = weeks,
            EventCount = events.Count(e => e.StartDate < first.AddMonths(1) && e.EffectiveEnd >= first)
        };
    }

    public async Task<EventBrowseViewModel> BrowseAsync(EventBrowseFilterViewModel filter, int pageSize = 15)
    {
        var now = Now;
        var query = Published(_context.Events.AsNoTracking(), now)
            .Where(e => !e.IsCancelled && (e.EndDate ?? e.StartDate) >= now);
        if (filter.Type.HasValue) query = query.Where(e => e.Type == filter.Type.Value);
        if (filter.CategoryId is > 0) query = query.Where(e => e.Brand!.CategoryId == filter.CategoryId);
        query = query.OrderBy(e => e.StartDate).ThenBy(e => e.Id);

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        filter.Page = Math.Clamp(filter.Page, 1, totalPages);

        var items = await ItemQuery(query).Skip((filter.Page - 1) * pageSize).Take(pageSize).ToListAsync();
        foreach (var item in items) Annotate(item, now);

        return new EventBrowseViewModel
        {
            Filter = filter,
            Categories = await _context.Categories.AsNoTracking().OrderBy(c => c.Name)
                .Select(c => new CategoryOptionViewModel { Id = c.Id, Name = c.Name }).ToListAsync(),
            Results = new PagedResult<EventItemViewModel>
            {
                Items = items,
                TotalCount = total,
                PageNumber = filter.Page,
                PageSize = pageSize
            }
        };
    }

    // ---- Helpers -------------------------------------------------------------------

    private Task<BrandEvent?> OwnedEventAsync(string ownerUserId, int eventId)
        => _context.Events.FirstOrDefaultAsync(e => e.Id == eventId && e.Brand!.OwnerId == ownerUserId);

    private static string? Validate(EventFormViewModel model)
    {
        if (model.Title.Trim().Length < 3) return "Title must be at least 3 characters.";
        if (!Enum.IsDefined(model.Type)) return "Please choose an event type.";
        if (model.StartDate.Year < 2000 || model.StartDate.Year > 2100) return "Please enter a valid start date.";
        if (model.EndDate.HasValue)
        {
            if (model.EndDate.Value < model.StartDate) return "The end must be on or after the start.";
            if ((model.EndDate.Value - model.StartDate).TotalDays > MaxEventDays) return $"An event can last at most {MaxEventDays} days.";
        }
        if (model.PublishAt.HasValue && model.PublishAt.Value > (model.EndDate ?? model.StartDate))
            return "The publish time must be before the event ends.";
        return null;
    }

    private static void Apply(BrandEvent ev, EventFormViewModel model)
    {
        ev.Title = model.Title.Trim();
        ev.Type = model.Type;
        ev.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        ev.StartDate = model.StartDate;
        ev.EndDate = model.EndDate;
        ev.Location = string.IsNullOrWhiteSpace(model.Location) ? null : model.Location.Trim();
        ev.PublishAt = model.PublishAt;
    }

    private static void Annotate(EventItemViewModel item, DateTime now)
    {
        item.IsScheduled = item.PublishAt.HasValue && item.PublishAt.Value > now;
        item.IsPast = item.EffectiveEnd < now;
    }

    private static IQueryable<EventItemViewModel> ItemQuery(IQueryable<BrandEvent> events)
    {
        return events.AsNoTracking().Select(e => new EventItemViewModel
        {
            Id = e.Id,
            Title = e.Title,
            Type = e.Type,
            Description = e.Description,
            StartDate = e.StartDate,
            EndDate = e.EndDate,
            Location = e.Location,
            PublishAt = e.PublishAt,
            IsCancelled = e.IsCancelled,
            BrandId = e.BrandId,
            BrandName = e.Brand!.Name
        });
    }
}


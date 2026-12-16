using System.Security.Claims;
using BrandNest.Services;
using BrandNest.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BrandNest.Controllers;

/// <summary>
/// R5: Brand Event &amp; Announcement Management.
/// Owners publish and schedule events for their own brands (others get 404);
/// everyone sees published events on the brand timeline, the calendar and the upcoming-events list.
/// </summary>
public class EventController : Controller
{
    private readonly IEventService _eventService;

    public EventController(IEventService eventService)
    {
        _eventService = eventService;
    }

    private string? CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

    // ---- Public ------------------------------------------------------------------

    /// <summary>Upcoming published events across brands.</summary>
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] EventBrowseFilterViewModel filter)
    {
        if (!ModelState.IsValid) filter.Type = null;
        return View(await _eventService.BrowseAsync(filter));
    }

    /// <summary>Month calendar; brandId limits it to one brand.</summary>
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Calendar(int? year, int? month, int? brandId)
    {
        var today = DateTime.Today;
        var model = await _eventService.BuildMonthAsync(year ?? today.Year, month ?? today.Month, brandId);
        if (model == null) return NotFound();
        return View(model);
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var model = await _eventService.GetDetailsAsync(id, CurrentUserId);
        if (model == null) return NotFound();
        return View(model);
    }

    // ---- Owner ------------------------------------------------------------------------

    [Authorize(Roles = "BrandOwner")]
    [HttpGet]
    public async Task<IActionResult> Manage(int id)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var model = await _eventService.GetManageAsync(userId, id);
        if (model == null) return NotFound();
        return View(model);
    }

    [Authorize(Roles = "BrandOwner")]
    [HttpGet]
    public async Task<IActionResult> Create(int brandId)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var model = await _eventService.GetCreateFormAsync(userId, brandId);
        if (model == null) return NotFound();
        return View("Form", model);
    }

    [Authorize(Roles = "BrandOwner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EventFormViewModel model)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();
        model.Id = 0;

        if (ModelState.IsValid)
        {
            var result = await _eventService.CreateAsync(userId, model);
            if (result.NotFound) return NotFound();
            if (result.Ok)
            {
                TempData["SuccessMessage"] = model.PublishAt > DateTime.Now
                    ? $"Event scheduled. It becomes public on {model.PublishAt:yyyy-MM-dd HH:mm}."
                    : "Event published.";
                return RedirectToAction(nameof(Manage), new { id = result.BrandId });
            }
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
        }

        var fresh = await _eventService.GetCreateFormAsync(userId, model.BrandId);
        if (fresh == null) return NotFound();
        model.BrandName = fresh.BrandName;
        return View("Form", model);
    }

    [Authorize(Roles = "BrandOwner")]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();

        var model = await _eventService.GetEditFormAsync(userId, id);
        if (model == null) return NotFound();
        return View("Form", model);
    }

    [Authorize(Roles = "BrandOwner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EventFormViewModel model)
    {
        var userId = CurrentUserId;
        if (userId == null) return Challenge();
        model.Id = id;

        if (ModelState.IsValid)
        {
            var result = await _eventService.UpdateAsync(userId, model);
            if (result.NotFound) return NotFound();
            if (result.Ok)
            {
                TempData["SuccessMessage"] = "Event saved.";
                return RedirectToAction(nameof(Manage), new { id = result.BrandId });
            }
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
        }

        var fresh = await _eventService.GetEditFormAsync(userId, id);
        if (fresh == null) return NotFound();
        model.BrandId = fresh.BrandId;
        model.BrandName = fresh.BrandName;
        return View("Form", model);
    }

    [Authorize(Roles = "BrandOwner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
        => ManageRedirect(await _eventService.CancelAsync(CurrentUserId!, id), "Event cancelled. It stays on the timeline marked as cancelled.");

    [Authorize(Roles = "BrandOwner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
        => ManageRedirect(await _eventService.DeleteAsync(CurrentUserId!, id), "Event deleted.");

    private IActionResult ManageRedirect(IEventService.EventActionResult result, string successMessage)
    {
        if (result.NotFound) return NotFound();
        if (result.Ok)
        {
            TempData["SuccessMessage"] = successMessage;
            return RedirectToAction(nameof(Manage), new { id = result.BrandId });
        }
        TempData["ErrorMessage"] = result.ErrorMessage;
        return RedirectToAction(nameof(Details), new { id = result.EventId });
    }
}

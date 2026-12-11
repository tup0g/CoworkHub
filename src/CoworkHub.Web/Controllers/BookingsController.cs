using CoworkHub.Core.Exceptions;
using CoworkHub.Core.Models;
using CoworkHub.Core.Services;
using CoworkHub.Web.Infrastructure;
using CoworkHub.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CoworkHub.Web.Controllers;

public class BookingsController : Controller
{
    private readonly BookingService _bookings;
    private readonly RoomService _rooms;
    private readonly MemberService _members;

    public BookingsController(BookingService bookings, RoomService rooms, MemberService members)
    {
        _bookings = bookings;
        _rooms = rooms;
        _members = members;
    }

    public async Task<IActionResult> Index(int? roomId, BookingStatus? status)
    {
        var list = await _bookings.GetAllAsync();
        if (roomId is not null) list = list.Where(b => b.RoomId == roomId).ToList();
        if (status is not null) list = list.Where(b => b.Status == status).ToList();
        return View(new BookingListViewModel
        {
            Bookings = list,
            Rooms = await _rooms.GetAllAsync(),
            RoomId = roomId,
            Status = status
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var booking = await _bookings.GetAsync(id);
        if (booking is null) return NotFound();
        return View(new BookingDetailsViewModel { Booking = booking, CanCancel = _bookings.CanCancel(booking) });
    }

    public async Task<IActionResult> Create(int? roomId, DateOnly? date, TimeOnly? time)
    {
        var request = new BookingRequest
        {
            RoomId = roomId ?? 0,
            Date = date ?? DateOnly.FromDateTime(_bookings.Now),
            StartTime = time
        };
        await FillListsAsync();
        return View(request);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BookingRequest request)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var booking = await _bookings.CreateAsync(request);
                TempData["Success"] = $"Бронювання №{booking.Id} створено. Вартість: {Format.Money(booking.Price)}";
                return RedirectToAction(nameof(Details), new { id = booking.Id });
            }
            catch (BusinessRuleException ex)
            {
                ModelState.AddModelError(ex.Field, ex.Message);
            }
        }
        await FillListsAsync();
        return View(request);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        try
        {
            await _bookings.CancelAsync(id);
            TempData["Success"] = $"Бронювання №{id} скасовано";
        }
        catch (BusinessRuleException ex)
        {
            TempData["Error"] = ex.Message;
        }
        catch (EntityNotFoundException)
        {
            return NotFound();
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task FillListsAsync()
    {
        ViewBag.Rooms = (await _rooms.GetAllAsync()).Where(r => r.IsActive)
            .Select(r => new SelectListItem($"{r.Name} (до {r.Capacity} осіб, {Format.Money(r.HourlyRate)}/год)", r.Id.ToString()))
            .ToList();
        ViewBag.Members = (await _members.GetAllAsync())
            .Select(m => new SelectListItem($"{m.FullName} — {Format.Tier(m.Tier)}", m.Id.ToString()))
            .ToList();

        var times = new List<SelectListItem>();
        for (var t = BookingRules.OpeningTime; t < BookingRules.ClosingTime; t = t.AddMinutes(BookingRules.SlotMinutes))
            times.Add(new SelectListItem(t.ToString("HH:mm"), t.ToString("HH:mm")));
        ViewBag.Times = times;

        var durations = new List<SelectListItem>();
        for (var m = BookingRules.MinDurationMinutes; m <= BookingRules.MaxDurationMinutes; m += BookingRules.SlotMinutes)
            durations.Add(new SelectListItem(Format.Duration(m), m.ToString()));
        ViewBag.Durations = durations;
    }
}

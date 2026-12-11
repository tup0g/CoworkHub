using CoworkHub.Core.Exceptions;
using CoworkHub.Core.Models;
using CoworkHub.Core.Services;
using CoworkHub.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace CoworkHub.Web.Controllers;

public class RoomsController : Controller
{
    private readonly RoomService _rooms;
    private readonly BookingService _bookings;

    public RoomsController(RoomService rooms, BookingService bookings)
    {
        _rooms = rooms;
        _bookings = bookings;
    }

    public async Task<IActionResult> Index() => View(await _rooms.GetAllAsync());

    public async Task<IActionResult> Details(int id, DateOnly? date)
    {
        var room = await _rooms.GetAsync(id);
        if (room is null) return NotFound();
        var day = date ?? DateOnly.FromDateTime(_bookings.Now);
        return View(new RoomDetailsViewModel
        {
            Room = room,
            Date = day,
            Bookings = await _bookings.GetRoomDayAsync(id, day),
            FreeSlots = await _bookings.GetFreeSlotsAsync(id, day)
        });
    }

    public IActionResult Create() => View(new Room { Capacity = 4, HourlyRate = 200 });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Room room)
    {
        if (!ModelState.IsValid) return View(room);
        try
        {
            await _rooms.CreateAsync(room);
            TempData["Success"] = $"Кімнату «{room.Name}» додано";
            return RedirectToAction(nameof(Index));
        }
        catch (BusinessRuleException ex)
        {
            ModelState.AddModelError(ex.Field, ex.Message);
            return View(room);
        }
    }

    public async Task<IActionResult> Edit(int id)
    {
        var room = await _rooms.GetAsync(id);
        return room is null ? NotFound() : View(room);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Room room)
    {
        room.Id = id;
        if (!ModelState.IsValid) return View(room);
        try
        {
            await _rooms.UpdateAsync(room);
            TempData["Success"] = $"Зміни для кімнати «{room.Name.Trim()}» збережено";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (BusinessRuleException ex)
        {
            ModelState.AddModelError(ex.Field, ex.Message);
            return View(room);
        }
        catch (EntityNotFoundException)
        {
            return NotFound();
        }
    }

    public async Task<IActionResult> Delete(int id)
    {
        var room = await _rooms.GetAsync(id);
        return room is null ? NotFound() : View(room);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        try
        {
            await _rooms.DeleteAsync(id);
            TempData["Success"] = "Кімнату видалено";
            return RedirectToAction(nameof(Index));
        }
        catch (BusinessRuleException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (EntityNotFoundException)
        {
            return NotFound();
        }
    }
}

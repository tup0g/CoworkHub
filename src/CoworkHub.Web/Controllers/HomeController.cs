using System.Diagnostics;
using CoworkHub.Core.Models;
using CoworkHub.Core.Services;
using CoworkHub.Web.Models;
using CoworkHub.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace CoworkHub.Web.Controllers;

public class HomeController : Controller
{
    private readonly RoomService _rooms;
    private readonly MemberService _members;
    private readonly BookingService _bookings;

    public HomeController(RoomService rooms, MemberService members, BookingService bookings)
    {
        _rooms = rooms;
        _members = members;
        _bookings = bookings;
    }

    public async Task<IActionResult> Index()
    {
        var now = _bookings.Now;
        var all = await _bookings.GetAllAsync();
        var today = DateOnly.FromDateTime(now);
        var vm = new DashboardViewModel
        {
            RoomsCount = (await _rooms.GetAllAsync()).Count,
            MembersCount = (await _members.GetAllAsync()).Count,
            UpcomingCount = all.Count(b => b.Status == BookingStatus.Active && b.End > now),
            Today = today,
            TodayBookings = all.Where(b => b.Status == BookingStatus.Active && DateOnly.FromDateTime(b.Start) == today).ToList()
        };
        return View(vm);
    }

    [Route("/Home/Status/{code:int}")]
    public IActionResult Status(int code)
    {
        Response.StatusCode = code;
        return code == 404 ? View("NotFound") : View("Error", new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}

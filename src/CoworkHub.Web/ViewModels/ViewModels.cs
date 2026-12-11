using CoworkHub.Core.Models;

namespace CoworkHub.Web.ViewModels;

public class DashboardViewModel
{
    public int RoomsCount { get; set; }
    public int MembersCount { get; set; }
    public int UpcomingCount { get; set; }
    public DateOnly Today { get; set; }
    public List<Booking> TodayBookings { get; set; } = new();
}

public class RoomDetailsViewModel
{
    public Room Room { get; set; } = null!;
    public DateOnly Date { get; set; }
    public List<Booking> Bookings { get; set; } = new();
    public List<TimeOnly> FreeSlots { get; set; } = new();
}

public class BookingDetailsViewModel
{
    public Booking Booking { get; set; } = null!;
    public bool CanCancel { get; set; }
}

public class BookingListViewModel
{
    public List<Booking> Bookings { get; set; } = new();
    public List<Room> Rooms { get; set; } = new();
    public int? RoomId { get; set; }
    public BookingStatus? Status { get; set; }
}

using CoworkHub.Core.Abstractions;
using CoworkHub.Core.Models;
using CoworkHub.Core.Services;
using Moq;

namespace CoworkHub.UnitTests;

/// <summary>
/// Спільне налаштування для тестів BookingService. xUnit створює новий екземпляр класу
/// для кожного тесту, тому моки не діляться між тестами (тести незалежні).
/// Поточний час зафіксований: понеділок 15.03.2027, 09:00.
/// </summary>
public abstract class BookingServiceTestBase
{
    protected static readonly DateTime Now = new(2027, 3, 15, 9, 0, 0);
    protected static readonly DateOnly Today = new(2027, 3, 15);
    protected static readonly DateOnly Tomorrow = new(2027, 3, 16);

    protected readonly Mock<IBookingRepository> Bookings = new();
    protected readonly Mock<IRoomRepository> Rooms = new();
    protected readonly Mock<IMemberRepository> Members = new();
    protected readonly Mock<INotificationService> Notifier = new();
    protected readonly Mock<IClock> Clock = new();

    protected readonly Room Room = new() { Id = 1, Name = "Атлас", Capacity = 4, HourlyRate = 150m, IsActive = true };
    protected readonly Member BasicMember = new() { Id = 10, FullName = "Олена Коваль", Email = "olena@example.com", Tier = MembershipTier.Basic };
    protected readonly Member PremiumMember = new() { Id = 11, FullName = "Андрій Мельник", Email = "andrii@example.com", Tier = MembershipTier.Premium };

    protected BookingServiceTestBase()
    {
        Clock.Setup(c => c.Now).Returns(Now);
        Rooms.Setup(r => r.GetByIdAsync(Room.Id)).ReturnsAsync(Room);
        Members.Setup(m => m.GetByIdAsync(BasicMember.Id)).ReturnsAsync(BasicMember);
        Members.Setup(m => m.GetByIdAsync(PremiumMember.Id)).ReturnsAsync(PremiumMember);
        Bookings.Setup(b => b.GetForRoomAsync(It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync(new List<Booking>());
        Bookings.Setup(b => b.CountActiveUpcomingForMemberAsync(It.IsAny<int>(), It.IsAny<DateTime>())).ReturnsAsync(0);
    }

    protected BookingService CreateService() =>
        new(Bookings.Object, Rooms.Object, Members.Object, Notifier.Object, Clock.Object, new PriceCalculator());

    protected static BookingRequest Request(int hour, int minute = 0, int duration = 60, int guests = 2,
        int memberId = 10, DateOnly? date = null, string? purpose = null) => new()
    {
        RoomId = 1,
        MemberId = memberId,
        Date = date ?? Tomorrow,
        StartTime = new TimeOnly(hour, minute),
        DurationMinutes = duration,
        Guests = guests,
        Purpose = purpose
    };

    protected static Booking Existing(DateOnly date, int startHour, int startMinute, int minutes,
        BookingStatus status = BookingStatus.Active) => new()
    {
        Id = 100,
        RoomId = 1,
        MemberId = 99,
        Start = date.ToDateTime(new TimeOnly(startHour, startMinute)),
        End = date.ToDateTime(new TimeOnly(startHour, startMinute)).AddMinutes(minutes),
        Guests = 2,
        Status = status
    };

    protected void RoomHas(params Booking[] bookings) =>
        Bookings.Setup(b => b.GetForRoomAsync(1, It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync(bookings.ToList());
}

using CoworkHub.Core.Abstractions;
using CoworkHub.Core.Exceptions;
using CoworkHub.Core.Models;

namespace CoworkHub.Core.Services;

/// <summary>Бізнес-логіка бронювань: створення, скасування, вільні слоти.</summary>
public class BookingService
{
    private readonly IBookingRepository _bookings;
    private readonly IRoomRepository _rooms;
    private readonly IMemberRepository _members;
    private readonly INotificationService _notifier;
    private readonly IClock _clock;
    private readonly PriceCalculator _calculator;

    public BookingService(IBookingRepository bookings, IRoomRepository rooms, IMemberRepository members,
        INotificationService notifier, IClock clock, PriceCalculator calculator)
    {
        _bookings = bookings;
        _rooms = rooms;
        _members = members;
        _notifier = notifier;
        _clock = clock;
        _calculator = calculator;
    }

    public Task<List<Booking>> GetAllAsync() => _bookings.GetAllAsync();

    public Task<Booking?> GetAsync(int id) => _bookings.GetByIdAsync(id);

    public DateTime Now => _clock.Now;

    public async Task<Booking> CreateAsync(BookingRequest request)
    {
        if (request.Date is null)
            throw new BusinessRuleException(nameof(BookingRequest.Date), "Вкажіть дату");
        if (request.StartTime is null)
            throw new BusinessRuleException(nameof(BookingRequest.StartTime), "Оберіть час початку");

        var room = await _rooms.GetByIdAsync(request.RoomId)
                   ?? throw new BusinessRuleException(nameof(BookingRequest.RoomId), "Кімнату не знайдено");
        if (!room.IsActive)
            throw new BusinessRuleException(nameof(BookingRequest.RoomId), $"Кімната «{room.Name}» зараз недоступна для бронювання");

        var member = await _members.GetByIdAsync(request.MemberId)
                     ?? throw new BusinessRuleException(nameof(BookingRequest.MemberId), "Учасника не знайдено");

        // Фіча 1: тривалість.
        ValidateDuration(request.DurationMinutes);

        // Фіча 2: робочі години та заборона минулого часу.
        var start = request.Date.Value.ToDateTime(request.StartTime.Value);
        var end = start.AddMinutes(request.DurationMinutes);
        ValidateTime(start, end);

        // Фіча 3: місткість кімнати.
        ValidateGuests(request.Guests, room);

        // Фіча 7: ліміт активних бронювань за тарифом.
        var limit = BookingRules.MaxActiveBookings(member.Tier);
        var active = await _bookings.CountActiveUpcomingForMemberAsync(member.Id, _clock.Now);
        if (active >= limit)
            throw new BusinessRuleException(nameof(BookingRequest.MemberId),
                $"Учасник має {active} активних бронювань — це ліміт для свого тарифу ({limit})");

        // Фіча 4: перетин з іншими бронюваннями цієї кімнати.
        var existing = await _bookings.GetForRoomAsync(room.Id, start, end);
        var conflict = existing.FirstOrDefault(b => b.Status == BookingStatus.Active && Overlaps(b, start, end));
        if (conflict is not null)
            throw new BusinessRuleException(nameof(BookingRequest.StartTime),
                $"Кімната вже заброньована на {conflict.Start:HH:mm}–{conflict.End:HH:mm}");

        // Фіча 5: вартість.
        var booking = new Booking
        {
            RoomId = room.Id,
            MemberId = member.Id,
            Start = start,
            End = end,
            Guests = request.Guests,
            Purpose = string.IsNullOrWhiteSpace(request.Purpose) ? null : request.Purpose.Trim(),
            Price = _calculator.Calculate(room.HourlyRate, request.DurationMinutes, member.Tier),
            Status = BookingStatus.Active,
            CreatedAt = _clock.Now
        };

        await _bookings.AddAsync(booking);
        await _notifier.BookingConfirmedAsync(booking);
        return booking;
    }

    /// <summary>Фіча 6: скасування не пізніше ніж за 2 години до початку.</summary>
    public async Task<Booking> CancelAsync(int bookingId)
    {
        var booking = await _bookings.GetByIdAsync(bookingId)
                      ?? throw new EntityNotFoundException("Бронювання", bookingId);

        if (booking.Status == BookingStatus.Cancelled)
            throw new BusinessRuleException(string.Empty, "Бронювання вже скасоване");

        if (booking.Start - _clock.Now < BookingRules.CancellationNotice)
            throw new BusinessRuleException(string.Empty,
                "Скасувати бронювання можна не пізніше ніж за 2 години до початку");

        booking.Status = BookingStatus.Cancelled;
        booking.CancelledAt = _clock.Now;
        await _bookings.UpdateAsync(booking);
        await _notifier.BookingCancelledAsync(booking);
        return booking;
    }

    /// <summary>Фіча 9: вільні 30-хвилинні слоти кімнати на дату (минулі слоти не показуються).</summary>
    public async Task<List<TimeOnly>> GetFreeSlotsAsync(int roomId, DateOnly date)
    {
        var dayStart = date.ToDateTime(BookingRules.OpeningTime);
        var dayEnd = date.ToDateTime(BookingRules.ClosingTime);
        var taken = (await _bookings.GetForRoomAsync(roomId, dayStart, dayEnd))
            .Where(b => b.Status == BookingStatus.Active)
            .ToList();

        var result = new List<TimeOnly>();
        for (var slot = dayStart; slot < dayEnd; slot = slot.AddMinutes(BookingRules.SlotMinutes))
        {
            var slotEnd = slot.AddMinutes(BookingRules.SlotMinutes);
            if (slot < _clock.Now)
                continue;
            if (taken.Any(b => Overlaps(b, slot, slotEnd)))
                continue;
            result.Add(TimeOnly.FromDateTime(slot));
        }
        return result;
    }

    public async Task<List<Booking>> GetRoomDayAsync(int roomId, DateOnly date)
    {
        var list = await _bookings.GetForRoomAsync(roomId, date.ToDateTime(TimeOnly.MinValue), date.AddDays(1).ToDateTime(TimeOnly.MinValue));
        return list.Where(b => b.Status == BookingStatus.Active).OrderBy(b => b.Start).ToList();
    }

    public bool CanCancel(Booking booking) =>
        booking.Status == BookingStatus.Active && booking.Start - _clock.Now >= BookingRules.CancellationNotice;

    private static bool Overlaps(Booking b, DateTime start, DateTime end) => b.Start < end && start < b.End;

    private static void ValidateDuration(int minutes)
    {
        if (minutes < BookingRules.MinDurationMinutes)
            throw new BusinessRuleException(nameof(BookingRequest.DurationMinutes), "Мінімальна тривалість бронювання — 30 хв");
        if (minutes > BookingRules.MaxDurationMinutes)
            throw new BusinessRuleException(nameof(BookingRequest.DurationMinutes), "Максимальна тривалість бронювання — 8 год");
        if (minutes % BookingRules.SlotMinutes != 0)
            throw new BusinessRuleException(nameof(BookingRequest.DurationMinutes), "Тривалість має бути кратною 30 хв");
    }

    private void ValidateTime(DateTime start, DateTime end)
    {
        if (start.Minute % BookingRules.SlotMinutes != 0 || start.Second != 0)
            throw new BusinessRuleException(nameof(BookingRequest.StartTime), "Час початку має бути кратним 30 хв");

        var open = start.Date + BookingRules.OpeningTime.ToTimeSpan();
        var close = start.Date + BookingRules.ClosingTime.ToTimeSpan();
        if (start < open || end > close)
            throw new BusinessRuleException(nameof(BookingRequest.StartTime), "Коворкінг працює з 08:00 до 22:00");

        if (start < _clock.Now)
            throw new BusinessRuleException(nameof(BookingRequest.Date), "Не можна бронювати час у минулому");
    }

    private static void ValidateGuests(int guests, Room room)
    {
        if (guests < 1)
            throw new BusinessRuleException(nameof(BookingRequest.Guests), "Кількість осіб — щонайменше 1");
        if (guests > room.Capacity)
            throw new BusinessRuleException(nameof(BookingRequest.Guests),
                $"Кімната «{room.Name}» вміщує максимум {room.Capacity} осіб");
    }
}

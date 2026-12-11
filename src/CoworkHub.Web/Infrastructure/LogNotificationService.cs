using CoworkHub.Core.Abstractions;
using CoworkHub.Core.Models;

namespace CoworkHub.Web.Infrastructure;

/// <summary>Сповіщення пишуться в журнал застосунку (імітація email).</summary>
public class LogNotificationService : INotificationService
{
    private readonly ILogger<LogNotificationService> _log;
    public LogNotificationService(ILogger<LogNotificationService> log) => _log = log;

    public Task BookingConfirmedAsync(Booking booking)
    {
        _log.LogInformation("Підтвердження бронювання #{Id}: кімната {RoomId}, {Start:g}–{End:t}", booking.Id, booking.RoomId, booking.Start, booking.End);
        return Task.CompletedTask;
    }

    public Task BookingCancelledAsync(Booking booking)
    {
        _log.LogInformation("Скасування бронювання #{Id}", booking.Id);
        return Task.CompletedTask;
    }
}

using CoworkHub.Core.Models;

namespace CoworkHub.Core.Abstractions;

/// <summary>Джерело поточного часу. Дозволяє фіксувати час у тестах.</summary>
public interface IClock
{
    DateTime Now { get; }
}

public interface IRoomRepository
{
    Task<List<Room>> GetAllAsync();
    Task<Room?> GetByIdAsync(int id);
    Task<bool> NameExistsAsync(string name, int? exceptId = null);
    Task AddAsync(Room room);
    Task UpdateAsync(Room room);
    Task DeleteAsync(Room room);
}

public interface IMemberRepository
{
    Task<List<Member>> GetAllAsync();
    Task<Member?> GetByIdAsync(int id);
    Task<Member?> GetByEmailAsync(string email);
    Task AddAsync(Member member);
    Task UpdateAsync(Member member);
    Task DeleteAsync(Member member);
}

public interface IBookingRepository
{
    Task<List<Booking>> GetAllAsync();
    Task<Booking?> GetByIdAsync(int id);
    /// <summary>Бронювання кімнати, що перетинають інтервал [from; to) (усіх станів).</summary>
    Task<List<Booking>> GetForRoomAsync(int roomId, DateTime from, DateTime to);
    /// <summary>Кількість активних бронювань учасника, які ще не почалися.</summary>
    Task<int> CountActiveUpcomingForMemberAsync(int memberId, DateTime now);
    Task<bool> HasActiveUpcomingForRoomAsync(int roomId, DateTime now);
    Task<bool> HasActiveUpcomingForMemberAsync(int memberId, DateTime now);
    Task AddAsync(Booking booking);
    Task UpdateAsync(Booking booking);
}

/// <summary>Сповіщення учасників (у застосунку — запис у журнал).</summary>
public interface INotificationService
{
    Task BookingConfirmedAsync(Booking booking);
    Task BookingCancelledAsync(Booking booking);
}

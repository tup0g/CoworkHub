using CoworkHub.Core.Abstractions;
using CoworkHub.Core.Exceptions;
using CoworkHub.Core.Models;

namespace CoworkHub.Core.Services;

/// <summary>Керування кімнатами. Фіча 8: унікальна назва, захист кімнат із майбутніми бронюваннями.</summary>
public class RoomService
{
    private readonly IRoomRepository _rooms;
    private readonly IBookingRepository _bookings;
    private readonly IClock _clock;

    public RoomService(IRoomRepository rooms, IBookingRepository bookings, IClock clock)
    {
        _rooms = rooms;
        _bookings = bookings;
        _clock = clock;
    }

    public Task<List<Room>> GetAllAsync() => _rooms.GetAllAsync();

    public Task<Room?> GetAsync(int id) => _rooms.GetByIdAsync(id);

    public async Task<Room> CreateAsync(Room room)
    {
        room.Name = room.Name.Trim();
        if (await _rooms.NameExistsAsync(room.Name))
            throw new BusinessRuleException(nameof(Room.Name), $"Кімната з назвою «{room.Name}» вже існує");
        await _rooms.AddAsync(room);
        return room;
    }

    public async Task<Room> UpdateAsync(Room changes)
    {
        var room = await _rooms.GetByIdAsync(changes.Id) ?? throw new EntityNotFoundException("Кімната", changes.Id);
        var name = changes.Name.Trim();
        if (await _rooms.NameExistsAsync(name, room.Id))
            throw new BusinessRuleException(nameof(Room.Name), $"Кімната з назвою «{name}» вже існує");
        if (room.IsActive && !changes.IsActive && await _bookings.HasActiveUpcomingForRoomAsync(room.Id, _clock.Now))
            throw new BusinessRuleException(nameof(Room.IsActive), "Не можна вимкнути кімнату, яка має майбутні бронювання");

        room.Name = name;
        room.Capacity = changes.Capacity;
        room.HourlyRate = changes.HourlyRate;
        room.Description = changes.Description;
        room.IsActive = changes.IsActive;
        await _rooms.UpdateAsync(room);
        return room;
    }

    public async Task DeleteAsync(int id)
    {
        var room = await _rooms.GetByIdAsync(id) ?? throw new EntityNotFoundException("Кімната", id);
        if (await _bookings.HasActiveUpcomingForRoomAsync(id, _clock.Now))
            throw new BusinessRuleException(string.Empty,
                $"Не можна видалити кімнату «{room.Name}»: вона має майбутні активні бронювання");
        await _rooms.DeleteAsync(room);
    }
}

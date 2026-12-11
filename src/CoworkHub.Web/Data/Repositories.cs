using CoworkHub.Core.Abstractions;
using CoworkHub.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace CoworkHub.Web.Data;

public class RoomRepository : IRoomRepository
{
    private readonly AppDbContext _db;
    public RoomRepository(AppDbContext db) => _db = db;

    public Task<List<Room>> GetAllAsync() => _db.Rooms.OrderBy(r => r.Name).ToListAsync();
    public Task<Room?> GetByIdAsync(int id) => _db.Rooms.FirstOrDefaultAsync(r => r.Id == id);

    public async Task<bool> NameExistsAsync(string name, int? exceptId = null)
    {
        // Виправлення дефекту №1: функція lower() у SQLite змінює регістр лише латиниці,
        // тому «атлас» і «Атлас» вважалися різними назвами. Порівнюємо в C# без урахування регістру.
        var names = await _db.Rooms.Where(r => exceptId == null || r.Id != exceptId).Select(r => r.Name).ToListAsync();
        return names.Any(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));
    }

    public async Task AddAsync(Room room) { _db.Rooms.Add(room); await _db.SaveChangesAsync(); }
    public async Task UpdateAsync(Room room) { _db.Rooms.Update(room); await _db.SaveChangesAsync(); }
    public async Task DeleteAsync(Room room) { _db.Rooms.Remove(room); await _db.SaveChangesAsync(); }
}

public class MemberRepository : IMemberRepository
{
    private readonly AppDbContext _db;
    public MemberRepository(AppDbContext db) => _db = db;

    public Task<List<Member>> GetAllAsync() => _db.Members.OrderBy(m => m.FullName).ToListAsync();

    public Task<Member?> GetByIdAsync(int id) =>
        _db.Members.Include(m => m.Bookings).ThenInclude(b => b.Room).FirstOrDefaultAsync(m => m.Id == id);

    public Task<Member?> GetByEmailAsync(string email) => _db.Members.FirstOrDefaultAsync(m => m.Email == email);

    public async Task AddAsync(Member member) { _db.Members.Add(member); await _db.SaveChangesAsync(); }
    public async Task UpdateAsync(Member member) { _db.Members.Update(member); await _db.SaveChangesAsync(); }
    public async Task DeleteAsync(Member member) { _db.Members.Remove(member); await _db.SaveChangesAsync(); }
}

public class BookingRepository : IBookingRepository
{
    private readonly AppDbContext _db;
    public BookingRepository(AppDbContext db) => _db = db;

    private IQueryable<Booking> Full => _db.Bookings.Include(b => b.Room).Include(b => b.Member);

    public Task<List<Booking>> GetAllAsync() => Full.OrderBy(b => b.Start).ToListAsync();
    public Task<Booking?> GetByIdAsync(int id) => Full.FirstOrDefaultAsync(b => b.Id == id);

    public Task<List<Booking>> GetForRoomAsync(int roomId, DateTime from, DateTime to) =>
        Full.Where(b => b.RoomId == roomId && b.Start < to && from < b.End).OrderBy(b => b.Start).ToListAsync();

    public Task<int> CountActiveUpcomingForMemberAsync(int memberId, DateTime now) =>
        _db.Bookings.CountAsync(b => b.MemberId == memberId && b.Status == BookingStatus.Active && b.Start > now);

    public Task<bool> HasActiveUpcomingForRoomAsync(int roomId, DateTime now) =>
        _db.Bookings.AnyAsync(b => b.RoomId == roomId && b.Status == BookingStatus.Active && b.End > now);

    public Task<bool> HasActiveUpcomingForMemberAsync(int memberId, DateTime now) =>
        _db.Bookings.AnyAsync(b => b.MemberId == memberId && b.Status == BookingStatus.Active && b.End > now);

    public async Task AddAsync(Booking booking) { _db.Bookings.Add(booking); await _db.SaveChangesAsync(); }
    public async Task UpdateAsync(Booking booking) { _db.Bookings.Update(booking); await _db.SaveChangesAsync(); }
}

using CoworkHub.Core.Abstractions;
using CoworkHub.Core.Models;

namespace CoworkHub.Web.Data;

/// <summary>Початкові дані: 4 кімнати, 3 учасники, 2 бронювання відносно поточної дати.</summary>
public static class SeedData
{
    public static void Initialize(AppDbContext db, IClock clock)
    {
        if (db.Rooms.Any())
            return;

        var atlas = new Room { Name = "Атлас", Capacity = 4, HourlyRate = 150, Description = "Мала кімната з телевізором" };
        var borysfen = new Room { Name = "Борисфен", Capacity = 8, HourlyRate = 250, Description = "Кімната з фліпчартом і проєктором" };
        var karpaty = new Room { Name = "Карпати", Capacity = 12, HourlyRate = 400, Description = "Велика зала для воркшопів" };
        var tysha = new Room { Name = "Тиша", Capacity = 2, HourlyRate = 100, Description = "Кабінка для дзвінків" };
        db.Rooms.AddRange(atlas, borysfen, karpaty, tysha);

        var olena = new Member { FullName = "Олена Коваль", Email = "olena.koval@example.com", Tier = MembershipTier.Basic };
        var andrii = new Member { FullName = "Андрій Мельник", Email = "andrii.melnyk@example.com", Tier = MembershipTier.Premium };
        var iryna = new Member { FullName = "Ірина Бондар", Email = "iryna.bondar@example.com", Tier = MembershipTier.Basic };
        db.Members.AddRange(olena, andrii, iryna);
        db.SaveChanges();

        var today = clock.Now.Date;
        db.Bookings.AddRange(
            new Booking
            {
                RoomId = atlas.Id, MemberId = olena.Id, Start = today.AddHours(10), End = today.AddHours(11),
                Guests = 3, Purpose = "Щоденний стендап", Price = 150, CreatedAt = clock.Now.AddDays(-1)
            },
            new Booking
            {
                RoomId = borysfen.Id, MemberId = andrii.Id, Start = today.AddDays(1).AddHours(14), End = today.AddDays(1).AddHours(16),
                Guests = 6, Purpose = "Демо для клієнта", Price = 400, CreatedAt = clock.Now.AddDays(-1)
            });
        db.SaveChanges();
    }
}

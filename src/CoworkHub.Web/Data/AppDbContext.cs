using CoworkHub.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace CoworkHub.Web.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Member> Members => Set<Member>();
    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Room>(e =>
        {
            e.Property(r => r.Name).IsRequired().HasMaxLength(60);
            e.HasIndex(r => r.Name).IsUnique();
            e.Property(r => r.HourlyRate).HasConversion<double>();
        });
        b.Entity<Member>(e =>
        {
            e.Property(m => m.Email).IsRequired().HasMaxLength(120);
            e.HasIndex(m => m.Email).IsUnique();
        });
        b.Entity<Booking>(e =>
        {
            e.Property(x => x.Price).HasConversion<double>();
            e.Ignore(x => x.Duration);
            e.HasOne(x => x.Room).WithMany(r => r.Bookings).HasForeignKey(x => x.RoomId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Member).WithMany(m => m.Bookings).HasForeignKey(x => x.MemberId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.RoomId, x.Start });
        });
    }
}

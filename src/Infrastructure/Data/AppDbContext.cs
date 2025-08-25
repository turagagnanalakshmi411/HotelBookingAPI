using Microsoft.EntityFrameworkCore;
using Waracle.HotelBooking.Domain;

namespace Waracle.HotelBooking.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public DbSet<Hotel> Hotels => Set<Hotel>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Booking> Bookings => Set<Booking>();

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    //protected override void OnModelCreating(ModelBuilder b)
    //{
    //    b.Entity<Hotel>(e =>
    //    {
    //        e.Property(x => x.Name).IsRequired().HasMaxLength(200);
    //        e.HasIndex(x => x.Name).IsUnique();
    //        e.HasMany(x => x.Rooms).WithOne(x => x.Hotel!).HasForeignKey(x => x.HotelId);
    //    });

    //    b.Entity<Room>(e =>
    //    {
    //        e.Property(x => x.Capacity).IsRequired();
    //        e.HasMany(x => x.Bookings).WithOne(x => x.Room!).HasForeignKey(x => x.RoomId);
    //    });

    //    b.Entity<Booking>(e =>
    //    {
    //        e.Property(x => x.Reference).IsRequired().HasMaxLength(32);
    //        e.HasIndex(x => x.Reference).IsUnique();
    //    });
    //}

    protected override void OnModelCreating(ModelBuilder b)
    {
        // Hotel
        b.Entity<Hotel>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).IsRequired().HasMaxLength(200);
            e.HasMany(x => x.Rooms).WithOne(x => x.Hotel!).HasForeignKey(x => x.HotelId);
            e.HasIndex(x => x.Name); // name search
        });

        // Room
        b.Entity<Room>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.RoomType).IsRequired();
            e.Property(x => x.Capacity).IsRequired();
            e.HasMany(x => x.Bookings).WithOne(x => x.Room!).HasForeignKey(x => x.RoomId);
            e.HasIndex(x => new { x.HotelId, x.RoomType });
            e.ToTable(tb => tb.HasCheckConstraint("CK_Room_Capacity_Positive", "[Capacity] > 0"));
        });

        // Booking
        b.Entity<Booking>(e =>
        {
            e.HasKey(x => x.Id);

            e.Property(x => x.Reference)
                .IsRequired()
                .HasMaxLength(32);

            // DateOnly -> DATE (SQL Server; EF Core 7/8 supports DateOnly)
            e.Property(x => x.CheckIn).HasColumnType("date");
            e.Property(x => x.CheckOut).HasColumnType("date");

            e.Property(x => x.GuestCount).IsRequired();

            e.HasIndex(x => x.Reference).IsUnique(); // unique booking ref
            e.HasIndex(x => new { x.RoomId, x.CheckIn, x.CheckOut }); // overlap checks

            // Sanity constraints
            e.ToTable(tb =>
            {
                tb.HasCheckConstraint("CK_Booking_GuestCount_Positive", "[GuestCount] > 0");
                tb.HasCheckConstraint("CK_Booking_ValidDates", "[CheckOut] > [CheckIn]");
            });
        });
    }
}

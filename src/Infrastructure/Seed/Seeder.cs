using Waracle.HotelBooking.Domain;
using Waracle.HotelBooking.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Waracle.HotelBooking.Infrastructure.Seed;

public static class Seeder
{
    public static async Task SeedAsync(AppDbContext ctx, CancellationToken ct)
    {
        if (await ctx.Hotels.AnyAsync(ct)) return;
        var hotel = new Hotel { Name = "Waracle Inn" };
        var rooms = new List<Room>
        {
            new() { RoomType = RoomType.Single, Capacity = 1 },
            new() { RoomType = RoomType.Single, Capacity = 1 },
            new() { RoomType = RoomType.Double, Capacity = 2 },
            new() { RoomType = RoomType.Double, Capacity = 2 },
            new() { RoomType = RoomType.Deluxe, Capacity = 3 },
            new() { RoomType = RoomType.Deluxe, Capacity = 3 }
        };
        foreach (var r in rooms) hotel.Rooms.Add(r);
        ctx.Hotels.Add(hotel);
        await ctx.SaveChangesAsync(ct);
    }
}

using Microsoft.EntityFrameworkCore;
using Waracle.HotelBooking.Application;
using Waracle.HotelBooking.Domain;
using Waracle.HotelBooking.Infrastructure.Data;

namespace Waracle.HotelBooking.Infrastructure.Repositories;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _ctx;
    public UnitOfWork(AppDbContext ctx) => _ctx = ctx;
    public Task<int> SaveChangesAsync(CancellationToken ct = default) => _ctx.SaveChangesAsync(ct);
}

public sealed class HotelRepository : IHotelRepository
{
    private readonly AppDbContext _ctx;
    public HotelRepository(AppDbContext ctx) => _ctx = ctx;

    public Task<Hotel?> FindByNameAsync(string name, CancellationToken ct) =>
    _ctx.Hotels.AsNoTracking()
        .FirstOrDefaultAsync(h => EF.Functions.Like(h.Name, name), ct);

    public Task<Hotel?> GetByIdAsync(int id, CancellationToken ct) =>
        _ctx.Hotels.Include(h => h.Rooms).FirstOrDefaultAsync(h => h.Id == id, ct);
}

public sealed class RoomRepository : IRoomRepository
{
    private readonly AppDbContext _ctx;
    public RoomRepository(AppDbContext ctx) => _ctx = ctx;

    public Task<Room?> GetWithBookingsAsync(int id, CancellationToken ct) =>
        _ctx.Rooms.Include(r => r.Bookings).FirstOrDefaultAsync(r => r.Id == id, ct);

    public Task<List<Room>> GetAvailableAsync(int hotelId, DateOnly from, DateOnly to, int guests, CancellationToken ct)
    {
        // validate (else return 400 in controller/validator): guests > 0, to > from
        return _ctx.Rooms
            .Where(r => r.HotelId == hotelId && r.Capacity >= guests)
            .Where(r => !r.Bookings.Any(b => from < b.CheckOut && b.CheckIn < to))
            .AsNoTracking()
            .ToListAsync(ct);
    }

}

public sealed class BookingRepository : IBookingRepository
{
    private readonly AppDbContext _ctx;
    public BookingRepository(AppDbContext ctx) => _ctx = ctx;

    public Task<Booking?> FindByReferenceAsync(string reference, CancellationToken ct) =>
        _ctx.Bookings.AsNoTracking().FirstOrDefaultAsync(b => b.Reference == reference, ct);

    public Task AddAsync(Booking booking, CancellationToken ct) =>
        _ctx.Bookings.AddAsync(booking, ct).AsTask();

    // NEW: EF-translatable overlap check
    public Task<bool> ExistsOverlapAsync(int roomId, DateOnly from, DateOnly to, CancellationToken ct) =>
        _ctx.Bookings.AnyAsync(b =>
            b.RoomId == roomId &&
            from < b.CheckOut && b.CheckIn < to, ct);
}


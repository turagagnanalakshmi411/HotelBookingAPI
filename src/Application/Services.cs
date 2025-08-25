using Waracle.HotelBooking.Domain;

namespace Waracle.HotelBooking.Application;

public interface IBookingService
{
    Task<(bool ok, string? error, string? reference)> CreateAsync(int hotelId, int roomId, DateOnly checkIn, DateOnly checkOut, int guests, CancellationToken ct);
    Task<BookingDto?> GetByReferenceAsync(string reference, CancellationToken ct);
}
public interface IQueryService
{
    Task<HotelDto?> FindHotelByNameAsync(string name, CancellationToken ct);
    Task<List<RoomDto>> FindAvailabilityAsync(int hotelId, DateOnly from, DateOnly to, int guests, CancellationToken ct);
}
public interface IBookingRule { Task<(bool ok, string? error)> CheckAsync(Room room, DateOnly from, DateOnly to, int guests, CancellationToken ct); }

public sealed class CapacityRule : IBookingRule
{
    public Task<(bool ok, string? error)> CheckAsync(Room room, DateOnly from, DateOnly to, int guests, CancellationToken ct)
        => Task.FromResult(guests <= room.Capacity ? (true, (string?)null) : (false, "Guest count exceeds room capacity"));
}
public sealed class NoOverlapRule : IBookingRule
{
    public Task<(bool ok, string? error)> CheckAsync(Room room, DateOnly from, DateOnly to, int guests, CancellationToken ct)
    {
        // Half‑open intervals [CheckIn, CheckOut)
        var overlap = room.Bookings.Any(b => from < b.CheckOut && b.CheckIn < to);
        return Task.FromResult(!overlap ? (true, (string?)null) : (false, "Room is not available for selected dates"));
    }
}

public sealed class RulesRunner
{
    private readonly IEnumerable<IBookingRule> _rules;
    public RulesRunner(IEnumerable<IBookingRule> rules) => _rules = rules;
    public async Task<(bool ok, string? error)> ValidateAsync(Room room, DateOnly from, DateOnly to, int guests, CancellationToken ct)
    {
        foreach (var r in _rules)
        {
            var (ok, err) = await r.CheckAsync(room, from, to, guests, ct);
            if (!ok) return (false, err);
        }
        return (true, null);
    }
}

public sealed class BookingService : IBookingService
{
    private readonly IRoomRepository _rooms; private readonly IBookingRepository _bookings; private readonly IUnitOfWork _uow; private readonly RulesRunner _rules;
    public BookingService(IRoomRepository rooms, IBookingRepository bookings, IUnitOfWork uow, RulesRunner rules) { _rooms = rooms; _bookings = bookings; _uow = uow; _rules = rules; }

    public async Task<(bool ok, string? error, string? reference)> CreateAsync(int hotelId, int roomId, DateOnly checkIn, DateOnly checkOut, int guests, CancellationToken ct)
    {
        if (checkIn >= checkOut) return (false, "Invalid date range", null);
        var room = await _rooms.GetWithBookingsAsync(roomId, ct);
        if (room is null || room.HotelId != hotelId) return (false, "Room not found in specified hotel", null);


        var (ok, error) = await _rules.ValidateAsync(room, checkIn, checkOut, guests, ct);
        if (!ok) return (false, error, null);

        // NEW: DB-level overlap re-check to handle races
        var exists = await _bookings.ExistsOverlapAsync(room.Id, checkIn, checkOut, ct);
        if (exists)
            return (false, "Room just became unavailable for those dates.", null);

        var booking = new Booking
        {
            Reference = GenerateRef(),
            RoomId = room.Id,
            CheckIn = checkIn,
            CheckOut = checkOut,
            GuestCount = guests
        };

        await _bookings.AddAsync(booking, ct);
        await _uow.SaveChangesAsync(ct);
        return (true, null, booking.Reference);

    }
    public async Task<BookingDto?> GetByReferenceAsync(string reference, CancellationToken ct)
    {
        var b = await _bookings.FindByReferenceAsync(reference, ct);
        return b is null ? null : new BookingDto(b.Reference, b.RoomId, b.CheckIn, b.CheckOut, b.GuestCount);
    }
    private static string GenerateRef() => Convert.ToHexString(Guid.NewGuid().ToByteArray()).Substring(0, 8);
}

public sealed class QueryService : IQueryService
{
    private readonly IHotelRepository _hotels; private readonly IRoomRepository _rooms;
    public QueryService(IHotelRepository hotels, IRoomRepository rooms) { _hotels = hotels; _rooms = rooms; }

    public async Task<HotelDto?> FindHotelByNameAsync(string name, CancellationToken ct)
    {
        var h = await _hotels.FindByNameAsync(name, ct);
        return h is null ? null : new HotelDto(h.Id, h.Name);
    }
    public async Task<List<RoomDto>> FindAvailabilityAsync(int hotelId, DateOnly from, DateOnly to, int guests, CancellationToken ct)
    {
        var list = await _rooms.GetAvailableAsync(hotelId, from, to, guests, ct);
        return list.Select(r => new RoomDto(r.Id, r.HotelId, r.RoomType, r.Capacity)).ToList();
    }
}

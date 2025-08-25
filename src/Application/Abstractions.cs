using Waracle.HotelBooking.Domain;

namespace Waracle.HotelBooking.Application;

public interface IUnitOfWork { Task<int> SaveChangesAsync(CancellationToken ct = default); }
public interface IHotelRepository { Task<Hotel?> FindByNameAsync(string name, CancellationToken ct); Task<Hotel?> GetByIdAsync(int id, CancellationToken ct); }
public interface IRoomRepository { Task<Room?> GetWithBookingsAsync(int id, CancellationToken ct); Task<List<Room>> GetAvailableAsync(int hotelId, DateOnly from, DateOnly to, int guests, CancellationToken ct); }


public interface IBookingRepository
{
    Task<Booking?> FindByReferenceAsync(string reference, CancellationToken ct);
    Task AddAsync(Booking booking, CancellationToken ct);

    Task<bool> ExistsOverlapAsync(int roomId, DateOnly from, DateOnly to, CancellationToken ct);

}

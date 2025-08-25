namespace Waracle.HotelBooking.Domain;

public enum RoomType { Single = 1, Double = 2, Deluxe = 3 }

public class Hotel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public List<Room> Rooms { get; set; } = new();
}

public class Room
{
    public int Id { get; set; }
    public int HotelId { get; set; }
    public RoomType RoomType { get; set; }
    public int Capacity { get; set; }
    public Hotel? Hotel { get; set; }
    public List<Booking> Bookings { get; set; } = new();
}

public class Booking
{
    public int Id { get; set; }
    public string Reference { get; set; } = string.Empty;
    public int RoomId { get; set; }
    public DateOnly CheckIn { get; set; }
    public DateOnly CheckOut { get; set; }
    public int GuestCount { get; set; }
    public Room? Room { get; set; }
}

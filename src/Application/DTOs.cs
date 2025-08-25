using Waracle.HotelBooking.Domain;

namespace Waracle.HotelBooking.Application;

public record HotelDto(int Id, string Name);
public record RoomDto(int Id, int HotelId, RoomType RoomType, int Capacity);
public record BookingDto(string Reference, int RoomId, DateOnly CheckIn, DateOnly CheckOut, int Guests);

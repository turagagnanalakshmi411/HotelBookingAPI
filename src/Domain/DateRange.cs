namespace Waracle.HotelBooking.Domain;

public static class DateRange
{
    public static bool Overlaps(DateOnly aStart, DateOnly aEnd, DateOnly bStart, DateOnly bEnd)
        => aStart < bEnd && aEnd > bStart;
}

using Moq;
using NUnit.Framework;
using Waracle.HotelBooking.Application;
using Waracle.HotelBooking.Domain;

namespace Waracle.HotelBooking.Tests;

[TestFixture]
public class BookingServiceConcurrencyTests
{
    [Test]
    public async Task Only_One_Request_Succeeds_When_Two_Overlap()
    {
        // Arrange: a real rules runner (capacity + overlap on loaded room)
        var rules = new RulesRunner(new IBookingRule[] { new CapacityRule(), new NoOverlapRule() });

        // Room repo returns the same valid room for both calls
        var rooms = new Mock<IRoomRepository>();
        rooms.Setup(r => r.GetWithBookingsAsync(7, It.IsAny<CancellationToken>()))
             .ReturnsAsync(new Room { Id = 7, HotelId = 2, Capacity = 2 });

        // Booking repo: first request sees "no overlap", second sees "overlap"
        var bookings = new Mock<IBookingRepository>();
        bookings.SetupSequence(b => b.ExistsOverlapAsync(7, It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(false) // Request A
                .ReturnsAsync(true); // Request B (race winner already saved)

        // Allow Add + Save for the winner
        bookings.Setup(b => b.AddAsync(It.IsAny<Booking>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var svc = new BookingService(rooms.Object, bookings.Object, uow.Object, rules);

        // Act: fire two overlapping bookings in parallel
        var ci = new DateOnly(2025, 8, 24);
        var co = new DateOnly(2025, 8, 26);

        var t1 = svc.CreateAsync(2, 7, ci, co, 1, default);
        var t2 = svc.CreateAsync(2, 7, ci, co, 1, default);

        var results = await Task.WhenAll(t1, t2);

        // Assert: exactly one succeeded
        var winners = results.Count(r => r.ok);
        var losers = results.Count(r => !r.ok && r.error!.Contains("unavailable", StringComparison.OrdinalIgnoreCase));
        Assert.That(winners, Is.EqualTo(1));
        Assert.That(losers, Is.EqualTo(1));

        // Ensure we saved once
        uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        bookings.Verify(b => b.AddAsync(It.IsAny<Booking>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}

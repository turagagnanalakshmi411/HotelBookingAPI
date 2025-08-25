using Moq;
using NUnit.Framework;
using Waracle.HotelBooking.Application;
using Waracle.HotelBooking.Domain;

namespace Waracle.HotelBooking.Tests
{
    public class BookingServiceMoqTests
    {
        private Mock<IRoomRepository> _rooms = null!;
        private Mock<IBookingRepository> _bookings = null!;
        private Mock<IUnitOfWork> _uow = null!;
        private RulesRunner _rules = null!;
        private BookingService _svc = null!;

        [SetUp]
        public void SetUp()
        {
            _rooms = new Mock<IRoomRepository>();
            _bookings = new Mock<IBookingRepository>();
            _uow = new Mock<IUnitOfWork>();

            _rules = new RulesRunner(new IBookingRule[]
            {
            new CapacityRule(),
            new NoOverlapRule()
            });

            _svc = new BookingService(_rooms.Object, _bookings.Object, _uow.Object, _rules);
        }

        [Test]
        public async Task CreateAsync_Returns_Error_When_Room_Not_Found()
        {
            // arrange
            _rooms.Setup(r => r.GetWithBookingsAsync(It.IsAny<int>(), default))
                  .ReturnsAsync((Room?)null);

            // act
            var (ok, err, reference) =
                await _svc.CreateAsync(1, 1, new DateOnly(2025, 1, 1), new DateOnly(2025, 1, 2), 1, default);

            // assert
            Assert.IsFalse(ok);
            Assert.That(err, Does.Contain("Room not found"));
            Assert.IsNull(reference);

            _bookings.Verify(b => b.AddAsync(It.IsAny<Booking>(), default), Times.Never);
            _uow.Verify(u => u.SaveChangesAsync(default), Times.Never);
        }

        [Test]
        public async Task CreateAsync_Persists_When_Rules_Pass()
        {
            // arrange
            var room = new Room { Id = 5, HotelId = 2, Capacity = 2 };
            _rooms.Setup(r => r.GetWithBookingsAsync(5, default))
                  .ReturnsAsync(room);

            _bookings.Setup(b => b.AddAsync(It.IsAny<Booking>(), default))
                     .Returns(Task.CompletedTask);

            _uow.Setup(u => u.SaveChangesAsync(default))
                .ReturnsAsync(1);

            // act
            var (ok, err, reference) =
                await _svc.CreateAsync(2, 5, new DateOnly(2025, 1, 1), new DateOnly(2025, 1, 3), 1, default);

            // assert
            Assert.IsTrue(ok);
            Assert.IsNull(err);
            Assert.IsNotNull(reference);

            _bookings.Verify(b => b.AddAsync(It.Is<Booking>(bk => bk.RoomId == 5), default), Times.Once);
            _uow.Verify(u => u.SaveChangesAsync(default), Times.Once);
        }
    }
}
using Moq;
using NUnit.Framework;
using Waracle.HotelBooking.Application;
using Waracle.HotelBooking.Domain;


namespace Waracle.HotelBooking.Tests
{
    [TestFixture]
    public class QueryServiceMoqTests
    {
        [Test]
        public async Task FindHotelByNameAsync_Returns_Dto()
        {
            var hotelRepo = new Mock<IHotelRepository>();
            var roomRepo = new Mock<IRoomRepository>();

            hotelRepo.Setup(h => h.FindByNameAsync("MyHotel", default))
                     .ReturnsAsync(new Hotel { Id = 10, Name = "MyHotel" });

            var svc = new QueryService(hotelRepo.Object, roomRepo.Object);

            var dto = await svc.FindHotelByNameAsync("MyHotel", default);

            Assert.IsNotNull(dto);
            Assert.AreEqual(10, dto!.Id);
            Assert.AreEqual("MyHotel", dto.Name);
        }

        [Test]
        public async Task FindAvailabilityAsync_Delegates_To_RoomRepository()
        {
            var hotelRepo = new Mock<IHotelRepository>();
            var roomRepo = new Mock<IRoomRepository>();

            roomRepo.Setup(r => r.GetAvailableAsync(2, It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), 2, default))
                    .ReturnsAsync(new List<Room>
                    {
                    new Room { Id = 1, HotelId = 2, Capacity = 2, RoomType = RoomType.Double }
                    });

            var svc = new QueryService(hotelRepo.Object, roomRepo.Object);

            var result = await svc.FindAvailabilityAsync(2, new DateOnly(2025, 1, 1), new DateOnly(2025, 1, 5), 2, default);

            Assert.That(result.Count, Is.EqualTo(1));
            Assert.AreEqual(1, result[0].Id);

            roomRepo.Verify(r => r.GetAvailableAsync(2, It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), 2, default),
                            Times.Once);
        }
    }
}

using BikeRent.Web.Data.Repositories;
using BikeRent.Web.Models;
using BikeRent.Web.Services;
using Moq;

namespace BikeRent.UnitTests
{
    public class BikeServiceTests
    {
        private readonly Mock<IBikeRepository> _bikes = new();
        private readonly Mock<IRentalRepository> _rentals = new();
        private readonly BikeService _service;
        public BikeServiceTests()
        {
            _service = new BikeService(_bikes.Object, _rentals.Object);
        }
        private Bike GivenBike(int id, BikeStatus status = BikeStatus.Available, int rate = 60, int counter = 0)
        {
            var bike = new Bike { Id = id, Model = "Cube Aim Pro", Type = BikeType.Mountain, Status = status, HourlyRate = rate, RentalsSinceService = counter };
            _bikes.Setup(b => b.GetById(id)).Returns(bike);
            return bike;
        }
        [Fact]
        public void GetAll_FilterByType_ReturnsOnlyBikesOfThatType()
        {
            _bikes.Setup(b => b.GetAll()).Returns(new List<Bike>
            {
                new() { Id = 1, Model = "Trek FX 2", Type = BikeType.City },
                new() { Id = 2, Model = "Xiaomi HIMO", Type = BikeType.Electric },
                new() { Id = 3, Model = "Cube Reaction", Type = BikeType.Electric }
            });
            var result = _service.GetAll(type: BikeType.Electric).ToList();
            Assert.NotEmpty(result);
            Assert.Equal(2, result.Count);
            Assert.All(result, b => Assert.Equal(BikeType.Electric, b.Type));
        }
        [Fact]
        public void GetAll_FilterWithoutMatches_ReturnsEmptyList()
        {
            _bikes.Setup(b => b.GetAll()).Returns(new List<Bike>
            {
                new() { Id = 1, Type = BikeType.Kids, Status = BikeStatus.Available }
            });
            var result = _service.GetAll(BikeType.Kids, BikeStatus.Maintenance);
            Assert.Empty(result);
        }
        [Fact]
        public void Create_ValidBike_SavedAsAvailableWithZeroCounter()
        {
            var bike = new Bike { Model = "  Trek FX 2  ", Type = BikeType.City, HourlyRate = 60, Status = BikeStatus.Maintenance, RentalsSinceService = 5 };
            _service.Create(bike);
            _bikes.Verify(b => b.Add(It.Is<Bike>(x =>
                x.Model == "Trek FX 2" &&
                x.Status == BikeStatus.Available &&
                x.RentalsSinceService == 0)), Times.Once);
        }
        [Theory]
        [InlineData(20)]
        [InlineData(500)]
        public void Create_RateOnBoundary_IsSaved(int rate)
        {
            var bike = new Bike { Model = "Test", HourlyRate = rate };
            _service.Create(bike);
            _bikes.Verify(b => b.Add(bike), Times.Once);
        }
        [Theory]
        [InlineData(19)]
        [InlineData(501)]
        public void Create_RateOutOfRange_ThrowsAndNotSaved(int rate)
        {
            var bike = new Bike { Model = "Test", HourlyRate = rate };
            var ex = Assert.Throws<BusinessRuleException>(() => _service.Create(bike));
            Assert.Contains("від 20 до 500", ex.Message);
            _bikes.Verify(b => b.Add(It.IsAny<Bike>()), Times.Never);
        }
        [Fact]
        public void Delete_BikeWithActiveRental_ThrowsAndNotDeleted()
        {
            GivenBike(5, BikeStatus.Rented);
            _rentals.Setup(r => r.HasActiveForBike(5)).Returns(true);
            Assert.Throws<BusinessRuleException>(() => _service.Delete(5));
            _bikes.Verify(b => b.Delete(It.IsAny<Bike>()), Times.Never);
        }
        [Fact]
        public void Delete_BikeWithoutActiveRental_DeletedOnce()
        {
            GivenBike(5);
            _rentals.Setup(r => r.HasActiveForBike(5)).Returns(false);
            _service.Delete(5);
            _bikes.Verify(b => b.Delete(It.Is<Bike>(x => x.Id == 5)), Times.Once);
        }
        [Fact]
        public void CompleteMaintenance_BikeInMaintenance_BecomesAvailableAndCounterReset()
        {
            var bike = GivenBike(3, BikeStatus.Maintenance, counter: 10);
            _service.CompleteMaintenance(3);
            Assert.Equal(BikeStatus.Available, bike.Status);
            Assert.Equal(0, bike.RentalsSinceService);
            _bikes.Verify(b => b.Update(bike), Times.AtLeastOnce);
        }
        [Fact]
        public void CompleteMaintenance_BikeNotInMaintenance_Throws()
        {
            GivenBike(3, BikeStatus.Available, counter: 4);
            var ex = Assert.Throws<BusinessRuleException>(() => _service.CompleteMaintenance(3));
            Assert.Equal("Велосипед не перебуває на обслуговуванні.", ex.Message);
            _bikes.Verify(b => b.Update(It.IsAny<Bike>()), Times.Never);
        }
        [Fact]
        public void Update_RentedBikeRateChanged_Throws()
        {
            GivenBike(4, BikeStatus.Rented, rate: 60);
            var edited = new Bike { Id = 4, Model = "Cube Aim Pro", Type = BikeType.Mountain, HourlyRate = 90 };
            Assert.Throws<BusinessRuleException>(() => _service.Update(edited));
            _bikes.Verify(b => b.Update(It.IsAny<Bike>()), Times.Never);
        }
        [Fact]
        public void Update_RentedBikeSameRate_SavesNewModelName()
        {
            var existing = GivenBike(4, BikeStatus.Rented, rate: 60);
            var edited = new Bike { Id = 4, Model = "Cube Aim Pro 2026", Type = BikeType.Mountain, HourlyRate = 60 };
            _service.Update(edited);
            Assert.Equal("Cube Aim Pro 2026", existing.Model);
            _bikes.Verify(b => b.Update(existing), Times.AtMost(1));
        }
        [Fact]
        public void SendToMaintenance_RentedBike_Throws()
        {
            var bike = GivenBike(2, BikeStatus.Rented);
            Assert.Throws<BusinessRuleException>(() => _service.SendToMaintenance(2));
            Assert.Equal(BikeStatus.Rented, bike.Status);
        }
    }
}

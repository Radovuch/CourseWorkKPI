using BikeRent.Web.Data.Repositories;
using BikeRent.Web.Models;
using BikeRent.Web.Services;
using Moq;

namespace BikeRent.UnitTests
{
    public class RentalServiceTests
    {
        private static readonly DateTime Now = new(2026, 12, 1, 10, 0, 0);
        private readonly Mock<IRentalRepository> _rentals = new();
        private readonly Mock<IBikeRepository> _bikes = new();
        private readonly Mock<ICustomerRepository> _customers = new();
        private readonly Mock<IPricingService> _pricing = new();
        private readonly Mock<IClock> _clock = new();
        private readonly RentalService _service;
        public RentalServiceTests()
        {
            _clock.Setup(c => c.Now).Returns(Now);
            _clock.Setup(c => c.Today).Returns(Now.Date);

            _service = new RentalService(
                _rentals.Object, _bikes.Object, _customers.Object, _pricing.Object, _clock.Object);
        }
        private Bike GivenBike(int id = 1, BikeType type = BikeType.City,
            BikeStatus status = BikeStatus.Available, int rate = 60, int rentalsSinceService = 0)
        {
            var bike = new Bike
            {
                Id = id, Model = "Trek FX 2", Type = type, Status = status,
                HourlyRate = rate, RentalsSinceService = rentalsSinceService
            };
            _bikes.Setup(b => b.GetById(id)).Returns(bike);
            return bike;
        }

        private Customer GivenCustomer(int id = 1, DateTime? birthDate = null)
        {
            var customer = new Customer
            {
                Id = id, FullName = "Іваненко Олег", Phone = "+380671112233",
                BirthDate = birthDate ?? Now.Date.AddYears(-25)
            };
            _customers.Setup(c => c.GetById(id)).Returns(customer);
            return customer;
        }

        private void GivenActiveRentals(int customerId, int count)
        {
            var active = Enumerable.Range(1, count)
                .Select(i => new Rental { Id = 100 + i, CustomerId = customerId, Status = RentalStatus.Active })
                .ToList();
            _rentals.Setup(r => r.GetActiveByCustomer(customerId)).Returns(active);
        }

        private Rental GivenActiveRental(int id = 10, int plannedHours = 3, int rate = 60, int customerId = 1, int bikeId = 1)
        {
            var rental = new Rental
            {
                Id = id, CustomerId = customerId, BikeId = bikeId, PlannedHours = plannedHours,
                HourlyRate = rate, StartTime = Now.AddHours(-plannedHours), Status = RentalStatus.Active
            };
            _rentals.Setup(r => r.GetById(id)).Returns(rental);
            return rental;
        }
        [Fact]
        public void StartRental_ValidRequest_ReturnsActiveRentalWithEstimatedCost()
        {
            GivenBike(rate: 60);
            GivenCustomer();
            _pricing.Setup(p => p.CalculateBaseCost(60, 3)).Returns(180m);
            var rental = _service.StartRental(customerId: 1, bikeId: 1, plannedHours: 3);
            Assert.NotNull(rental);
            Assert.Equal(RentalStatus.Active, rental.Status);
            Assert.Equal(Now, rental.StartTime);
            Assert.Equal(180m, rental.EstimatedCost);
            Assert.False(rental.ActualHours.HasValue);
        }
        [Fact]
        public void StartRental_ValidRequest_SavesRentalAndMarksBikeAsRented()
        {
            var bike = GivenBike(rate: 60);
            GivenCustomer();
            _service.StartRental(1, 1, 3);
            Assert.Equal(BikeStatus.Rented, bike.Status);
            _rentals.Verify(r => r.Add(It.Is<Rental>(x =>
                x.BikeId == 1 && x.CustomerId == 1 && x.PlannedHours == 3 && x.HourlyRate == 60)), Times.Once);
            _bikes.Verify(b => b.Update(It.Is<Bike>(x => x.Status == BikeStatus.Rented)), Times.Once);
        }
        [Theory]
        [InlineData(BikeStatus.Rented)]
        [InlineData(BikeStatus.Maintenance)]
        public void StartRental_BikeNotAvailable_ThrowsAndDoesNotSave(BikeStatus status)
        {
            GivenBike(status: status);
            GivenCustomer();
            var ex = Assert.Throws<BusinessRuleException>(() => _service.StartRental(1, 1, 2));
            Assert.Contains("недоступний", ex.Message);
            _rentals.Verify(r => r.Add(It.IsAny<Rental>()), Times.Never);
        }
        [Fact]
        public void StartRental_CustomerHasOneActiveRental_IsAllowed()
        {
            GivenBike();
            GivenCustomer();
            GivenActiveRentals(customerId: 1, count: 1);
            var rental = _service.StartRental(1, 1, 2);
            Assert.NotNull(rental);
            _rentals.Verify(r => r.Add(It.IsAny<Rental>()), Times.Once);
        }
        [Fact]
        public void StartRental_CustomerHasTwoActiveRentals_ThrowsLimitError()
        {
            var bike = GivenBike();
            GivenCustomer();
            GivenActiveRentals(customerId: 1, count: 2);
            var ex = Assert.Throws<BusinessRuleException>(() => _service.StartRental(1, 1, 2));
            Assert.Contains("2 активні оренди", ex.Message);
            Assert.Equal(BikeStatus.Available, bike.Status);
            _bikes.Verify(b => b.Update(It.IsAny<Bike>()), Times.Never);
        }
        [Fact]
        public void StartRental_ElectricBikeCustomerTurns18Today_IsAllowed()
        {
            GivenBike(type: BikeType.Electric, rate: 150);
            GivenCustomer(birthDate: Now.Date.AddYears(-18));
            var rental = _service.StartRental(1, 1, 1);
            Assert.NotNull(rental);
            Assert.Equal(RentalStatus.Active, rental.Status);
        }
        [Fact]
        public void StartRental_ElectricBikeCustomerTurns18Tomorrow_ThrowsAgeError()
        {
            GivenBike(type: BikeType.Electric, rate: 150);
            GivenCustomer(birthDate: Now.Date.AddYears(-18).AddDays(1));
            var ex = Assert.Throws<BusinessRuleException>(() => _service.StartRental(1, 1, 1));
            Assert.Contains("Електровелосипед", ex.Message);
            Assert.Contains("18", ex.Message);
        }
        [Theory]
        [InlineData(14)]
        [InlineData(16)]
        public void StartRental_CityBikeCustomerFrom14_IsAllowed(int age)
        {
            GivenBike(type: BikeType.City);
            GivenCustomer(birthDate: Now.Date.AddYears(-age));
            var rental = _service.StartRental(1, 1, 2);
            Assert.NotNull(rental);
        }
        [Fact]
        public void StartRental_CustomerYoungerThan14_ThrowsAgeError()
        {
            GivenBike(type: BikeType.Kids, rate: 30);
            GivenCustomer(birthDate: Now.Date.AddYears(-13));
            var ex = Assert.Throws<BusinessRuleException>(() => _service.StartRental(1, 1, 2));
            Assert.Contains("14 років", ex.Message);
        }
        [Theory]
        [InlineData(0)]
        [InlineData(73)]
        public void StartRental_PlannedHoursOutOfRange_ThrowsBeforeLoadingData(int hours)
        {
            Assert.Throws<BusinessRuleException>(() => _service.StartRental(1, 1, hours));
            _bikes.Verify(b => b.GetById(It.IsAny<int>()), Times.Never);
            _customers.Verify(c => c.GetById(It.IsAny<int>()), Times.Never);
        }
        [Theory]
        [InlineData(1)]
        [InlineData(72)]
        public void StartRental_PlannedHoursOnBoundary_IsAllowed(int hours)
        {
            GivenBike(rate: 60);
            GivenCustomer();
            _service.StartRental(1, 1, hours);
            _pricing.Verify(p => p.CalculateBaseCost(60, hours), Times.Once);
        }
        [Fact]
        public void StartRental_UnknownBike_ThrowsNotFound()
        {
            GivenCustomer();
            var ex = Assert.Throws<BusinessRuleException>(() => _service.StartRental(1, 99, 2));
            Assert.Equal("Велосипед не знайдено.", ex.Message);
        }
        [Fact]
        public void ReturnBike_OnTime_CompletesRentalWithCalculatedTotal()
        {
            var rental = GivenActiveRental(id: 10, plannedHours: 3, rate: 60);
            GivenBike(status: BikeStatus.Rented);
            _pricing.Setup(p => p.CalculateBaseCost(60, 3)).Returns(180m);
            _pricing.Setup(p => p.GetDiscountPercent(0)).Returns(0m);
            _pricing.Setup(p => p.CalculatePenalty(60, 3, 3)).Returns(0m);
            _pricing.Setup(p => p.CalculateTotal(180m, 0m, 0m)).Returns(180m);
            var result = _service.ReturnBike(10, actualHours: 3);
            Assert.Same(rental, result);
            Assert.Equal(RentalStatus.Completed, result.Status);
            Assert.Equal(180m, result.TotalCost);
            Assert.Equal(3, result.ActualHours);
            Assert.Equal(Now, result.EndTime);
        }
        [Fact]
        public void ReturnBike_Late_PassesActualHoursToPenaltyCalculation()
        {
            GivenActiveRental(id: 10, plannedHours: 2, rate: 40);
            GivenBike(status: BikeStatus.Rented, rate: 40);
            _pricing.Setup(p => p.CalculatePenalty(40, 2, 4)).Returns(120m);
            var result = _service.ReturnBike(10, actualHours: 4);
            Assert.Equal(120m, result.Penalty);
            _pricing.Verify(p => p.CalculatePenalty(40, 2, 4), Times.Once);
        }
        [Fact]
        public void ReturnBike_CustomerWithFiveCompletedRentals_GetsLoyaltyDiscount()
        {
            GivenActiveRental(id: 10, customerId: 7);
            GivenBike(status: BikeStatus.Rented);
            _rentals.Setup(r => r.CountCompletedByCustomer(7)).Returns(5);
            _pricing.Setup(p => p.GetDiscountPercent(5)).Returns(10m);
            var result = _service.ReturnBike(10, 3);
            Assert.Equal(10m, result.DiscountPercent);
            _pricing.Verify(p => p.GetDiscountPercent(5), Times.Once);
            _pricing.Verify(p => p.CalculateTotal(It.IsAny<decimal>(), 10m, It.IsAny<decimal>()), Times.Once);
        }
        [Fact]
        public void ReturnBike_AlreadyCompleted_ThrowsAndChangesNothing()
        {
            var rental = GivenActiveRental(id: 10);
            rental.Status = RentalStatus.Completed;
            var ex = Assert.Throws<BusinessRuleException>(() => _service.ReturnBike(10, 3));
            Assert.Contains("вже завершено", ex.Message);
            _rentals.Verify(r => r.Update(It.IsAny<Rental>()), Times.Never);
            _bikes.Verify(b => b.Update(It.IsAny<Bike>()), Times.Never);
        }
        [Fact]
        public void ReturnBike_ActualHoursZero_ThrowsWithoutPricing()
        {
            GivenActiveRental(id: 10);
            GivenBike(status: BikeStatus.Rented);
            Assert.Throws<BusinessRuleException>(() => _service.ReturnBike(10, 0));
            _pricing.Verify(p => p.CalculateTotal(It.IsAny<decimal>(), It.IsAny<decimal>(), It.IsAny<decimal>()), Times.Never);
        }
        [Fact]
        public void ReturnBike_NinthRentalSinceService_BikeBecomesAvailable()
        {
            GivenActiveRental(id: 10);
            var bike = GivenBike(status: BikeStatus.Rented, rentalsSinceService: 8);
            _service.ReturnBike(10, 3);
            Assert.Equal(9, bike.RentalsSinceService);
            Assert.Equal(BikeStatus.Available, bike.Status);
        }
        [Fact]
        public void ReturnBike_TenthRentalSinceService_BikeGoesToMaintenance()
        {
            GivenActiveRental(id: 10);
            var bike = GivenBike(status: BikeStatus.Rented, rentalsSinceService: 9);
            _service.ReturnBike(10, 3);
            Assert.Equal(10, bike.RentalsSinceService);
            Assert.Equal(BikeStatus.Maintenance, bike.Status);
            Assert.NotEqual(BikeStatus.Available, bike.Status);
        }
        [Fact]
        public void ReturnBike_ValidReturn_UpdatesRentalAndBikeExactlyOnce()
        {
            GivenActiveRental(id: 10);
            GivenBike(status: BikeStatus.Rented);
            _service.ReturnBike(10, 3);
            _rentals.Verify(r => r.Update(It.Is<Rental>(x => x.Status == RentalStatus.Completed)), Times.Exactly(1));
            _bikes.Verify(b => b.Update(It.IsAny<Bike>()), Times.Exactly(1));
        }
        [Fact]
        public void GetAll_FilterActive_ReturnsOnlyActiveRentals()
        {
            _rentals.Setup(r => r.GetAll()).Returns(new List<Rental>
            {
                new() { Id = 1, Status = RentalStatus.Active },
                new() { Id = 2, Status = RentalStatus.Completed },
                new() { Id = 3, Status = RentalStatus.Active }
            });
            var result = _service.GetAll(RentalStatus.Active).ToList();
            Assert.Equal(2, result.Count);
            Assert.All(result, r => Assert.Equal(RentalStatus.Active, r.Status));
            _rentals.Verify(r => r.GetAll(), Times.AtLeastOnce);
        }
        [Fact]
        public void SuggestActualHours_TwoHoursTenMinutes_RoundsUpToThree()
        {
            var rental = new Rental { StartTime = Now.AddHours(-2).AddMinutes(-10) };
            var hours = _service.SuggestActualHours(rental);
            Assert.Equal(3, hours);
        }
        [Fact]
        public void SuggestActualHours_JustStarted_ReturnsMinimumOneHour()
        {
            var rental = new Rental { StartTime = Now };
            var hours = _service.SuggestActualHours(rental);
            Assert.Equal(1, hours);
        }
    }
}

using BikeRent.Web.Services;

namespace BikeRent.UnitTests
{
    public class PricingServiceTests
    {
        private readonly PricingService _pricing = new();
        [Theory]
        [InlineData(60, 1, 60)]
        [InlineData(60, 3, 180)]
        [InlineData(40, 72, 2880)]
        public void CalculateBaseCost_HoursWithinLimits_ReturnsRateTimesHours(int rate, int hours, int expected)
        {
            var cost = _pricing.CalculateBaseCost(rate, hours);
            Assert.Equal((decimal)expected, cost);
        }
        [Theory]
        [InlineData(0)]
        [InlineData(73)]
        [InlineData(-1)]
        public void CalculateBaseCost_HoursOutsideLimits_ThrowsBusinessRuleException(int hours)
        {
            const int rate = 60;
            var ex = Assert.Throws<BusinessRuleException>(() => _pricing.CalculateBaseCost(rate, hours));
            Assert.Contains("від 1 до 72", ex.Message);
        }
        [Fact]
        public void CalculateBaseCost_ZeroRate_ThrowsArgumentOutOfRangeException()
        {
            const int rate = 0;
            Assert.Throws<ArgumentOutOfRangeException>(() => _pricing.CalculateBaseCost(rate, 2));
        }
        [Theory]
        [InlineData(5)]
        [InlineData(20)]
        public void GetDiscountPercent_AtLeastFiveCompletedRentals_ReturnsTenPercent(int completed)
        {
            var discount = _pricing.GetDiscountPercent(completed);
            Assert.Equal(10m, discount);
        }
        [Theory]
        [InlineData(0)]
        [InlineData(4)]
        public void GetDiscountPercent_LessThanFiveCompletedRentals_ReturnsZero(int completed)
        {
            var discount = _pricing.GetDiscountPercent(completed);
            Assert.Equal(0m, discount);
        }
        [Fact]
        public void CalculatePenalty_TwoHoursLate_ChargesOneAndHalfRatePerHour()
        {
            const int rate = 40;
            const int planned = 2;
            const int actual = 4;
            var penalty = _pricing.CalculatePenalty(rate, planned, actual);
            Assert.Equal(120m, penalty);
        }
        [Fact]
        public void CalculatePenalty_ReturnedExactlyOnTime_NoPenalty()
        {
            var penalty = _pricing.CalculatePenalty(40, 3, 3);
            Assert.Equal(0m, penalty);
        }
        [Fact]
        public void CalculatePenalty_ReturnedEarly_NoPenalty()
        {
            var penalty = _pricing.CalculatePenalty(40, 5, 2);
            Assert.Equal(0m, penalty);
        }
        [Fact]
        public void CalculatePenalty_ActualHoursZero_ThrowsBusinessRuleException()
        {
            Assert.Throws<BusinessRuleException>(() => _pricing.CalculatePenalty(40, 2, 0));
        }
        
        [Fact]
        public void CalculateTotal_DiscountAndPenalty_DiscountAppliesOnlyToBaseCost()
        {
            const decimal baseCost = 200m;
            const decimal discount = 10m;
            const decimal penalty = 60m;
            var total = _pricing.CalculateTotal(baseCost, discount, penalty);
            Assert.Equal(240m, total);
            Assert.NotEqual(234m, total);
        }
    }
}

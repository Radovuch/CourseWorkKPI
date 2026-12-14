namespace BikeRent.Web.Services
{
    public interface IPricingService
    {
        decimal CalculateBaseCost(int hourlyRate, int hours);
        decimal GetDiscountPercent(int completedRentals);
        decimal CalculatePenalty(int hourlyRate, int plannedHours, int actualHours);
        decimal CalculateTotal(decimal baseCost, decimal discountPercent, decimal penalty);
    }
    public class PricingService : IPricingService
    {
        public decimal CalculateBaseCost(int hourlyRate, int hours)
        {
            if (hourlyRate <= 0)
                throw new ArgumentOutOfRangeException(nameof(hourlyRate), "Тариф має бути додатним.");
            if (hours < BusinessRules.MinRentalHours || hours > BusinessRules.MaxRentalHours)
                throw new BusinessRuleException(
                    $"Тривалість оренди має бути від {BusinessRules.MinRentalHours} до {BusinessRules.MaxRentalHours} год.");
            return (decimal)hourlyRate * hours;
        }
        public decimal GetDiscountPercent(int completedRentals)
        {
            if (completedRentals < 0)
                throw new ArgumentOutOfRangeException(nameof(completedRentals), "Кількість оренд не може бути від'ємною.");

            return completedRentals >= BusinessRules.LoyaltyRentalsThreshold
                ? BusinessRules.LoyaltyDiscountPercent
                : 0m;
        }
        public decimal CalculatePenalty(int hourlyRate, int plannedHours, int actualHours)
        {
            if (actualHours < BusinessRules.MinRentalHours)
                throw new BusinessRuleException("Фактична тривалість оренди має бути не менше 1 год.");

            var extraHours = actualHours - plannedHours;
            if (extraHours <= 0)
                return 0m;

            return extraHours * hourlyRate * BusinessRules.LatePenaltyMultiplier;
        }
        public decimal CalculateTotal(decimal baseCost, decimal discountPercent, decimal penalty)
        {
            var discounted = baseCost * (1 - discountPercent / 100m);
            return Math.Round(discounted + penalty, 2, MidpointRounding.AwayFromZero);
        }
    }
}

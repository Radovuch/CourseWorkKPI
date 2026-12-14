namespace BikeRent.Web.Services
{
    public static class BusinessRules
    {
        public const int MinRentalHours = 1;
        public const int MaxRentalHours = 72;
        public const int MinHourlyRate = 20;
        public const int MaxHourlyRate = 500;
        public const int LoyaltyRentalsThreshold = 5;
        public const decimal LoyaltyDiscountPercent = 10m;
        public const decimal LatePenaltyMultiplier = 1.5m;
        public const int MaxActiveRentalsPerCustomer = 2;
        public const int MinCustomerAge = 14;
        public const int MinElectricBikeAge = 18;
        public const int MaintenanceThreshold = 10;
    }
}

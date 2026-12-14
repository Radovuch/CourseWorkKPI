using BikeRent.Web.Data.Repositories;
using BikeRent.Web.Models;

namespace BikeRent.Web.Services
{
    public interface IRentalService
    {
        IEnumerable<Rental> GetAll(RentalStatus? status = null);
        Rental? GetById(int id);
        Rental StartRental(int customerId, int bikeId, int plannedHours);
        Rental ReturnBike(int rentalId, int actualHours);
        int SuggestActualHours(Rental rental);
    }
    public class RentalService : IRentalService
    {
        private readonly IRentalRepository _rentals;
        private readonly IBikeRepository _bikes;
        private readonly ICustomerRepository _customers;
        private readonly IPricingService _pricing;
        private readonly IClock _clock;

        public RentalService(
            IRentalRepository rentals,
            IBikeRepository bikes,
            ICustomerRepository customers,
            IPricingService pricing,
            IClock clock)
        {
            _rentals = rentals;
            _bikes = bikes;
            _customers = customers;
            _pricing = pricing;
            _clock = clock;
        }

        public IEnumerable<Rental> GetAll(RentalStatus? status = null)
        {
            var rentals = _rentals.GetAll();
            return status.HasValue ? rentals.Where(r => r.Status == status.Value) : rentals;
        }

        public Rental? GetById(int id) => _rentals.GetById(id);
        public Rental StartRental(int customerId, int bikeId, int plannedHours)
        {
            if (plannedHours < BusinessRules.MinRentalHours || plannedHours > BusinessRules.MaxRentalHours)
                throw new BusinessRuleException(
                    $"Тривалість оренди має бути від {BusinessRules.MinRentalHours} до {BusinessRules.MaxRentalHours} год.");
            var customer = _customers.GetById(customerId)
                ?? throw new BusinessRuleException("Клієнта не знайдено.");
            var bike = _bikes.GetById(bikeId)
                ?? throw new BusinessRuleException("Велосипед не знайдено.");
            if (bike.Status != BikeStatus.Available)
                throw new BusinessRuleException(
                    $"Велосипед «{bike.Model}» зараз недоступний для оренди ({bike.Status.GetDisplayName().ToLower()}).");
            var activeRentals = _rentals.GetActiveByCustomer(customerId).Count();
            if (activeRentals >= BusinessRules.MaxActiveRentalsPerCustomer)
                throw new BusinessRuleException(
                    $"Клієнт уже має {BusinessRules.MaxActiveRentalsPerCustomer} активні оренди. Спочатку поверніть один із велосипедів.");
            
            var age = AgeCalculator.GetAge(customer.BirthDate, _clock.Today);
            if (age < BusinessRules.MinCustomerAge)
                throw new BusinessRuleException($"Орендувати велосипед можна з {BusinessRules.MinCustomerAge} років.");
            if (bike.Type == BikeType.Electric && age < BusinessRules.MinElectricBikeAge)
                throw new BusinessRuleException(
                    $"Електровелосипед можна орендувати лише з {BusinessRules.MinElectricBikeAge} років.");

            var rental = new Rental
            {
                CustomerId = customer.Id,
                BikeId = bike.Id,
                PlannedHours = plannedHours,
                HourlyRate = bike.HourlyRate,
                StartTime = _clock.Now,
                Status = RentalStatus.Active,
                EstimatedCost = _pricing.CalculateBaseCost(bike.HourlyRate, plannedHours)
            };

            bike.Status = BikeStatus.Rented;
            _rentals.Add(rental);
            _bikes.Update(bike);

            return rental;
        }
        public Rental ReturnBike(int rentalId, int actualHours)
        {
            var rental = _rentals.GetById(rentalId)
                ?? throw new BusinessRuleException("Оренду не знайдено.");
            if (rental.Status != RentalStatus.Active)
                throw new BusinessRuleException("Цю оренду вже завершено.");
            if (actualHours < BusinessRules.MinRentalHours)
                throw new BusinessRuleException("Фактична тривалість оренди має бути не менше 1 год.");
            var bike = _bikes.GetById(rental.BikeId)
                ?? throw new BusinessRuleException("Велосипед не знайдено.");
            var completedBefore = _rentals.CountCompletedByCustomer(rental.CustomerId);
            rental.ActualHours = actualHours;
            rental.BaseCost = _pricing.CalculateBaseCost(rental.HourlyRate, rental.PlannedHours);
            rental.DiscountPercent = _pricing.GetDiscountPercent(completedBefore);
            rental.Penalty = _pricing.CalculatePenalty(rental.HourlyRate, rental.PlannedHours, actualHours);
            rental.TotalCost = _pricing.CalculateTotal(rental.BaseCost, rental.DiscountPercent, rental.Penalty);
            rental.EndTime = _clock.Now;
            rental.Status = RentalStatus.Completed;
            bike.RentalsSinceService++;
            bike.Status = bike.RentalsSinceService >= BusinessRules.MaintenanceThreshold
                ? BikeStatus.Maintenance
                : BikeStatus.Available;
            _rentals.Update(rental);
            _bikes.Update(bike);

            return rental;
        }
        public int SuggestActualHours(Rental rental)
        {
            var hours = (int)Math.Ceiling((_clock.Now - rental.StartTime).TotalHours);
            return Math.Max(BusinessRules.MinRentalHours, hours);
        }
    }
}

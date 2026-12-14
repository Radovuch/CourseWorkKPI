using BikeRent.Web.Data.Repositories;
using BikeRent.Web.Models;
namespace BikeRent.Web.Services
{
    public interface IBikeService
    {
        IEnumerable<Bike> GetAll(BikeType? type = null, BikeStatus? status = null);
        Bike? GetById(int id);
        IEnumerable<Rental> GetRentalHistory(int bikeId);
        void Create(Bike bike);
        void Update(Bike bike);
        void Delete(int id);
        void SendToMaintenance(int id);
        void CompleteMaintenance(int id);
    }
    public class BikeService : IBikeService
    {
        private readonly IBikeRepository _bikes;
        private readonly IRentalRepository _rentals;
        public BikeService(IBikeRepository bikes, IRentalRepository rentals)
        {
            _bikes = bikes;
            _rentals = rentals;
        }
        public IEnumerable<Bike> GetAll(BikeType? type = null, BikeStatus? status = null)
        {
            var bikes = _bikes.GetAll();
            if (type.HasValue)
                bikes = bikes.Where(b => b.Type == type.Value);
            if (status.HasValue)
                bikes = bikes.Where(b => b.Status == status.Value);
            return bikes.OrderBy(b => b.Model).ToList();
        }

        public Bike? GetById(int id) => _bikes.GetById(id);

        public IEnumerable<Rental> GetRentalHistory(int bikeId) =>
            _rentals.GetByBike(bikeId).OrderByDescending(r => r.StartTime).ToList();

        public void Create(Bike bike)
        {
            ValidateRate(bike.HourlyRate);
            bike.Model = bike.Model.Trim();
            bike.Status = BikeStatus.Available;
            bike.RentalsSinceService = 0;
            _bikes.Add(bike);
        }
        public void Update(Bike bike)
        {
            var existing = _bikes.GetById(bike.Id)
                ?? throw new BusinessRuleException("Велосипед не знайдено.");
            ValidateRate(bike.HourlyRate);
            if (existing.Status == BikeStatus.Rented && existing.HourlyRate != bike.HourlyRate)
                throw new BusinessRuleException("Не можна змінити тариф велосипеда, який зараз в оренді.");
            existing.Model = bike.Model.Trim();
            existing.Type = bike.Type;
            existing.HourlyRate = bike.HourlyRate;
            _bikes.Update(existing);
        }
        public void Delete(int id)
        {
            var bike = _bikes.GetById(id)
                ?? throw new BusinessRuleException("Велосипед не знайдено.");
            if (_rentals.HasActiveForBike(id))
                throw new BusinessRuleException("Не можна видалити велосипед, який зараз в оренді.");
            _bikes.Delete(bike);
        }
        public void SendToMaintenance(int id)
        {
            var bike = _bikes.GetById(id)
                ?? throw new BusinessRuleException("Велосипед не знайдено.");

            if (bike.Status == BikeStatus.Rented)
                throw new BusinessRuleException("Велосипед в оренді: спочатку прийміть його від клієнта.");
            if (bike.Status == BikeStatus.Maintenance)
                throw new BusinessRuleException("Велосипед уже на обслуговуванні.");

            bike.Status = BikeStatus.Maintenance;
            _bikes.Update(bike);
        }
        public void CompleteMaintenance(int id)
        {
            var bike = _bikes.GetById(id)
                ?? throw new BusinessRuleException("Велосипед не знайдено.");

            if (bike.Status != BikeStatus.Maintenance)
                throw new BusinessRuleException("Велосипед не перебуває на обслуговуванні.");

            bike.Status = BikeStatus.Available;
            bike.RentalsSinceService = 0;
            _bikes.Update(bike);
        }
        private static void ValidateRate(int rate)
        {
            if (rate < BusinessRules.MinHourlyRate || rate > BusinessRules.MaxHourlyRate)
                throw new BusinessRuleException(
                    $"Тариф має бути від {BusinessRules.MinHourlyRate} до {BusinessRules.MaxHourlyRate} грн/год.");
        }
    }
}

using BikeRent.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace BikeRent.Web.Data.Repositories
{
    public class EfBikeRepository : IBikeRepository
    {
        private readonly AppDbContext _db;
        public EfBikeRepository(AppDbContext db) => _db = db;
        public IEnumerable<Bike> GetAll() => _db.Bikes.AsNoTracking().ToList();
        public Bike? GetById(int id) => _db.Bikes.Find(id);
        public void Add(Bike bike)
        {
            _db.Bikes.Add(bike);
            _db.SaveChanges();
        }

        public void Update(Bike bike)
        {
            _db.Bikes.Update(bike);
            _db.SaveChanges();
        }

        public void Delete(Bike bike)
        {
            _db.Bikes.Remove(bike);
            _db.SaveChanges();
        }
    }

    public class EfCustomerRepository : ICustomerRepository
    {
        private readonly AppDbContext _db;

        public EfCustomerRepository(AppDbContext db) => _db = db;

        public IEnumerable<Customer> GetAll() => _db.Customers.AsNoTracking().ToList();

        public Customer? GetById(int id) => _db.Customers.Find(id);

        public Customer? GetByPhone(string phone) =>
            _db.Customers.AsNoTracking().FirstOrDefault(c => c.Phone == phone);

        public void Add(Customer customer)
        {
            _db.Customers.Add(customer);
            _db.SaveChanges();
        }

        public void Update(Customer customer)
        {
            _db.Customers.Update(customer);
            _db.SaveChanges();
        }

        public void Delete(Customer customer)
        {
            _db.Customers.Remove(customer);
            _db.SaveChanges();
        }
    }

    public class EfRentalRepository : IRentalRepository
    {
        private readonly AppDbContext _db;

        public EfRentalRepository(AppDbContext db) => _db = db;

        private IQueryable<Rental> WithDetails() =>
            _db.Rentals.Include(r => r.Bike).Include(r => r.Customer);

        public IEnumerable<Rental> GetAll() =>
            WithDetails().AsNoTracking().OrderByDescending(r => r.StartTime).ToList();

        public Rental? GetById(int id) => WithDetails().FirstOrDefault(r => r.Id == id);

        public IEnumerable<Rental> GetByCustomer(int customerId) =>
            WithDetails().AsNoTracking().Where(r => r.CustomerId == customerId).ToList();

        public IEnumerable<Rental> GetByBike(int bikeId) =>
            WithDetails().AsNoTracking().Where(r => r.BikeId == bikeId).ToList();

        public IEnumerable<Rental> GetActiveByCustomer(int customerId) =>
            _db.Rentals.AsNoTracking()
                .Where(r => r.CustomerId == customerId && r.Status == RentalStatus.Active)
                .ToList();

        public int CountCompletedByCustomer(int customerId) =>
            _db.Rentals.Count(r => r.CustomerId == customerId && r.Status == RentalStatus.Completed);

        public bool HasActiveForBike(int bikeId) =>
            _db.Rentals.Any(r => r.BikeId == bikeId && r.Status == RentalStatus.Active);

        public void Add(Rental rental)
        {
            _db.Rentals.Add(rental);
            _db.SaveChanges();
        }

        public void Update(Rental rental)
        {
            _db.Rentals.Update(rental);
            _db.SaveChanges();
        }
    }
}

using BikeRent.Web.Models;

namespace BikeRent.Web.Data.Repositories
{
    public interface IBikeRepository
    {
        IEnumerable<Bike> GetAll();
        Bike? GetById(int id);
        void Add(Bike bike);
        void Update(Bike bike);
        void Delete(Bike bike);
    }
    public interface ICustomerRepository
    {
        IEnumerable<Customer> GetAll();
        Customer? GetById(int id);
        Customer? GetByPhone(string phone);
        void Add(Customer customer);
        void Update(Customer customer);
        void Delete(Customer customer);
    }
    public interface IRentalRepository
    {
        IEnumerable<Rental> GetAll();
        Rental? GetById(int id);
        IEnumerable<Rental> GetByCustomer(int customerId);
        IEnumerable<Rental> GetByBike(int bikeId);
        IEnumerable<Rental> GetActiveByCustomer(int customerId);
        int CountCompletedByCustomer(int customerId);
        bool HasActiveForBike(int bikeId);
        void Add(Rental rental);
        void Update(Rental rental);
    }
}

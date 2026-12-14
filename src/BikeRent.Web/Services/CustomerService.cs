using System.Text.RegularExpressions;
using BikeRent.Web.Data.Repositories;
using BikeRent.Web.Models;

namespace BikeRent.Web.Services
{
    public interface ICustomerService
    {
        IEnumerable<Customer> GetAll(string? search = null);
        Customer? GetById(int id);
        IEnumerable<Rental> GetRentalHistory(int customerId);
        int GetAge(Customer customer);
        int GetCompletedRentalsCount(int customerId);
        bool IsLoyal(int customerId);
        void Create(Customer customer);
        void Update(Customer customer);
        void Delete(int id);
    }
    public class CustomerService : ICustomerService
    {
        private static readonly Regex PhoneRegex = new(@"^\+380\d{9}$", RegexOptions.Compiled);

        private readonly ICustomerRepository _customers;
        private readonly IRentalRepository _rentals;
        private readonly IClock _clock;

        public CustomerService(ICustomerRepository customers, IRentalRepository rentals, IClock clock)
        {
            _customers = customers;
            _rentals = rentals;
            _clock = clock;
        }
        public IEnumerable<Customer> GetAll(string? search = null)
        {
            var customers = _customers.GetAll();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                customers = customers.Where(c =>
                    c.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    c.Phone.Contains(term, StringComparison.OrdinalIgnoreCase));
            }
            return customers.OrderBy(c => c.FullName).ToList();
        }

        public Customer? GetById(int id) => _customers.GetById(id);

        public IEnumerable<Rental> GetRentalHistory(int customerId) =>
            _rentals.GetByCustomer(customerId).OrderByDescending(r => r.StartTime).ToList();

        public int GetAge(Customer customer) => AgeCalculator.GetAge(customer.BirthDate, _clock.Today);

        public int GetCompletedRentalsCount(int customerId) => _rentals.CountCompletedByCustomer(customerId);

        public bool IsLoyal(int customerId) =>
            GetCompletedRentalsCount(customerId) >= BusinessRules.LoyaltyRentalsThreshold;

        public void Create(Customer customer)
        {
            customer.FullName = customer.FullName.Trim();
            customer.Phone = NormalizePhone(customer.Phone);
            Validate(customer);

            if (_customers.GetByPhone(customer.Phone) != null)
                throw new BusinessRuleException("Клієнт з таким номером телефону вже зареєстрований.");

            _customers.Add(customer);
        }

        public void Update(Customer customer)
        {
            var existing = _customers.GetById(customer.Id)
                ?? throw new BusinessRuleException("Клієнта не знайдено.");

            customer.Phone = NormalizePhone(customer.Phone);
            Validate(customer);

            var samePhone = _customers.GetByPhone(customer.Phone);
            if (samePhone != null && samePhone.Id != customer.Id)
                throw new BusinessRuleException("Клієнт з таким номером телефону вже зареєстрований.");

            existing.FullName = customer.FullName.Trim();
            existing.Phone = customer.Phone;
            existing.BirthDate = customer.BirthDate;
            _customers.Update(existing);
        }
        public void Delete(int id)
        {
            var customer = _customers.GetById(id)
                ?? throw new BusinessRuleException("Клієнта не знайдено.");

            if (_rentals.GetActiveByCustomer(id).Any())
                throw new BusinessRuleException("Не можна видалити клієнта, у якого є активна оренда.");

            _customers.Delete(customer);
        }

        private void Validate(Customer customer)
        {
            if (!PhoneRegex.IsMatch(customer.Phone))
                throw new BusinessRuleException("Телефон має бути у форматі +380XXXXXXXXX.");
            if (customer.BirthDate.Date > _clock.Today)
                throw new BusinessRuleException("Дата народження не може бути в майбутньому.");
            if (AgeCalculator.GetAge(customer.BirthDate, _clock.Today) < BusinessRules.MinCustomerAge)
                throw new BusinessRuleException(
                    $"Зареєструвати можна лише клієнта віком від {BusinessRules.MinCustomerAge} років.");
        }
        private static string NormalizePhone(string? phone) =>
            (phone ?? string.Empty).Replace(" ", string.Empty).Replace("-", string.Empty).Trim();
    }
}

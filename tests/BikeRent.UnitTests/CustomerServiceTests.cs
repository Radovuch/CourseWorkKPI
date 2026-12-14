using BikeRent.Web.Data.Repositories;
using BikeRent.Web.Models;
using BikeRent.Web.Services;
using Moq;

namespace BikeRent.UnitTests
{
    public class CustomerServiceTests
    {
        private static readonly DateTime Today = new(2026, 12, 1);
        private readonly Mock<ICustomerRepository> _customers = new();
        private readonly Mock<IRentalRepository> _rentals = new();
        private readonly Mock<IClock> _clock = new();
        private readonly CustomerService _service;
        public CustomerServiceTests()
        {
            _clock.Setup(c => c.Today).Returns(Today);
            _service = new CustomerService(_customers.Object, _rentals.Object, _clock.Object);
        }
        private static Customer NewCustomer(string phone = "+380671234567", int age = 20, int id = 0) => new()
        {
            Id = id,
            FullName = "Шевчук Марія",
            Phone = phone,
            BirthDate = Today.AddYears(-age)
        };
        [Fact]
        public void Create_NewPhone_CustomerSavedWithNormalizedPhone()
        {
            var customer = NewCustomer(phone: "+380 67 123 45 67");
            _service.Create(customer);
            _customers.Verify(c => c.Add(It.Is<Customer>(x => x.Phone == "+380671234567")), Times.Once);
        }
        [Fact]
        public void Create_PhoneAlreadyRegistered_ThrowsAndNotSaved()
        {
            _customers.Setup(c => c.GetByPhone("+380671234567"))
                .Returns(new Customer { Id = 3, Phone = "+380671234567" });
            var customer = NewCustomer();
            var ex = Assert.Throws<BusinessRuleException>(() => _service.Create(customer));
            Assert.Contains("номером телефону", ex.Message);
            _customers.Verify(c => c.Add(It.IsAny<Customer>()), Times.Never);
        }
        [Theory]
        [InlineData("0671234567")]
        [InlineData("+38067123456")]
        [InlineData("+380ABCDEFGHI")]
        public void Create_InvalidPhoneFormat_Throws(string phone)
        {
            var customer = NewCustomer(phone: phone);
            var ex = Assert.Throws<BusinessRuleException>(() => _service.Create(customer));
            Assert.Contains("+380XXXXXXXXX", ex.Message);
        }
        [Fact]
        public void Create_CustomerExactly14_IsSaved()
        {
            var customer = NewCustomer(age: 14);
            _service.Create(customer);
            _customers.Verify(c => c.Add(customer), Times.Once);
        }
        [Fact]
        public void Create_CustomerTurns14Tomorrow_Throws()
        {
            var customer = NewCustomer();
            customer.BirthDate = Today.AddYears(-14).AddDays(1);
            var ex = Assert.Throws<BusinessRuleException>(() => _service.Create(customer));
            Assert.Contains("14 років", ex.Message);
        }
        [Fact]
        public void Create_BirthDateInFuture_Throws()
        {
            var customer = NewCustomer();
            customer.BirthDate = Today.AddDays(1);
            var ex = Assert.Throws<BusinessRuleException>(() => _service.Create(customer));
            Assert.Contains("майбутньому", ex.Message);
        }
        [Fact]
        public void Update_PhoneOfAnotherCustomer_Throws()
        {
            _customers.Setup(c => c.GetById(1)).Returns(NewCustomer(phone: "+380501111111", id: 1));
            _customers.Setup(c => c.GetByPhone("+380672222222")).Returns(NewCustomer(phone: "+380672222222", id: 2));
            var edited = NewCustomer(phone: "+380672222222", id: 1);
            Assert.Throws<BusinessRuleException>(() => _service.Update(edited));
            _customers.Verify(c => c.Update(It.IsAny<Customer>()), Times.Never);
        }
        [Fact]
        public void Update_KeepsOwnPhone_Saved()
        {
            var existing = NewCustomer(phone: "+380501111111", id: 1);
            _customers.Setup(c => c.GetById(1)).Returns(existing);
            _customers.Setup(c => c.GetByPhone("+380501111111")).Returns(existing);
            var edited = NewCustomer(phone: "+380501111111", id: 1);
            edited.FullName = "Шевчук Марія Андріївна";
            _service.Update(edited);
            Assert.Equal("Шевчук Марія Андріївна", existing.FullName);
            _customers.Verify(c => c.Update(existing), Times.Once);
        }
        [Fact]
        public void Delete_CustomerWithActiveRental_ThrowsAndNotDeleted()
        {
            _customers.Setup(c => c.GetById(4)).Returns(NewCustomer(id: 4));
            _rentals.Setup(r => r.GetActiveByCustomer(4))
                .Returns(new List<Rental> { new() { Id = 9, CustomerId = 4, Status = RentalStatus.Active } });
            var ex = Assert.Throws<BusinessRuleException>(() => _service.Delete(4));
            Assert.Contains("активна оренда", ex.Message);
            _customers.Verify(c => c.Delete(It.IsAny<Customer>()), Times.Never);
        }
        [Fact]
        public void Delete_CustomerWithoutActiveRentals_Deleted()
        {
            var customer = NewCustomer(id: 4);
            _customers.Setup(c => c.GetById(4)).Returns(customer);
            _service.Delete(4);
            _customers.Verify(c => c.Delete(customer), Times.Once);
        }
        [Fact]
        public void GetAll_SearchInLowerCase_FindsCustomer()
        {
            _customers.Setup(c => c.GetAll()).Returns(new List<Customer>
            {
                new() { Id = 1, FullName = "Іваненко Олег", Phone = "+380671112233" },
                new() { Id = 2, FullName = "Шевчук Марія", Phone = "+380502223344" },
                new() { Id = 3, FullName = "Коваль Дмитро", Phone = "+380933334455" }
            });
            var result = _service.GetAll("шевчук").ToList();
            var found = Assert.Single(result);
            Assert.Contains(result, c => c.Id == 2);
            Assert.Equal("Шевчук Марія", found.FullName);
        }
        [Fact]
        public void GetById_UnknownId_ReturnsNull()
        {
            var customer = _service.GetById(404);
            Assert.Null(customer);
        }
        [Fact]
        public void IsLoyal_FiveCompletedRentals_ReturnsTrue()
        {
            _rentals.Setup(r => r.CountCompletedByCustomer(1)).Returns(5);
            var loyal = _service.IsLoyal(1);
            Assert.True(loyal);
        }
        [Fact]
        public void IsLoyal_FourCompletedRentals_ReturnsFalse()
        {
            _rentals.Setup(r => r.CountCompletedByCustomer(1)).Returns(4);
            var loyal = _service.IsLoyal(1);
            Assert.False(loyal);
        }
    }
}

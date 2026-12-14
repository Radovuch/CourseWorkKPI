using BikeRent.Web.Models;
using BikeRent.Web.Models.ViewModels;
using BikeRent.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace BikeRent.Web.Controllers
{
    public class CustomersController : Controller
    {
        private readonly ICustomerService _customers;
        public CustomersController(ICustomerService customers) => _customers = customers;
        public IActionResult Index(string? search)
        {
            return View(new CustomerIndexViewModel
            {
                Search = search,
                Customers = _customers.GetAll(search).ToList()
            });
        }
        public IActionResult Details(int id)
        {
            var customer = _customers.GetById(id);
            if (customer == null)
                return NotFound();
            var completed = _customers.GetCompletedRentalsCount(id);
            return View(new CustomerDetailsViewModel
            {
                Customer = customer,
                Age = _customers.GetAge(customer),
                CompletedRentals = completed,
                IsLoyal = _customers.IsLoyal(id),
                History = _customers.GetRentalHistory(id).ToList()
            });
        }
        public IActionResult Create() => View(new Customer { Phone = "+380", BirthDate = new DateTime(2000, 1, 1) });

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Customer customer)
        {
            if (!ModelState.IsValid)
                return View(customer);
            try
            {
                _customers.Create(customer);
                TempData["Success"] = $"Клієнта «{customer.FullName}» зареєстровано.";
                return RedirectToAction(nameof(Details), new { id = customer.Id });
            }
            catch (BusinessRuleException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(customer);
            }
        }
        public IActionResult Edit(int id)
        {
            var customer = _customers.GetById(id);
            return customer == null ? NotFound() : View(customer);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, Customer customer)
        {
            if (id != customer.Id)
                return NotFound();

            if (!ModelState.IsValid)
                return View(customer);

            try
            {
                _customers.Update(customer);
                TempData["Success"] = "Дані клієнта оновлено.";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (BusinessRuleException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(customer);
            }
        }

        public IActionResult Delete(int id)
        {
            var customer = _customers.GetById(id);
            return customer == null ? NotFound() : View(customer);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(int id)
        {
            var customer = _customers.GetById(id);
            if (customer == null)
                return NotFound();

            try
            {
                _customers.Delete(id);
                TempData["Success"] = $"Клієнта «{customer.FullName}» видалено.";
                return RedirectToAction(nameof(Index));
            }
            catch (BusinessRuleException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }
    }
}

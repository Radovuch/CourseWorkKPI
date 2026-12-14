using BikeRent.Web.Models;
using BikeRent.Web.Models.ViewModels;
using BikeRent.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
namespace BikeRent.Web.Controllers
{
    public class RentalsController : Controller
    {
        private readonly IRentalService _rentals;
        private readonly IBikeService _bikes;
        private readonly ICustomerService _customers;

        public RentalsController(IRentalService rentals, IBikeService bikes, ICustomerService customers)
        {
            _rentals = rentals;
            _bikes = bikes;
            _customers = customers;
        }
        public IActionResult Index(RentalStatus? status)
        {
            return View(new RentalIndexViewModel
            {
                Status = status,
                Rentals = _rentals.GetAll(status).ToList()
            });
        }

        public IActionResult Details(int id)
        {
            var rental = _rentals.GetById(id);
            return rental == null ? NotFound() : View(rental);
        }
        public IActionResult Create(int? bikeId, int? customerId)
        {
            var model = new RentalCreateViewModel { BikeId = bikeId, CustomerId = customerId };
            FillLists(model);
            return View(model);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(RentalCreateViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var rental = _rentals.StartRental(model.CustomerId!.Value, model.BikeId!.Value, model.PlannedHours!.Value);
                    TempData["Success"] = "Оренду оформлено. Велосипед видано клієнту.";
                    return RedirectToAction(nameof(Details), new { id = rental.Id });
                }
                catch (BusinessRuleException ex)
                {
                    ModelState.AddModelError(string.Empty, ex.Message);
                }
            }

            FillLists(model);
            return View(model);
        }

        public IActionResult Return(int id)
        {
            var rental = _rentals.GetById(id);
            if (rental == null)
                return NotFound();

            if (rental.Status != RentalStatus.Active)
            {
                TempData["Error"] = "Цю оренду вже завершено.";
                return RedirectToAction(nameof(Details), new { id });
            }

            return View(new RentalReturnViewModel
            {
                RentalId = id,
                Rental = rental,
                ActualHours = _rentals.SuggestActualHours(rental)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Return(RentalReturnViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var rental = _rentals.ReturnBike(model.RentalId, model.ActualHours!.Value);
                    TempData["Success"] = $"Велосипед повернено. До сплати: {rental.TotalCost:0.00} грн.";
                    return RedirectToAction(nameof(Details), new { id = rental.Id });
                }
                catch (BusinessRuleException ex)
                {
                    ModelState.AddModelError(string.Empty, ex.Message);
                }
            }

            model.Rental = _rentals.GetById(model.RentalId);
            if (model.Rental == null)
                return NotFound();
            return View(model);
        }

        private void FillLists(RentalCreateViewModel model)
        {
            model.Customers = _customers.GetAll()
                .Select(c => new SelectListItem($"{c.FullName} ({c.Phone})", c.Id.ToString()))
                .ToList();
            model.AvailableBikes = _bikes.GetAll(status: BikeStatus.Available).ToList();
        }
    }
}

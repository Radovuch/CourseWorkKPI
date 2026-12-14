using System.Diagnostics;
using BikeRent.Web.Models;
using BikeRent.Web.Models.ViewModels;
using BikeRent.Web.Services;
using Microsoft.AspNetCore.Mvc;
namespace BikeRent.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly IBikeService _bikes;
        private readonly ICustomerService _customers;
        private readonly IRentalService _rentals;
        private readonly IClock _clock;

        public HomeController(IBikeService bikes, ICustomerService customers, IRentalService rentals, IClock clock)
        {
            _bikes = bikes;
            _customers = customers;
            _rentals = rentals;
            _clock = clock;
        }

        public IActionResult Index()
        {
            var bikes = _bikes.GetAll().ToList();
            var rentals = _rentals.GetAll().ToList();

            var model = new DashboardViewModel
            {
                AvailableBikes = bikes.Count(b => b.Status == BikeStatus.Available),
                RentedBikes = bikes.Count(b => b.Status == BikeStatus.Rented),
                MaintenanceBikes = bikes.Count(b => b.Status == BikeStatus.Maintenance),
                ActiveRentals = rentals.Count(r => r.Status == RentalStatus.Active),
                CustomersCount = _customers.GetAll().Count(),
                RevenueToday = rentals
                    .Where(r => r.Status == RentalStatus.Completed && r.EndTime?.Date == _clock.Today)
                    .Sum(r => r.TotalCost ?? 0m),
                LatestRentals = rentals.Take(5).ToList()
            };

            return View(model);
        }
        [Route("Home/StatusCode")]
        public IActionResult StatusCodePage(int code)
        {
            Response.StatusCode = code;
            ViewData["Code"] = code;
            return View("StatusCode");
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            ViewData["RequestId"] = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
            return View();
        }
    }
}

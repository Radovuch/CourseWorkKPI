using BikeRent.Web.Models;
using BikeRent.Web.Models.ViewModels;
using BikeRent.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace BikeRent.Web.Controllers
{
    public class BikesController : Controller
    {
        private readonly IBikeService _bikes;
        public BikesController(IBikeService bikes) => _bikes = bikes;
        public IActionResult Index(BikeType? type, BikeStatus? status)
        {
            var model = new BikeIndexViewModel
            {
                Type = type,
                Status = status,
                Bikes = _bikes.GetAll(type, status).ToList()
            };
            return View(model);
        }
        public IActionResult Details(int id)
        {
            var bike = _bikes.GetById(id);
            if (bike == null)
                return NotFound();

            return View(new BikeDetailsViewModel
            {
                Bike = bike,
                History = _bikes.GetRentalHistory(id).ToList()
            });
        }
        public IActionResult Create() => View(new Bike { HourlyRate = 60 });

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Bike bike)
        {
            if (!ModelState.IsValid)
                return View(bike);
            try
            {
                _bikes.Create(bike);
                TempData["Success"] = $"Велосипед «{bike.Model}» додано до каталогу.";
                return RedirectToAction(nameof(Index));
            }
            catch (BusinessRuleException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(bike);
            }
        }

        public IActionResult Edit(int id)
        {
            var bike = _bikes.GetById(id);
            return bike == null ? NotFound() : View(bike);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, Bike bike)
        {
            if (id != bike.Id)
                return NotFound();

            if (!ModelState.IsValid)
                return View(bike);

            try
            {
                _bikes.Update(bike);
                TempData["Success"] = $"Зміни для «{bike.Model}» збережено.";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (BusinessRuleException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(bike);
            }
        }

        public IActionResult Delete(int id)
        {
            var bike = _bikes.GetById(id);
            return bike == null ? NotFound() : View(bike);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(int id)
        {
            var bike = _bikes.GetById(id);
            if (bike == null)
                return NotFound();

            try
            {
                _bikes.Delete(id);
                TempData["Success"] = $"Велосипед «{bike.Model}» видалено.";
                return RedirectToAction(nameof(Index));
            }
            catch (BusinessRuleException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SendToMaintenance(int id)
        {
            try
            {
                _bikes.SendToMaintenance(id);
                TempData["Success"] = "Велосипед відправлено на технічне обслуговування.";
            }
            catch (BusinessRuleException ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CompleteMaintenance(int id)
        {
            try
            {
                _bikes.CompleteMaintenance(id);
                TempData["Success"] = "Обслуговування завершено, велосипед знову доступний.";
            }
            catch (BusinessRuleException ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}

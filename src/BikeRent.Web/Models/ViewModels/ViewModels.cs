using System.ComponentModel.DataAnnotations;
using BikeRent.Web.Services;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BikeRent.Web.Models.ViewModels
{
    public class DashboardViewModel
    {
        public int AvailableBikes { get; set; }
        public int RentedBikes { get; set; }
        public int MaintenanceBikes { get; set; }
        public int ActiveRentals { get; set; }
        public int CustomersCount { get; set; }
        public decimal RevenueToday { get; set; }
        public List<Rental> LatestRentals { get; set; } = new();
    }
    public class BikeIndexViewModel
    {
        public BikeType? Type { get; set; }
        public BikeStatus? Status { get; set; }
        public List<Bike> Bikes { get; set; } = new();
    }

    public class BikeDetailsViewModel
    {
        public Bike Bike { get; set; } = null!;
        public List<Rental> History { get; set; } = new();
        public int RentalsLeftBeforeService =>
            Math.Max(0, BusinessRules.MaintenanceThreshold - Bike.RentalsSinceService);
    }

    public class CustomerIndexViewModel
    {
        public string? Search { get; set; }
        public List<Customer> Customers { get; set; } = new();
    }

    public class CustomerDetailsViewModel
    {
        public Customer Customer { get; set; } = null!;
        public int Age { get; set; }
        public int CompletedRentals { get; set; }
        public bool IsLoyal { get; set; }
        public List<Rental> History { get; set; } = new();
    }

    public class RentalIndexViewModel
    {
        public RentalStatus? Status { get; set; }
        public List<Rental> Rentals { get; set; } = new();
    }
    public class RentalCreateViewModel
    {
        [Required(ErrorMessage = "Оберіть клієнта")]
        [Display(Name = "Клієнт")]
        public int? CustomerId { get; set; }

        [Required(ErrorMessage = "Оберіть велосипед")]
        [Display(Name = "Велосипед")]
        public int? BikeId { get; set; }

        [Required(ErrorMessage = "Вкажіть тривалість оренди")]
        [Range(BusinessRules.MinRentalHours, BusinessRules.MaxRentalHours,
            ErrorMessage = "Тривалість оренди має бути від 1 до 72 год")]
        [Display(Name = "Тривалість, год")]
        public int? PlannedHours { get; set; } = 1;

        public List<SelectListItem> Customers { get; set; } = new();
        public List<Bike> AvailableBikes { get; set; } = new();
    }
    
    public class RentalReturnViewModel
    {
        public int RentalId { get; set; }

        [Required(ErrorMessage = "Вкажіть фактичну тривалість")]
        [Range(1, 240, ErrorMessage = "Фактична тривалість має бути від 1 до 240 год")]
        [Display(Name = "Фактична тривалість, год")]
        public int? ActualHours { get; set; }
        public Rental? Rental { get; set; }
    }
}

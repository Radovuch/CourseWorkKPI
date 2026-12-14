using System.ComponentModel.DataAnnotations;
using BikeRent.Web.Services;
namespace BikeRent.Web.Models
{
    public class Bike
    {
        public int Id { get; set; }
        [Required(ErrorMessage = "Вкажіть модель велосипеда")]
        [StringLength(60, MinimumLength = 2, ErrorMessage = "Назва моделі має містити від 2 до 60 символів")]
        [Display(Name = "Модель")]
        public string Model { get; set; } = string.Empty;
        [Required(ErrorMessage = "Оберіть тип велосипеда")]
        [Display(Name = "Тип")]
        public BikeType Type { get; set; }
        [Required(ErrorMessage = "Вкажіть тариф")]
        [Range(BusinessRules.MinHourlyRate, BusinessRules.MaxHourlyRate,
            ErrorMessage = "Тариф має бути від 20 до 500 грн/год")]
        [Display(Name = "Тариф, грн/год")]
        public int HourlyRate { get; set; }
        [Display(Name = "Стан")]
        public BikeStatus Status { get; set; } = BikeStatus.Available;
        [Display(Name = "Оренд після ТО")]
        public int RentalsSinceService { get; set; }
        public List<Rental> Rentals { get; set; } = new();
    }
}

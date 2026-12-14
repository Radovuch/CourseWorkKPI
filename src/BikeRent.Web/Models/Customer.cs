using System.ComponentModel.DataAnnotations;

namespace BikeRent.Web.Models
{
    public class Customer
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Вкажіть ПІБ клієнта")]
        [StringLength(80, MinimumLength = 3, ErrorMessage = "ПІБ має містити від 3 до 80 символів")]
        [Display(Name = "ПІБ")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Вкажіть номер телефону")]
        [RegularExpression(@"^\+380\d{9}$", ErrorMessage = "Телефон має бути у форматі +380XXXXXXXXX")]
        [Display(Name = "Телефон")]
        public string Phone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Вкажіть дату народження")]
        [DataType(DataType.Date)]
        [Display(Name = "Дата народження")]
        public DateTime BirthDate { get; set; }

        public List<Rental> Rentals { get; set; } = new();
    }
}

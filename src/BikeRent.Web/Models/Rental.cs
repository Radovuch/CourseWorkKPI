using System.ComponentModel.DataAnnotations;

namespace BikeRent.Web.Models
{
    public class Rental
    {
        public int Id { get; set; }
        [Display(Name = "Клієнт")]
        public int CustomerId { get; set; }
        public Customer? Customer { get; set; }
        [Display(Name = "Велосипед")]
        public int BikeId { get; set; }
        public Bike? Bike { get; set; }
        [Display(Name = "Початок")]
        public DateTime StartTime { get; set; }
        [Display(Name = "Завершення")]
        public DateTime? EndTime { get; set; }
        [Display(Name = "Тариф, грн/год")]
        public int HourlyRate { get; set; }
        [Display(Name = "Заплановано, год")]
        public int PlannedHours { get; set; }

        [Display(Name = "Фактично, год")]
        public int? ActualHours { get; set; }
        [Display(Name = "Попередня вартість")]
        public decimal EstimatedCost { get; set; }

        [Display(Name = "Базова вартість")]
        public decimal BaseCost { get; set; }
        [Display(Name = "Знижка, %")]
        public decimal DiscountPercent { get; set; }
        [Display(Name = "Штраф")]
        public decimal Penalty { get; set; }
        [Display(Name = "До сплати")]
        public decimal? TotalCost { get; set; }
        [Display(Name = "Стан")]
        public RentalStatus Status { get; set; } = RentalStatus.Active;
    }
}

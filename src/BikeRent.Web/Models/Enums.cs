using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace BikeRent.Web.Models
{
    public enum BikeType
    {
        [Display(Name = "Міський")] City = 0,
        [Display(Name = "Гірський")] Mountain = 1,
        [Display(Name = "Електро")] Electric = 2,
        [Display(Name = "Дитячий")] Kids = 3
    }
    public enum BikeStatus
    {
        [Display(Name = "Доступний")] Available = 0,
        [Display(Name = "В оренді")] Rented = 1,
        [Display(Name = "На обслуговуванні")] Maintenance = 2
    }
    public enum RentalStatus
    {
        [Display(Name = "Активна")] Active = 0,
        [Display(Name = "Завершена")] Completed = 1
    }
    public static class EnumExtensions
    {
        public static string GetDisplayName(this Enum value)
        {
            var member = value.GetType().GetMember(value.ToString()).FirstOrDefault();
            var display = member?.GetCustomAttribute<DisplayAttribute>();
            return display?.GetName() ?? value.ToString();
        }
    }
}

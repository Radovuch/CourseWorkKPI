namespace BikeRent.Web.Services
{
    
    public interface IClock
    {
        DateTime Now { get; }
        DateTime Today { get; }
    }

    public class SystemClock : IClock
    {
        public DateTime Now => DateTime.Now;
        public DateTime Today => DateTime.Today;
    }
    public static class AgeCalculator
    {
        public static int GetAge(DateTime birthDate, DateTime today)
        {
            var age = today.Year - birthDate.Year;
            if (birthDate.Date > today.Date.AddYears(-age))
            {
                age--;
            }
            return age;
        }
    }
}

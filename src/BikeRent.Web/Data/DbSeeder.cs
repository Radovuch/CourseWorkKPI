using BikeRent.Web.Models;

namespace BikeRent.Web.Data
{
    public static class DbSeeder
    {
        public static void Seed(AppDbContext db)
        {
            if (db.Bikes.Any())
                return;

            db.Bikes.AddRange(
                new Bike { Model = "Trek FX 2", Type = BikeType.City, HourlyRate = 60 },
                new Bike { Model = "Giant Escape 3", Type = BikeType.City, HourlyRate = 55 },
                new Bike { Model = "Merida Big.Nine 100", Type = BikeType.Mountain, HourlyRate = 80 },
                new Bike { Model = "Cube Aim Pro", Type = BikeType.Mountain, HourlyRate = 75 },
                new Bike { Model = "Xiaomi HIMO Z20", Type = BikeType.Electric, HourlyRate = 150 },
                new Bike { Model = "Cube Reaction Hybrid", Type = BikeType.Electric, HourlyRate = 180 },
                new Bike { Model = "Pride Glider 16", Type = BikeType.Kids, HourlyRate = 30 });

            db.Customers.AddRange(
                new Customer { FullName = "Іваненко Олег Петрович", Phone = "+380671112233", BirthDate = new DateTime(1995, 4, 12) },
                new Customer { FullName = "Шевчук Марія Андріївна", Phone = "+380502223344", BirthDate = new DateTime(2001, 9, 3) },
                new Customer { FullName = "Коваль Дмитро Ігорович", Phone = "+380933334455", BirthDate = new DateTime(2010, 1, 20) });

            db.SaveChanges();
        }
    }
}

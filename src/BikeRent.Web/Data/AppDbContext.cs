using BikeRent.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace BikeRent.Web.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }
        public DbSet<Bike> Bikes => Set<Bike>();
        public DbSet<Customer> Customers => Set<Customer>();
        public DbSet<Rental> Rentals => Set<Rental>();
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Bike>(e =>
            {
                e.Property(b => b.Model).HasMaxLength(60).IsRequired();
                e.Property(b => b.Type).HasConversion<string>().HasMaxLength(20);
                e.Property(b => b.Status).HasConversion<string>().HasMaxLength(20);
            });
            modelBuilder.Entity<Customer>(e =>
            {
                e.Property(c => c.FullName).HasMaxLength(80).IsRequired();
                e.Property(c => c.Phone).HasMaxLength(13).IsRequired();
                e.HasIndex(c => c.Phone).IsUnique();
            });
            modelBuilder.Entity<Rental>(e =>
            {
                e.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
                
                e.HasOne(r => r.Bike)
                    .WithMany(b => b.Rentals)
                    .HasForeignKey(r => r.BikeId)
                    .OnDelete(DeleteBehavior.Cascade);
                e.HasOne(r => r.Customer)
                    .WithMany(c => c.Rentals)
                    .HasForeignKey(r => r.CustomerId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}

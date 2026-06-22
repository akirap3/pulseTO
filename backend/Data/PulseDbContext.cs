using backend.Models;
using Microsoft.EntityFrameworkCore;

namespace backend.Data
{
    public class PulseDbContext : DbContext
    {
        public PulseDbContext(DbContextOptions<PulseDbContext> options) : base(options)
        {
        }

        public DbSet<Neighborhood> Neighborhoods => Set<Neighborhood>();
        public DbSet<CrimeStatistic> CrimeStatistics => Set<CrimeStatistic>();
        public DbSet<Amenity> Amenities => Set<Amenity>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure Neighborhood entity
            modelBuilder.Entity<Neighborhood>(entity =>
            {
                entity.Property(e => e.AverageIncome).HasPrecision(18, 2);
                entity.Property(e => e.AverageRent).HasPrecision(18, 2);
            });

            // Configure CrimeStatistic relationships
            modelBuilder.Entity<CrimeStatistic>()
                .HasOne(c => c.Neighborhood)
                .WithMany(n => n.CrimeStatistics)
                .HasForeignKey(c => c.NeighborhoodId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure Amenity relationships
            modelBuilder.Entity<Amenity>()
                .HasOne(a => a.Neighborhood)
                .WithMany(n => n.Amenities)
                .HasForeignKey(a => a.NeighborhoodId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}

using Investment_Tracker.Entities;
using Microsoft.EntityFrameworkCore;

namespace Investment_Tracker.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Asset> Assets => Set<Asset>();
        public DbSet<Investment> Investments => Set<Investment>();
        public DbSet<PriceHistory> PriceHistory => Set<PriceHistory>();
        public DbSet<AssetForecast> AssetForecasts => Set<AssetForecast>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Asset>()
                .HasIndex(a => a.code)
                .IsUnique();

            modelBuilder.Entity<Asset>()
                .Property(a => a.code)
                .HasMaxLength(20);

            modelBuilder.Entity<Asset>()
                .Property(a => a.category)
                .HasMaxLength(20);

            modelBuilder.Entity<Asset>()                       
                .Property(a => a.lastPrice)
                .HasPrecision(18, 8);

            modelBuilder.Entity<Investment>()
                .Property(i => i.quantity)
                .HasPrecision(18, 8);

            modelBuilder.Entity<Investment>()
                .Property(i => i.buyPrice)
                .HasPrecision(18, 8);

            modelBuilder.Entity<PriceHistory>()
                .HasIndex(p => new { p.assetId, p.date })
                .IsUnique();

            modelBuilder.Entity<PriceHistory>()
                .Property(p => p.close)
                .HasPrecision(18, 8);
            // Predictia: un singur rand pentru fiecare asset + pas
            modelBuilder.Entity<AssetForecast>()
                .HasIndex(f => new { f.assetId, f.step })
                .IsUnique();

            modelBuilder.Entity<AssetForecast>().Property(f => f.estimate).HasPrecision(18, 8);
            modelBuilder.Entity<AssetForecast>().Property(f => f.lower).HasPrecision(18, 8);
            modelBuilder.Entity<AssetForecast>().Property(f => f.upper).HasPrecision(18, 8);

            modelBuilder.Entity<Asset>().Property(a => a.forecastVolatility).HasPrecision(18, 8);
            modelBuilder.Entity<Asset>().Property(a => a.modelMape).HasPrecision(18, 4);
            modelBuilder.Entity<Asset>().Property(a => a.naiveMape).HasPrecision(18, 4);
        }
    }
}

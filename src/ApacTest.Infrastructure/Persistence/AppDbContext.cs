using ApacTest.Application.Interfaces;
using ApacTest.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ApacTest.Infrastructure.Persistence;

public class AppDbContext : DbContext, IAppDbContext
{
    public DbSet<Parent> Parents => Set<Parent>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Canteen> Canteens => Set<Canteen>();
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<DailyStock> DailyStocks => Set<DailyStock>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        var isSqlite = Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite";

        modelBuilder.Entity<Parent>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Email).IsRequired().HasMaxLength(256);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.WalletBalance).HasPrecision(18, 2);
            if (isSqlite)
                entity.Property(e => e.Version).IsRequired(false).IsConcurrencyToken();
            else
                entity.Property(e => e.Version).IsRowVersion();
            entity.HasMany(e => e.Students).WithOne(s => s.Parent).HasForeignKey(s => s.ParentId);
        });

        modelBuilder.Entity<Student>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);

            entity.Property(e => e.Allergens)
                .HasConversion(
                    v => string.Join(",", v),
                    v => v.Split(",", StringSplitOptions.RemoveEmptyEntries).ToList())
                .HasColumnName("Allergens");
        });

        modelBuilder.Entity<Canteen>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.OpeningDays).IsRequired().HasMaxLength(200);
            entity.Property(e => e.CutOffTime).HasConversion(
                v => v.ToTimeSpan(),
                v => TimeOnly.FromTimeSpan(v));
            if (!isSqlite)
                entity.Property(e => e.CutOffTime).HasColumnType("time");
            entity.HasMany(e => e.MenuItems).WithOne(mi => mi.Canteen).HasForeignKey(mi => mi.CanteenId);
        });

        modelBuilder.Entity<MenuItem>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Price).HasPrecision(18, 2);

            entity.Property(e => e.AllergenTags)
                .HasConversion(
                    v => string.Join(",", v),
                    v => v.Split(",", StringSplitOptions.RemoveEmptyEntries).ToList())
                .HasColumnName("AllergenTags");
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Status).HasConversion<string>().HasMaxLength(50);
            entity.Property(e => e.TotalAmount).HasPrecision(18, 2);
            entity.Property(e => e.FulfilmentDate).HasConversion(
                v => v.ToDateTime(TimeOnly.MinValue),
                v => DateOnly.FromDateTime(v));
            if (!isSqlite)
                entity.Property(e => e.FulfilmentDate).HasColumnType("date");
            entity.HasOne(e => e.Parent).WithMany().HasForeignKey(e => e.ParentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Student).WithMany().HasForeignKey(e => e.StudentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Canteen).WithMany().HasForeignKey(e => e.CanteenId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(e => e.Items).WithOne(oi => oi.Order).HasForeignKey(oi => oi.OrderId);
            entity.HasIndex(e => e.IdempotencyKey).IsUnique().HasFilter(null);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.MenuItemName).IsRequired().HasMaxLength(200);
            entity.Property(e => e.UnitPrice).HasPrecision(18, 2);
        });

        modelBuilder.Entity<DailyStock>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Date).HasConversion(
                v => v.ToDateTime(TimeOnly.MinValue),
                v => DateOnly.FromDateTime(v));
            if (!isSqlite)
                entity.Property(e => e.Date).HasColumnType("date");
            if (isSqlite)
                entity.Property(e => e.Version).IsRequired(false).IsConcurrencyToken();
            else
                entity.Property(e => e.Version).IsRowVersion();
            entity.HasIndex(e => new { e.MenuItemId, e.Date }).IsUnique();
        });

        modelBuilder.Entity<IdempotencyRecord>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Key).IsRequired().HasMaxLength(256);
            entity.HasIndex(e => e.Key).IsUnique();
        });
    }
}
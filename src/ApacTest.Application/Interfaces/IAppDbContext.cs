using ApacTest.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ApacTest.Application.Interfaces;

public interface IAppDbContext
{
    DbSet<Parent> Parents { get; }
    DbSet<Student> Students { get; }
    DbSet<Canteen> Canteens { get; }
    DbSet<MenuItem> MenuItems { get; }
    DbSet<Order> Orders { get; }
    DbSet<OrderItem> OrderItems { get; }
    DbSet<DailyStock> DailyStocks { get; }
    DbSet<IdempotencyRecord> IdempotencyRecords { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
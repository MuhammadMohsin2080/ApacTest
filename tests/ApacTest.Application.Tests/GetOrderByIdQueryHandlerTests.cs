using ApacTest.Application.DTOs;
using ApacTest.Application.Interfaces;
using ApacTest.Application.Queries;
using ApacTest.Domain.Entities;
using ApacTest.Domain.Enums;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace ApacTest.Application.Tests;

[TestFixture]
public class GetOrderByIdQueryHandlerTests
{
    private TestDbContext _db = null!;
    private GetOrderByIdQueryHandler _handler = null!;

    private static readonly Guid ParentId = Guid.NewGuid();
    private static readonly Guid StudentId = Guid.NewGuid();
    private static readonly Guid CanteenId = Guid.NewGuid();
    private static readonly Guid MenuItem1Id = Guid.NewGuid();

    [SetUp]
    public async Task SetUp()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _db = new TestDbContext(options);
        _handler = new GetOrderByIdQueryHandler(_db);

        _db.Parents.Add(new Parent(ParentId, "jane@test.com", "Jane", 100m));
        _db.Students.Add(new Student(StudentId, "Tom", ParentId, new[] { "nuts" }));
        _db.Canteens.Add(new Canteen(CanteenId, "Test Canteen",
            "Monday,Tuesday,Wednesday,Thursday,Friday", new TimeOnly(9, 30)));
        _db.MenuItems.Add(new MenuItem(MenuItem1Id, "Sandwich", 5.50m, CanteenId, dailyStockCount: 50));
        await _db.SaveChangesAsync();
    }

    [TearDown]
    public void TearDown()
    {
        _db.Dispose();
    }

    [Test]
    public async Task Handle_ExistingOrder_ShouldReturnOrderResponse()
    {
        var order = new Order(Guid.NewGuid(), ParentId, StudentId, CanteenId,
            new DateOnly(2026, 4, 6));
        order.AddItem(MenuItem1Id, "Sandwich", 5.50m, 2);
        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        var query = new GetOrderByIdQuery(order.Id);
        var result = await _handler.Handle(query, CancellationToken.None);

        result.Should().NotBeNull();
        result!.Id.Should().Be(order.Id);
        result.ParentId.Should().Be(ParentId);
        result.StudentId.Should().Be(StudentId);
        result.CanteenId.Should().Be(CanteenId);
        result.FulfilmentDate.Should().Be(new DateOnly(2026, 4, 6));
        result.Status.Should().Be(OrderStatus.Confirmed);
        result.TotalAmount.Should().Be(11.00m);
        result.Items.Should().HaveCount(1);
    }

    [Test]
    public async Task Handle_ExistingOrder_ShouldReturnCorrectItemDetails()
    {
        var order = new Order(Guid.NewGuid(), ParentId, StudentId, CanteenId,
            new DateOnly(2026, 4, 6));
        order.AddItem(MenuItem1Id, "Sandwich", 5.50m, 3);
        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        var result = await _handler.Handle(new GetOrderByIdQuery(order.Id), CancellationToken.None);

        var item = result!.Items.Single();
        item.MenuItemId.Should().Be(MenuItem1Id);
        item.MenuItemName.Should().Be("Sandwich");
        item.UnitPrice.Should().Be(5.50m);
        item.Quantity.Should().Be(3);
        item.LineTotal.Should().Be(16.50m);
    }

    [Test]
    public async Task Handle_NonExistentOrder_ShouldReturnNull()
    {
        var query = new GetOrderByIdQuery(Guid.NewGuid());

        var result = await _handler.Handle(query, CancellationToken.None);

        result.Should().BeNull();
    }

    [Test]
    public async Task Handle_OrderWithMultipleItems_ShouldReturnAllItems()
    {
        var menuItem2Id = Guid.NewGuid();
        _db.MenuItems.Add(new MenuItem(menuItem2Id, "Salad", 3.00m, CanteenId, dailyStockCount: 30));
        await _db.SaveChangesAsync();

        var order = new Order(Guid.NewGuid(), ParentId, StudentId, CanteenId,
            new DateOnly(2026, 4, 6));
        order.AddItem(MenuItem1Id, "Sandwich", 5.50m, 1);
        order.AddItem(menuItem2Id, "Salad", 3.00m, 2);
        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        var result = await _handler.Handle(new GetOrderByIdQuery(order.Id), CancellationToken.None);

        result.Should().NotBeNull();
        result!.Items.Should().HaveCount(2);
        result.TotalAmount.Should().Be(11.50m);
    }

    [Test]
    public async Task Handle_CancelledOrder_ShouldReturnCancelledStatus()
    {
        var order = new Order(Guid.NewGuid(), ParentId, StudentId, CanteenId,
            new DateOnly(2026, 4, 6));
        order.AddItem(MenuItem1Id, "Sandwich", 5.50m, 1);
        order.Cancel();
        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        var result = await _handler.Handle(new GetOrderByIdQuery(order.Id), CancellationToken.None);

        result.Should().NotBeNull();
        result!.Status.Should().Be(OrderStatus.Cancelled);
    }

    internal class TestDbContext : DbContext, IAppDbContext
    {
        public DbSet<Parent> Parents => Set<Parent>();
        public DbSet<Student> Students => Set<Student>();
        public DbSet<Canteen> Canteens => Set<Canteen>();
        public DbSet<MenuItem> MenuItems => Set<MenuItem>();
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderItem> OrderItems => Set<OrderItem>();
        public DbSet<DailyStock> DailyStocks => Set<DailyStock>();
        public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

        public TestDbContext(DbContextOptions<TestDbContext> options) : base(options) { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Parent>(e =>
            {
                e.HasKey(p => p.Id);
                e.Property(p => p.Version).IsRequired(false);
            });
            modelBuilder.Entity<Student>(e =>
            {
                e.HasKey(s => s.Id);
                e.Property(s => s.Allergens)
                    .HasConversion(
                        v => string.Join(",", v),
                        v => v.Split(",", StringSplitOptions.RemoveEmptyEntries).ToList());
            });
            modelBuilder.Entity<Canteen>(e =>
            {
                e.HasKey(c => c.Id);
                e.Property(c => c.CutOffTime).HasConversion(
                    v => v.ToTimeSpan(), v => TimeOnly.FromTimeSpan(v));
            });
            modelBuilder.Entity<MenuItem>(e =>
            {
                e.HasKey(m => m.Id);
                e.Property(m => m.AllergenTags)
                    .HasConversion(
                        v => string.Join(",", v),
                        v => v.Split(",", StringSplitOptions.RemoveEmptyEntries).ToList());
            });
            modelBuilder.Entity<Order>(e =>
            {
                e.HasKey(o => o.Id);
                e.Property(o => o.FulfilmentDate).HasConversion(
                    v => v.ToDateTime(TimeOnly.MinValue),
                    v => DateOnly.FromDateTime(v));
                e.HasMany(o => o.Items).WithOne(i => i.Order).HasForeignKey(i => i.OrderId);
            });
            modelBuilder.Entity<OrderItem>(e => e.HasKey(oi => oi.Id));
            modelBuilder.Entity<DailyStock>(e =>
            {
                e.HasKey(d => d.Id);
                e.Property(d => d.Date).HasConversion(
                    v => v.ToDateTime(TimeOnly.MinValue),
                    v => DateOnly.FromDateTime(v));
                e.Property(d => d.Version).IsRequired(false);
            });
            modelBuilder.Entity<IdempotencyRecord>(e =>
            {
                e.HasKey(i => i.Id);
                e.HasIndex(i => i.Key).IsUnique();
            });
        }
    }
}

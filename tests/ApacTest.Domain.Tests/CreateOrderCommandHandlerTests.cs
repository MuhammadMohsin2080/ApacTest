using ApacTest.Application.Commands;
using ApacTest.Application.DTOs;
using ApacTest.Application.Interfaces;
using ApacTest.Domain.Entities;
using ApacTest.Domain.Exceptions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace ApacTest.Domain.Tests;

[TestFixture]
public class CreateOrderCommandHandlerTests
{
    private TestDbContext _db = null!;
    private CreateOrderCommandHandler _handler = null!;
    private FakeDateTimeProvider _dateTime = null!;

    private static readonly Guid ParentId = Guid.NewGuid();
    private static readonly Guid StudentId = Guid.NewGuid();
    private static readonly Guid CanteenId = Guid.NewGuid();
    private static readonly Guid MenuItem1Id = Guid.NewGuid();
    private static readonly Guid MenuItem2Id = Guid.NewGuid();
    private static readonly Guid NutItemId = Guid.NewGuid();

    [SetUp]
    public async Task SetUp()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _db = new TestDbContext(options);
        _dateTime = new FakeDateTimeProvider(new DateTime(2026, 4, 6, 8, 0, 0));
        _handler = new CreateOrderCommandHandler(
            _db, _dateTime, NullLogger<CreateOrderCommandHandler>.Instance);

        _db.Parents.Add(new Parent(ParentId, "jane@test.com", "Jane", 100m));
        _db.Students.Add(new Student(StudentId, "Tom", ParentId, new[] { "nuts" }));
        _db.Canteens.Add(new Canteen(CanteenId, "Test Canteen",
            "Monday,Tuesday,Wednesday,Thursday,Friday", new TimeOnly(9, 30)));
        _db.MenuItems.Add(new MenuItem(MenuItem1Id, "Sandwich", 5.50m, CanteenId, dailyStockCount: 50));
        _db.MenuItems.Add(new MenuItem(MenuItem2Id, "Salad", 3.00m, CanteenId, dailyStockCount: 50));
        _db.MenuItems.Add(new MenuItem(NutItemId, "Peanut Cookie", 2.50m, CanteenId,
            dailyStockCount: 20, allergenTags: new[] { "nuts" }));
        await _db.SaveChangesAsync();
    }

    [TearDown]
    public void TearDown()
    {
        _db.Dispose();
    }

    [Test]
    public async Task Handle_ValidOrder_ShouldCreateAndDebitWallet()
    {
        var command = new CreateOrderCommand(
            ParentId, StudentId, CanteenId,
            new DateOnly(2026, 4, 6),
            new List<OrderItemDto> { new(MenuItem1Id, 2) },
            null);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().NotBeNull();
        result.TotalAmount.Should().Be(11.00m);
        result.Items.Should().HaveCount(1);

        var parent = await _db.Parents.FindAsync(ParentId);
        parent!.WalletBalance.Should().Be(89.00m);
    }

    [Test]
    public async Task Handle_PastCutOff_ShouldThrow()
    {
        _dateTime.SetNow(new DateTime(2026, 4, 6, 10, 0, 0));

        var command = new CreateOrderCommand(
            ParentId, StudentId, CanteenId,
            new DateOnly(2026, 4, 6),
            new List<OrderItemDto> { new(MenuItem1Id, 1) },
            null);

        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>().WithMessage("*cut-off*");
    }

    [Test]
    public async Task Handle_InsufficientStock_ShouldThrow()
    {
        var command = new CreateOrderCommand(
            ParentId, StudentId, CanteenId,
            new DateOnly(2026, 4, 6),
            new List<OrderItemDto> { new(MenuItem2Id, 51) },
            null);

        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>().WithMessage("*stock*");
    }

    [Test]
    public async Task Handle_InsufficientWallet_ShouldThrow()
    {
        var command = new CreateOrderCommand(
            ParentId, StudentId, CanteenId,
            new DateOnly(2026, 4, 6),
            new List<OrderItemDto> { new(MenuItem1Id, 20) },
            null);

        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>().WithMessage("*wallet*");
    }

    [Test]
    public async Task Handle_AllergenConflict_ShouldThrow()
    {
        var command = new CreateOrderCommand(
            ParentId, StudentId, CanteenId,
            new DateOnly(2026, 4, 6),
            new List<OrderItemDto> { new(NutItemId, 1) },
            null);

        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>().WithMessage("*allergen*");
    }

    [Test]
    public async Task Handle_IdempotencyKey_ShouldReturnSameOrderOnSecondCall()
    {
        var idempotencyKey = "test-key-123";
        var command = new CreateOrderCommand(
            ParentId, StudentId, CanteenId,
            new DateOnly(2026, 4, 6),
            new List<OrderItemDto> { new(MenuItem1Id, 1) },
            idempotencyKey);

        var result1 = await _handler.Handle(command, CancellationToken.None);
        var result2 = await _handler.Handle(command, CancellationToken.None);

        result1.Id.Should().Be(result2.Id);
        result1.TotalAmount.Should().Be(result2.TotalAmount);

        var parent = await _db.Parents.FindAsync(ParentId);
        parent!.WalletBalance.Should().Be(94.50m);
    }

    [Test]
    public async Task Handle_CanteenClosedOnDay_ShouldThrow()
    {
        var command = new CreateOrderCommand(
            ParentId, StudentId, CanteenId,
            new DateOnly(2026, 4, 11),
            new List<OrderItemDto> { new(MenuItem1Id, 1) },
            null);

        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>().WithMessage("*not open*");
    }

    [Test]
    public async Task Handle_StudentNotBelongingToParent_ShouldThrow()
    {
        var otherParentId = Guid.NewGuid();
        _db.Parents.Add(new Parent(otherParentId, "other@test.com", "Other", 100m));
        await _db.SaveChangesAsync();

        var command = new CreateOrderCommand(
            otherParentId, StudentId, CanteenId,
            new DateOnly(2026, 4, 6),
            new List<OrderItemDto> { new(MenuItem1Id, 1) },
            null);

        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>().WithMessage("*does not belong*");
    }

    private class FakeDateTimeProvider : IDateTimeProvider
    {
        private DateTime _now;
        public FakeDateTimeProvider(DateTime now) => _now = now;
        public DateTime UtcNow => _now;
        public void SetNow(DateTime now) => _now = now;
    }

    private class TestDbContext : DbContext, IAppDbContext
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

using ApacTest.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ApacTest.Infrastructure.Persistence;

public static class DataSeeder
{
    public static readonly Guid ParentId = Guid.Parse("a1b2c3d4-e5f6-7890-abcd-ef1234567890");
    public static readonly Guid StudentId = Guid.Parse("b2c3d4e5-f6a7-8901-bcde-f12345678901");
    public static readonly Guid CanteenId = Guid.Parse("c3d4e5f6-a7b8-9012-cdef-123456789012");
    public static readonly Guid MenuItem1Id = Guid.Parse("d4e5f6a7-b8c9-0123-defa-234567890123");
    public static readonly Guid MenuItem2Id = Guid.Parse("e5f6a7b8-c9d0-1234-efab-345678901234");
    public static readonly Guid MenuItem3Id = Guid.Parse("f6a7b8c9-d0e1-2345-fabc-456789012345");

    public static async Task SeedAsync(AppDbContext context, ILogger logger)
    {
        if (await context.Parents.AnyAsync())
        {
            logger.LogInformation("Database already seeded. Skipping.");
            return;
        }

        logger.LogInformation("Seeding database with initial data...");

        var parent = new Parent(ParentId, "jane.smith@example.com", "Jane Smith", 100.00m);
        context.Parents.Add(parent);

        var student = new Student(StudentId, "Tom Smith", ParentId, new[] { "nuts" });
        context.Students.Add(student);

        var canteen = new Canteen(
            CanteenId,
            "Sydney Primary School Canteen",
            "Monday,Tuesday,Wednesday,Thursday,Friday",
            new TimeOnly(9, 30));
        context.Canteens.Add(canteen);

        var menuItem1 = new MenuItem(MenuItem1Id, "Cheese Sandwich", 5.50m, CanteenId,
            dailyStockCount: 50, allergenTags: new[] { "dairy" });
        var menuItem2 = new MenuItem(MenuItem2Id, "Fruit Salad", 3.00m, CanteenId,
            dailyStockCount: 30);
        var menuItem3 = new MenuItem(MenuItem3Id, "Peanut Butter Cookie", 2.50m, CanteenId,
            dailyStockCount: 20, allergenTags: new[] { "nuts", "dairy" });

        context.MenuItems.AddRange(menuItem1, menuItem2, menuItem3);

        await context.SaveChangesAsync();

        logger.LogInformation("Database seeded successfully.");
    }
}
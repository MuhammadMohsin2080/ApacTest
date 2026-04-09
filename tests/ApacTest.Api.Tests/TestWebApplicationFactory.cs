using ApacTest.Application.Interfaces;
using ApacTest.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ApacTest.Api.Tests;

public class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    private SqliteConnection? _connection;
    public DateTime FakeUtcNow { get; set; } = new(2026, 4, 6, 8, 0, 0);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            var descriptors = services
                .Where(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>)
                    || d.ServiceType == typeof(AppDbContext)
                    || d.ServiceType == typeof(IAppDbContext)
                    || d.ServiceType == typeof(IDateTimeProvider))
                .ToList();

            foreach (var d in descriptors)
                services.Remove(d);

            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            services.AddDbContext<AppDbContext>(options =>
                options.UseSqlite(_connection));

            services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
            services.AddSingleton<IDateTimeProvider>(new FakeDateTimeProvider(() => FakeUtcNow));
        });

        builder.ConfigureAppConfiguration((context, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "SkipMigration", "true" }
            });
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        _connection?.Dispose();
    }

    private class FakeDateTimeProvider : IDateTimeProvider
    {
        private readonly Func<DateTime> _now;
        public FakeDateTimeProvider(Func<DateTime> now) => _now = now;
        public DateTime UtcNow => _now();
    }
}

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using PharmacyAttendance.Infrastructure.Persistence;
using Xunit;

namespace PharmacyAttendance.Api.Tests;

/// <summary>
/// Hosts the API in-process against a SQLite in-memory database instead of PostgreSQL, so
/// RBAC/tenant-isolation tests (NFR-SEC-003, TC-SEC-01) run without any external infrastructure.
/// Hangfire's hosted server is removed, since its PostgreSQL storage would otherwise try to
/// connect to a real database at host startup.
/// </summary>
public sealed class PharmacyAttendanceWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    // AddInfrastructure() already registered PostgreSQL's provider services for AppDbContext
    // in the host's service collection. Resolving SQLite's DbContext from that same
    // collection would make EF see two relational providers and throw. Giving the SQLite
    // DbContext its own isolated internal service provider avoids that conflict.
    private static readonly IServiceProvider SqliteInternalServiceProvider =
        new ServiceCollection().AddEntityFrameworkSqlite().BuildServiceProvider();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IHostedService>();

            // AddDbContext accumulates one IDbContextOptionsConfiguration<T> per call rather than
            // replacing it, so AddInfrastructure's UseNpgsql configuration must be removed as well,
            // or both providers' extensions end up on the same built DbContextOptions.
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(options =>
                options.UseSqlite(_connection).UseInternalServiceProvider(SqliteInternalServiceProvider));
        });
    }

    async Task IAsyncLifetime.InitializeAsync()
    {
        await _connection.OpenAsync();

        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync();
    }

    Task IAsyncLifetime.DisposeAsync() => base.DisposeAsync().AsTask();

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _connection.Dispose();
    }
}

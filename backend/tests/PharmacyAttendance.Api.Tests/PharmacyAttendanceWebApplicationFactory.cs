using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PharmacyAttendance.Infrastructure.Persistence;

namespace PharmacyAttendance.Api.Tests;

/// <summary>
/// Hosts the real API pipeline (controllers, auth, RBAC policies, tenant query filter) against an
/// isolated in-memory SQLite database instead of PostgreSQL, with Hangfire disabled via the
/// "Testing" environment's "Hangfire:Enabled" = false config, so RBAC/tenant tests (TC-SEC-01,
/// NFR-SEC-003) run with no external services.
/// </summary>
public sealed class PharmacyAttendanceWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public PharmacyAttendanceWebApplicationFactory() => _connection.Open();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            // Drop every service keyed by AppDbContext (DbContextOptions<AppDbContext>, the scoped
            // AppDbContext registration, and EF's additive IDbContextOptionsConfiguration<AppDbContext>
            // entries) before re-adding it with SQLite, so the PostgreSQL extension configured by
            // AddInfrastructure() doesn't also end up applied to the same options instance.
            var appDbContextDescriptors = services
                .Where(d => d.ServiceType == typeof(AppDbContext) ||
                            (d.ServiceType.IsGenericType && d.ServiceType.GetGenericArguments().Contains(typeof(AppDbContext))))
                .ToList();
            foreach (var descriptor in appDbContextDescriptors)
                services.Remove(descriptor);

            services.AddDbContext<AppDbContext>(options => options.UseSqlite(_connection));
        });
    }

    public void EnsureDatabaseCreated()
    {
        using var scope = Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _connection.Dispose();
    }
}

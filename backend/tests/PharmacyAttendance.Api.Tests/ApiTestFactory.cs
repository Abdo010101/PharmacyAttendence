using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PharmacyAttendance.Infrastructure.Persistence;

namespace PharmacyAttendance.Api.Tests;

/// <summary>
/// Boots the real API host against an isolated in-memory SQLite database with
/// Hangfire disabled, so RBAC/tenant tests (TC-SEC-01, NFR-SEC-003, DI-3) run with
/// no external Postgres/Hangfire infrastructure. The switch has to happen via real
/// process environment variables, set before the host is built: Program.cs reads
/// `Database:Provider`/`Hangfire:Enabled` eagerly while registering services, before
/// WebApplicationFactory's own ConfigureAppConfiguration/ConfigureServices overrides
/// for this host are applied, so anything supplied through those runs too late to be
/// seen by Program.cs's own code.
/// </summary>
public sealed class ApiTestFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString = $"Data Source=file:{Guid.NewGuid():N}?mode=memory&cache=shared";
    private SqliteConnection? _keepAliveConnection;

    public ApiTestFactory()
    {
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", _connectionString);
        Environment.SetEnvironmentVariable("Database__Provider", "Sqlite");
        Environment.SetEnvironmentVariable("Hangfire__Enabled", "false");

        // SQLite drops a shared-cache in-memory database once its last connection
        // closes; this connection's only job is to keep it alive for the test's
        // lifetime while EF Core opens/closes its own connections against it.
        _keepAliveConnection = new SqliteConnection(_connectionString);
        _keepAliveConnection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
    }

    public async Task InitializeDatabaseAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        _keepAliveConnection?.Dispose();
    }
}

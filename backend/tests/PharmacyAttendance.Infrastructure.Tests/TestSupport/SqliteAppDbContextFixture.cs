using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PharmacyAttendance.Application.Common.Interfaces;
using PharmacyAttendance.Infrastructure.Persistence;

namespace PharmacyAttendance.Infrastructure.Tests.TestSupport;

/// <summary>
/// Keeps one open Sqlite in-memory connection alive for the lifetime of a test so that
/// multiple AppDbContext instances (one per simulated caller/ICurrentUser) see the same
/// schema and data, without touching a real Postgres instance.
/// </summary>
public sealed class SqliteAppDbContextFixture : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<AppDbContext> _options;

    public SqliteAppDbContextFixture()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options;

        using var schemaContext = new AppDbContext(_options);
        schemaContext.Database.EnsureCreated();
    }

    public AppDbContext CreateContext(ICurrentUser? currentUser = null) => new(_options, currentUser);

    public void Dispose() => _connection.Dispose();
}

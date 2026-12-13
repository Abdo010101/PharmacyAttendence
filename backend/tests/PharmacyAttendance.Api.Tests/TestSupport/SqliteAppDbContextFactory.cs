using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PharmacyAttendance.Application.Common.Interfaces;
using PharmacyAttendance.Infrastructure.Persistence;

namespace PharmacyAttendance.Api.Tests.TestSupport;

/// <summary>
/// Backs each test with a private Sqlite in-memory database shared by all
/// AppDbContext instances created from the same factory instance, so a
/// per-org ICurrentUser can be swapped between contexts while the schema
/// and seeded rows persist for the lifetime of the test.
/// </summary>
public sealed class SqliteAppDbContextFactory : IDisposable
{
    private readonly SqliteConnection _connection;
    private bool _schemaCreated;

    public SqliteAppDbContextFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
    }

    public AppDbContext CreateContext(ICurrentUser? currentUser = null)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        var context = new AppDbContext(options, currentUser);
        if (!_schemaCreated)
        {
            context.Database.EnsureCreated();
            _schemaCreated = true;
        }

        return context;
    }

    public void Dispose() => _connection.Dispose();
}

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PharmacyAttendance.Infrastructure.Persistence;

namespace PharmacyAttendance.Api.Tests.TestSupport;

/// <summary>
/// Builds an <see cref="AppDbContext"/> backed by a private, in-memory SQLite database.
/// Used instead of a live PostgreSQL instance so RBAC/tenant-isolation tests (NFR-SEC-003, DI-3)
/// can run without external infrastructure. The connection must stay open for the lifetime
/// of the returned context, since SQLite's in-memory database is destroyed when it closes.
/// </summary>
public sealed class SqliteAppDbContextFactory : IDisposable
{
    private readonly SqliteConnection _connection;

    public SqliteAppDbContextFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
    }

    public AppDbContext CreateContext(FakeCurrentUser? currentUser = null)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        var context = new AppDbContext(options, currentUser);
        context.Database.EnsureCreated();
        return context;
    }

    public void Dispose() => _connection.Dispose();
}

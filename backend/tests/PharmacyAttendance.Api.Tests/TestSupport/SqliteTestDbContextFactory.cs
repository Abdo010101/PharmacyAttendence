using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PharmacyAttendance.Infrastructure.Persistence;

namespace PharmacyAttendance.Api.Tests.TestSupport;

/// <summary>Creates an <see cref="AppDbContext"/> backed by an in-memory SQLite database
/// (no live Postgres required) bound to a mutable <see cref="TestCurrentUser"/>, so tests
/// can flip "who is calling" and observe the real tenant query filter in AppDbContext.</summary>
public sealed class SqliteTestDbContextFactory : IDisposable
{
    private readonly SqliteConnection _connection;

    public TestCurrentUser CurrentUser { get; } = new();

    public SqliteTestDbContextFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    public AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;
        return new AppDbContext(options, CurrentUser);
    }

    public void Dispose() => _connection.Dispose();
}

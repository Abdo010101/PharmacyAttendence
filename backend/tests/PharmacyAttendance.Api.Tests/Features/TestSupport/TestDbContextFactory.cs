using Microsoft.EntityFrameworkCore;
using PharmacyAttendance.Infrastructure.Persistence;

namespace PharmacyAttendance.Api.Tests.Features.TestSupport;

/// <summary>
/// Creates an AppDbContext backed by a fresh EF Core InMemory database, scoped to the given
/// ICurrentUser so the ITenantEntity global query filter behaves as it does against PostgreSQL.
/// No external database is required. Pass the same databaseName across calls to share data
/// between AppDbContext instances (e.g. a seeding context and a per-caller context).
/// </summary>
public static class TestDbContextFactory
{
    public static AppDbContext Create(FakeCurrentUser currentUser, string? databaseName = null)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName ?? Guid.NewGuid().ToString("N"))
            .Options;

        return new AppDbContext(options, currentUser);
    }
}

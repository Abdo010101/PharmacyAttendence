using Microsoft.EntityFrameworkCore;
using PharmacyAttendance.Infrastructure.Persistence;

namespace PharmacyAttendance.Api.Tests.Security.TestSupport;

/// <summary>
/// Creates an AppDbContext backed by a fresh EF Core InMemory database per call, scoped to the
/// given ICurrentUser so the ITenantEntity global query filter (AppDbContext.SetTenantFilter)
/// behaves exactly as it does against PostgreSQL. No external database is required.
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

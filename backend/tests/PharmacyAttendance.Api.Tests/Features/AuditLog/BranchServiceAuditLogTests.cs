using PharmacyAttendance.Api.Tests.TestSupport;
using PharmacyAttendance.Application.Features.Branches;
using PharmacyAttendance.Infrastructure.Services;

namespace PharmacyAttendance.Api.Tests.Features.AuditLog;

public class BranchServiceAuditLogTests
{
    [Fact]
    public async Task CreateAsync_WritesBranchCreatedAuditEntry()
    {
        var orgId = Guid.NewGuid();
        var currentUser = new FakeCurrentUser { OrganizationId = orgId };
        await using var db = TestDbContextFactory.Create(currentUser);
        var clock = new FakeDateTimeProvider(DateTimeOffset.UtcNow);
        var auditLog = new AuditLogService(db, currentUser, clock);
        var sut = new BranchService(db, currentUser, clock, auditLog);

        var result = await sut.CreateAsync(new CreateBranchRequest("Main Branch", "Cairo", 30.05m, 31.23m, 100), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var entry = Assert.Single(db.AuditLogs);
        Assert.Equal(orgId, entry.OrganizationId);
        Assert.Equal("Branch", entry.EntityType);
        Assert.Equal(result.Value!.Id, entry.EntityId);
        Assert.Equal("BranchCreated", entry.Action);
        Assert.Null(entry.BeforeJson);
        Assert.Contains("Main Branch", entry.AfterJson);
    }
}

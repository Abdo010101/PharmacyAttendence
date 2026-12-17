using PharmacyAttendance.Api.Tests.TestSupport;
using PharmacyAttendance.Infrastructure.Services;

namespace PharmacyAttendance.Api.Tests.Features.AuditLog;

public class AuditLogServiceTests
{
    [Fact]
    public async Task Log_WritesEntryWithActorTenantAndSerializedPayloads_OnNextSaveChanges()
    {
        var orgId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var currentUser = new FakeCurrentUser { OrganizationId = orgId, UserId = actorId };
        await using var db = TestDbContextFactory.Create(currentUser);
        var now = DateTimeOffset.Parse("2026-12-17T08:00:00Z");
        var clock = new FakeDateTimeProvider(now);
        var sut = new AuditLogService(db, currentUser, clock);
        var entityId = Guid.NewGuid();

        sut.Log("Branch", entityId, "BranchCreated", before: null, after: new { Name = "Main" }, reason: "setup");
        await db.SaveChangesAsync();

        var entry = Assert.Single(db.AuditLogs);
        Assert.Equal(orgId, entry.OrganizationId);
        Assert.Equal(actorId, entry.ActorUserId);
        Assert.Equal("Branch", entry.EntityType);
        Assert.Equal(entityId, entry.EntityId);
        Assert.Equal("BranchCreated", entry.Action);
        Assert.Null(entry.BeforeJson);
        Assert.Contains("\"Name\":\"Main\"", entry.AfterJson);
        Assert.Equal("setup", entry.Reason);
        Assert.Equal(currentUser.IpAddress, entry.IpAddress);
        Assert.Equal(currentUser.UserAgent, entry.UserAgent);
        Assert.Equal(now, entry.CreatedAtUtc);
    }

    [Fact]
    public void Log_DoesNothing_WhenNoOrganizationInContext()
    {
        var currentUser = new FakeCurrentUser { OrganizationId = null };
        using var db = TestDbContextFactory.Create(currentUser);
        var sut = new AuditLogService(db, currentUser, new FakeDateTimeProvider(DateTimeOffset.UtcNow));

        sut.Log("Branch", Guid.NewGuid(), "BranchCreated", before: null, after: null);

        Assert.Empty(db.ChangeTracker.Entries());
    }
}

using System.Text.Json;
using PharmacyAttendance.Application.Common.Interfaces;
using PharmacyAttendance.Domain.Entities;
using PharmacyAttendance.Infrastructure.Persistence;

namespace PharmacyAttendance.Infrastructure.Services;

public sealed class AuditLogService(AppDbContext db, ICurrentUser currentUser, IDateTimeProvider clock) : IAuditLogService
{
    public void Log(string entityType, Guid entityId, string action, object? before, object? after, string? reason = null)
    {
        if (currentUser.OrganizationId is null)
            return;

        var now = clock.UtcNow;
        db.AuditLogs.Add(new AuditLog
        {
            OrganizationId = currentUser.OrganizationId.Value,
            ActorUserId = currentUser.UserId,
            EntityType = entityType,
            EntityId = entityId,
            Action = action,
            BeforeJson = before is null ? null : JsonSerializer.Serialize(before),
            AfterJson = after is null ? null : JsonSerializer.Serialize(after),
            Reason = reason,
            IpAddress = currentUser.IpAddress,
            UserAgent = currentUser.UserAgent,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        });
    }
}

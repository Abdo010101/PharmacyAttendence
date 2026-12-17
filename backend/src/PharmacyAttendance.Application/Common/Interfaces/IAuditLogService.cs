namespace PharmacyAttendance.Application.Common.Interfaces;

public interface IAuditLogService
{
    // Stages the entry on the current DbContext; the caller's own SaveChangesAsync persists it
    // atomically alongside the change being audited.
    void Log(string entityType, Guid entityId, string action, object? before, object? after, string? reason = null);
}

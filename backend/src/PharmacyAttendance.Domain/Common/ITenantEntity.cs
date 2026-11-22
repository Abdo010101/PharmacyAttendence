namespace PharmacyAttendance.Domain.Common;

public interface ITenantEntity
{
    Guid OrganizationId { get; }
}
